using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// One of the game's zombies. It wanders around until it sees someone alive, then runs them down. What sets the kinds apart is in their
/// <see cref="ZombieBehaviour"/> parts. Their numbers are the game's own, from cfg/zombie_skill.cfg.
/// </summary>
[Title( "MCV Zombie" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class Zombie : CreatureNpc, Component.INetworkSpawn, ITeamMember, IPassesWires, IBlindInSmoke
{
	/// <summary>The prefix of the zombie's cries, such as Vietnam_Zombie_Horde.</summary>
	[Property] public string Cries { get; set; } = "Vietnam_Zombie_Horde";
	/// <summary>The models that the zombie's body is picked from. Empty keeps the prefab's model.</summary>
	[Property] public List<string> Bodies { get; set; } = [];
	/// <summary>The models that the zombie's hat is picked from. Empty for no hat.</summary>
	[Property] public List<string> Hats { get; set; } = [];
	/// <summary>How likely the zombie is to have a hat, from 0 to 1.</summary>
	[Property] public float HatChance { get; set; } = 0.5f;
	/// <summary>The numbers of the model's skins that the zombie's skin is picked from. Empty keeps the first skin.</summary>
	[Property] public List<int> Skins { get; set; } = [];
	/// <summary>Body groups that are the same on every zombie of this kind, with their choice, such as a burning hound's flames.</summary>
	[Property] public Dictionary<string, int> Parts { get; set; } = [];
	/// <summary>
	/// Whether the body is pushed over when the zombie dies. The elephant's ragdoll would stay standing on its four stiff legs.
	/// </summary>
	[Property] public bool Topples { get; set; }
	/// <summary>Walking speed in inches a second.</summary>
	[Property] public float WalkSpeed { get; set; } = 125;
	/// <summary>Running speed in inches a second.</summary>
	[Property] public float RunSpeed { get; set; } = 225;
	/// <summary>Whether fire does the zombie no harm.</summary>
	[Property] public bool FireProof { get; set; }
	/// <summary>Whether the zombie is small enough to run under a mine's tripwire without setting it off.</summary>
	[Property] public bool PassesWires { get; set; }
	Teams.FlagSide? ITeamMember.Team => Teams.FlagSide.Zombies;
	/// <summary>The share of the zombie's health that a blow or an explosion has to take at once to send it reeling.</summary>
	[Property] public float StaggerShare { get; set; } = 0.25f;
	/// <summary>How likely the zombie is to drop a medical box when it dies, from 0 to 1.</summary>
	[Property] public float MedicDrop { get; set; }
	/// <summary>How likely the zombie is to drop an ammunition box when it dies, if it drops no medical one. From 0 to 1.</summary>
	[Property] public float AmmoDrop { get; set; }

	/// <summary>
	/// The color that the zombie's clothes are dyed in. White leaves them as the game has them. Only the zombies of the horde can be dyed:
	/// their textures mark the cloth for tinting ($blendtintbybasealpha), and those of the other zombies don't.
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Clothes" )] public Color ClothesColor { get; set; } = Color.White;
	/// <summary>Dyes the zombie's clothes in a random color when it spawns, or at once when this is switched on later.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Clothes" )] public bool RandomClothes { get; set; }

	/// <summary>The model of the hat, or null for none.</summary>
	[Sync( SyncFlags.FromHost )] public string Hat { get; private set; }
	/// <summary>A random number from 0 to 1000 that picks the skin and the parts that every machine gives the zombie's body.</summary>
	[Sync( SyncFlags.FromHost )] public int Look { get; private set; }

	// Seconds that the zombie goes on after someone it can't see anymore, and between two searches for a new way to them.
	const float Memory = 12, PathInterval = 0.25f;
	/// <summary>
	/// If smoke hides the prey, the zombie goes to where it last saw them. This near that place it gives them up, in inches.
	/// </summary>
	const float Searched = 40;
	/// <summary>Whom the zombie is after, or null.</summary>
	GameObject _prey;
	TimeSince _seen;
	/// <summary>The last place where the zombie knew its prey to be.</summary>
	Vector3 _known;
	/// <summary>Whether smoke hides the prey.</summary>
	bool _blinded;
	TimeSince _path = 10;
	TimeUntil _nextCry, _nextPain;
	bool _chosen;
	// The models that were last dressed, given a ragdoll and dyed, and the color that the last was dyed in.
	Model _dressed, _fitted, _dyedModel;
	Color _dyed;
	/// <summary>Whether <see cref="RandomClothes"/> was on in the last frame.</summary>
	bool _wasRandom;
	GameObject _hat;
	SoundHandle _voice;
	ZombieBehaviour[] _parts = [];

	// The base class would pick flinches by the model's activities. Here ZombieFlinch plays the small ones, and ReactToHit
	// the one that sends the zombie reeling.
	private protected override bool IsFlinchGesture( string activity ) => false;
	private protected override bool IsFullFlinch( string activity ) => activity == "ACT_SHOVED";

	void INetworkSpawn.OnNetworkSpawn( Connection owner ) => Choose();

	/// <summary>Picks the zombie's look on the host: its body, its hat and the color of its clothes.</summary>
	void Choose()
	{
		if ( !Networking.IsHost || _chosen ) return;
		_chosen = true;
		Look = Game.Random.Int( 0, 1000 );
		// A color that the zombie already has, from a saved game or a copy, stays.
		if ( RandomClothes && ClothesColor == Color.White ) ClothesColor = ClothDye.Random();
		_wasRandom = RandomClothes;
		if ( Hats.Count > 0 && Game.Random.Float() < HatChance ) Hat = Game.Random.FromList( Hats );
		if ( Bodies.Count > 0 && Renderer?.GetComponent<MountedModel>( true ) is { } mounted )
			mounted.SpawnModel = Game.Random.FromList( Bodies );
	}

	protected override void OnStart()
	{
		Choose();
		base.OnStart();
		_parts = GetComponents<ZombieBehaviour>().ToArray();
		_nextCry = Game.Random.Float( 2, 8 );
	}

	/// <summary>Zombies leave all monsters alone, and each other too when one is hit by another's bullet.</summary>
	protected override void SetupRelationships()
	{
		base.SetupRelationships();
		SetRelationship( Factions.Monster, Disposition.Friendly );
	}

	private protected override (string Idle, string Walk, string Run) LocomotionClips( ModelSequences sequences )
	{
		// Each zombie has its own walk and run out of the model's several, the same on every machine.
		var seed = GameObject.Id.GetHashCode();
		var walk = sequences.PickActivity( "ACT_WALK", seed ) ?? Move;
		return (sequences.FindActivity( "ACT_IDLE", Idle ), walk, sequences.PickActivity( "ACT_RUN", seed ) ?? walk);
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsValid || Health <= 0 || !Renderer.IsValid() ) return;
		// The zombie's ragdoll component was made before the body's model had loaded. Without the model it
		// would leave a standing body on death.
		if ( Renderer.Model is { IsError: false } body && _fitted != body && Renderer.GetComponent<ModelPhysics>( true ) is { } ragdoll )
		{
			_fitted = body;
			if ( ragdoll.Model != body ) ragdoll.Model = body;
		}
		// The clips take a moment to load. Until then the zombie would stand there with its arms out, so it is hidden.
		Show( CurrentSequence is not null );
		if ( CurrentSequence is null ) return;
		Dress();
		Dye();
		if ( !Networking.IsHost || !NpcConVars.Enabled || _nextCry > 0 ) return;
		_nextCry = Game.Random.Float( 5, 14 );
		Cry( "Idle" );
	}

	/// <summary>Shows or hides the body.</summary>
	void Show( bool shown )
	{
		if ( Renderer?.SceneObject is { } seen && seen.IsValid() && seen.RenderingEnabled != shown ) seen.RenderingEnabled = shown;
	}

	/// <summary>Gives the body its skin, its parts and its hat, once its model has loaded.</summary>
	void Dress()
	{
		if ( Renderer.Model is not { IsError: false } model || _dressed == model ) return;
		_dressed = model;
		if ( model.Parts.Get( "ammo" ) is { } ammo ) Renderer.SetBodyGroup( "ammo", Look % ammo.Choices.Count );
		if ( Skins.Count > 0 && model.MaterialGroupCount > 1 )
			Renderer.MaterialGroup = model.GetMaterialGroupName( Skins[Look % Skins.Count] % model.MaterialGroupCount );
		foreach ( var (group, choice) in Parts ) Renderer.SetBodyGroup( group, choice );
		_hat?.Destroy();
		_hat = null;
		if ( string.IsNullOrEmpty( Hat ) ) return;

		// The hat moves with the body's own bones, so that it stays on when the zombie falls.
		_hat = new GameObject( Renderer.GameObject, false, "Hat" ) { NetworkMode = NetworkMode.Never };
		_hat.Flags |= GameObjectFlags.NotSaved;
		var renderer = _hat.AddComponent<SkinnedModelRenderer>();
		renderer.UseAnimGraph = false;
		renderer.BoneMergeTarget = Renderer;
		var mounted = _hat.AddComponent<MountedModel>();
		mounted.MountName = MountContent.Of( GameObject );
		mounted.ModelPath = Hat;
		mounted.Renderer = renderer;
		_hat.Enabled = true;
	}

	/// <summary>Dyes the clothes when their color or the body's model has changed.</summary>
	void Dye()
	{
		// Switching the random color on picks a color at that moment, as it does for a zombie that spawns with it switched on.
		if ( RandomClothes && !_wasRandom && _chosen && Networking.IsHost ) ClothesColor = ClothDye.Random();
		_wasRandom = RandomClothes;
		if ( Application.IsDedicatedServer || (_dyedModel == Renderer.Model && _dyed == ClothesColor) ) return;
		_dyedModel = Renderer.Model;
		_dyed = ClothesColor;
		ClothDye.Dye( Renderer, ClothesColor, MountContent.Of( GameObject ) );
	}

	/// <summary>Lets the zombie's parts add what the hands do to the legs' walk or run.</summary>
	private protected override void PlayLocomotion( AnimationPlayer player, SourceModelSequenceData sequence, string clip, Vector3 velocity,
		float rate )
	{
		base.PlayLocomotion( player, sequence, clip, velocity, rate );
		foreach ( var part in _parts ) part.Pose( player );
	}

	protected override GameObject SelectCombatTarget()
	{
		if ( base.SelectCombatTarget() is { } seen && seen.IsValid() )
		{
			// Some sides ignore monsters until one comes for them. So an NPC becomes hostile to the zombie that goes for it.
			if ( _prey != seen && seen.GetComponentInParent<BaseNpc>() is { } hunted
				&& hunted.GetDisposition( GameObject ) == Disposition.Neutral )
				hunted.SetRelationship( GameObject, Disposition.Hostile );
			_prey = seen;
			_seen = 0;
			_known = seen.WorldPosition;
			_blinded = false;
		}
		else if ( !_prey.IsValid() || _seen > Memory || !IsLiveTarget( _prey )
			|| GetDisposition( _prey ) != Disposition.Hostile ) _prey = null;
		else
		{
			// The zombie knows which way its prey went around a corner. In smoke it only knows where they were.
			_blinded = SmokeScreen.Hides( Scene, EyePosition, CombatNpc.Body( _prey ).Center );
			if ( !_blinded ) _known = _prey.WorldPosition;
			else if ( WorldPosition.WithZ( 0 ).Distance( _known.WithZ( 0 ) ) < Searched ) _prey = null;
		}
		return _prey;
	}

	/// <summary>Whether the zombie saw its prey within the last half second.</summary>
	internal bool SeesPrey => _seen < 0.5f;

	/// <summary>Runs after someone, until the zombie is as near as "stop" (inches).</summary>
	internal void Chase( GameObject target, float stop )
	{
		if ( IsAirborne || Movement is not { } mover ) return;
		if ( Gap( target ) <= stop )
		{
			Halt( target );
			return;
		}
		if ( _path < PathInterval ) return;
		_path = 0;
		if ( _blinded ) mover.MoveTo( _known, Searched * 0.5f, Pace );
		else mover.MoveTo( target.WorldPosition, stop * 0.9f, Pace, target );
	}

	/// <summary>
	/// The speed to chase someone with, in inches a second: that of the first part that needs one, or else the zombie's running speed.
	/// </summary>
	internal float Pace => _parts.Select( part => part.Speed ).FirstOrDefault( speed => speed is not null ) ?? RunSpeed;

	/// <summary>Stops, and turns to face someone if there is anyone to face.</summary>
	internal void Halt( GameObject facing = null )
	{
		if ( Movement?.MoveTarget is not null ) Movement.Stop();
		if ( !facing.IsValid() ) return;
		var away = (facing.WorldPosition - WorldPosition).WithZ( 0 );
		if ( away.LengthSquared > 1 )
			WorldRotation = Rotation.Slerp( WorldRotation, Rotation.LookAt( away ), Math.Min( Time.Delta * 8, 1 ) );
	}

	/// <summary>
	/// How far away someone is along the ground, in inches. For someone on another floor it is more than any attack reaches.
	/// </summary>
	internal float Gap( GameObject target )
	{
		var between = target.WorldPosition - WorldPosition;
		return MathF.Abs( between.z ) > 80 ? between.Length + 80 : between.WithZ( 0 ).Length;
	}

	/// <summary>Whether one of the parts has the hands busy, so that other attacks have to wait.</summary>
	internal bool ArmsHeld => _parts.Any( part => part.HoldsArms );

	// The claws are a part of their own (ZombieClaws), because they swing while the zombie runs.
	protected override void UpdateAttack( GameObject target, float distance, float meleeRange ) { }

	/// <summary>Hits the first enemy, or the props, that a swing passes through. Tells the parts about an enemy.</summary>
	private protected override bool SweepMelee( Vector3 from, Vector3 end, Vector3 center, string hitEvent )
	{
		var (victim, position, prop) = TraceMelee( from, end, center, AttackDamage );
		if ( !victim.IsValid() ) return prop is not null;
		var push = (CombatNpc.Body( victim ).Center - center).Normal * DamageForce.FromDamage( AttackDamage );
		Damage( victim, center, position, "melee", AttackDamage, impulse: push );
		foreach ( var part in _parts ) part.OnStruck( victim );
		return true;
	}

	protected override void OnDamaging( IDamageable.DamageEvent damage )
	{
		if ( FireProof && damage.DamageInfo.Tags.Contains( "burn" ) ) damage.AcceptedDamage = 0;
		base.OnDamaging( damage );
	}

	private protected override void ReactToHit( IDamageable.DamageEvent damage )
	{
		var tags = damage.DamageInfo.Tags;
		var isBlow = tags.Contains( DamageTags.Explosion ) || tags.Contains( "melee" ) || tags.Contains( "slash" );
		if ( NextFlinch <= 0 && damage.AcceptedDamage >= MaxHealth * StaggerShare && isBlow
			&& _parts.All( part => part.CanStagger ) && PlayFullFlinch( "ACT_SHOVED", Game.Random.Float( 4, 6 ) ) )
		{
			foreach ( var part in _parts ) part.Interrupt();
			return;
		}
		GetComponent<ZombieFlinch>()?.Flinch( damage );
	}

	protected override void PlayAlertSound( GameObject target )
	{
		_nextCry = Game.Random.Float( 5, 14 );
		Cry( "Alert" );
	}

	protected override void PlayPainSound( IDamageable.DamageEvent damage )
	{
		if ( _nextPain > 0 ) return;
		_nextPain = Game.Random.Float( 0.8f, 2 );
		Cry( "Pain" );
	}

	protected override void OnDeath( IDamageable.DeathEvent death )
	{
		Cry( death.DamageInfo?.Tags.Contains( "burn" ) == true ? "DeathFire" : "Death" );
		var mount = MountContent.Of( GameObject );
		var from = WorldPosition + Vector3.Up * 40;
		if ( Game.Random.Float() < MedicDrop )
			SupplyBox.Throw( GameObject, mount, "models/weapons/w_medicbox.mdl", true, from, Vector3.Up * 120 );
		else if ( Game.Random.Float() < AmmoDrop )
			SupplyBox.Throw( GameObject, mount, "models/weapons/w_box.mdl", false, from, Vector3.Up * 120 );
		base.OnDeath( death );
	}

	/// <summary>
	/// Leaves the zombie's body behind. The zombie rat's model has no ragdoll, so the rat falls over on its
	/// side, as the animals without one do.
	/// </summary>
	protected override GameObject CreateRagdoll()
	{
		if ( Renderer.IsValid() && Renderer.Model is { } model && !(model.Physics?.Parts.Count > 1) )
			return Animal.Fall( Renderer, GameObject.Name );
		var corpse = base.CreateRagdoll();
		if ( !Topples || !corpse.IsValid() ) return corpse;
		// The higher a part of the body is, the harder it is pushed, so that the body tips over sideways.
		var side = WorldRotation.Right * (Game.Random.Int( 0, 1 ) == 0 ? 1 : -1);
		foreach ( var part in corpse.GetComponentsInChildren<Rigidbody>( true ) )
			part.Velocity += side * Math.Max( part.WorldPosition.z - WorldPosition.z, 0 ) * 3;
		return corpse;
	}

	/// <summary>Plays one of the zombie's cries on every machine. A new cry cuts the last one short, as the zombie has one voice.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal void Cry( string line )
	{
		if ( Application.IsHeadless || Sounds.Sound( $"{Cries}.{line}", MountContent.Of( GameObject ) ) is not { } sound ) return;
		_voice?.Stop( 0.1f );
		// The cry of death goes on after the zombie's object is gone.
		if ( line.StartsWith( "Death", StringComparison.Ordinal ) ) Sound.Play( sound, EyePosition );
		else _voice = GameObject.PlaySound( sound );
	}

	protected override void OnDestroy()
	{
		_voice?.Stop( 0.1f );
		// The body stays behind as the ragdoll, and without the parts that made the zombie do things.
		Show( true );
		foreach ( var part in _parts )
			if ( part.IsValid() ) part.Destroy();
		base.OnDestroy();
	}
}
