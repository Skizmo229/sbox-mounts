using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// One of the game's zombies. It shambles about until it sees someone alive, then runs them down. What sets the kinds apart is in
/// their <see cref="ZombieBehaviour"/> parts, and their numbers are the game's own, from cfg/zombie_skill.cfg.
/// </summary>
[Title( "MCV Zombie" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class Zombie : CreatureNpc, Component.INetworkSpawn, ITeamMember, IPassesWires, IBlindInSmoke
{
	/// <summary>The prefix of its voice, such as Vietnam_Zombie_Horde.</summary>
	[Property] public string Cries { get; set; } = "Vietnam_Zombie_Horde";
	/// <summary>The bodies one is picked from. Empty keeps the prefab's.</summary>
	[Property] public List<string> Bodies { get; set; } = [];
	[Property] public List<string> Hats { get; set; } = [];
	[Property] public float HatChance { get; set; } = 0.5f;
	/// <summary>The skins one is picked from. Empty keeps the model's first.</summary>
	[Property] public List<int> Skins { get; set; } = [];
	/// <summary>Body groups it always shows, such as a burning hound's flames.</summary>
	[Property] public Dictionary<string, int> Parts { get; set; } = [];
	/// <summary>Whether its body is pushed over when it dies. The elephant's ragdoll would stay standing on its four stiff legs.</summary>
	[Property] public bool Topples { get; set; }
	[Property] public float WalkSpeed { get; set; } = 125;
	[Property] public float RunSpeed { get; set; } = 225;
	[Property] public bool FireProof { get; set; }
	/// <summary>Whether it's small enough to run under a mine's tripwire.</summary>
	[Property] public bool PassesWires { get; set; }
	Teams.FlagSide? ITeamMember.Team => Teams.FlagSide.Zombies;
	/// <summary>The share of its health that a blow or a blast must take to send it reeling.</summary>
	[Property] public float StaggerShare { get; set; } = 0.25f;
	[Property] public float MedicDrop { get; set; }
	[Property] public float AmmoDrop { get; set; }

	/// <summary>
	/// What colour its clothes are dyed; white leaves the cloth as the game paints it. Only the horde's bodies take it: their textures
	/// mark the cloth for tinting ($blendtintbybasealpha), and no other zombie's do.
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Clothes" )] public Color ClothesColor { get; set; } = Color.White;
	/// <summary>Dyes its clothes a colour of its own when it comes, or at once when this is switched on.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Clothes" )] public bool RandomClothes { get; set; }

	[Sync( SyncFlags.FromHost )] public string Hat { get; private set; }
	/// <summary>Which of its body's choices it has, where the model has any to choose from at random.</summary>
	[Sync( SyncFlags.FromHost )] public int Look { get; private set; }

	// How long it goes on after someone it can't see any more, and how often it looks for a new way to them.
	const float Memory = 12, PathInterval = 0.25f;
	GameObject _prey;
	TimeSince _seen;
	// Where it goes for prey that smoke hides from it, and how near it must come to give them up.
	const float Searched = 40;
	Vector3 _known;
	bool _blinded;
	TimeSince _path = 10;
	TimeUntil _nextCry, _nextPain;
	bool _chosen;
	Model _dressed, _fitted, _dyedModel;
	Color _dyed;
	bool _wasRandom;
	GameObject _hat;
	SoundHandle _voice;
	ZombieBehaviour[] _parts = [];

	// Both are picked here rather than from the model's activities.
	private protected override bool IsFlinchGesture( string activity ) => false;
	private protected override bool IsFullFlinch( string activity ) => activity == "ACT_SHOVED";

	void INetworkSpawn.OnNetworkSpawn( Connection owner ) => Choose();

	void Choose()
	{
		if ( !Networking.IsHost || _chosen ) return;
		_chosen = true;
		Look = Game.Random.Int( 0, 1000 );
		// A colour it already has, from a save or a copy, stays.
		if ( RandomClothes && ClothesColor == Color.White ) ClothesColor = ClothDye.Random();
		_wasRandom = RandomClothes;
		if ( Hats.Count > 0 && Game.Random.Float() < HatChance ) Hat = Game.Random.FromList( Hats );
		if ( Bodies.Count > 0 && Renderer?.GetComponent<MountedModel>( true ) is { } mounted ) mounted.SpawnModel = Game.Random.FromList( Bodies );
	}

	protected override void OnStart()
	{
		Choose();
		base.OnStart();
		_parts = GetComponents<ZombieBehaviour>().ToArray();
		_nextCry = Game.Random.Float( 2, 8 );
	}

	/// <summary>Monsters leave each other alone, whoever's bullet goes astray.</summary>
	protected override void SetupRelationships()
	{
		base.SetupRelationships();
		SetRelationship( Factions.Monster, Disposition.Friendly );
	}

	private protected override (string Idle, string Walk, string Run) LocomotionClips( ModelSequences sequences )
	{
		// Each walks and runs in its own way, the same on every machine.
		var seed = GameObject.Id.GetHashCode();
		var walk = sequences.PickActivity( "ACT_WALK", seed ) ?? Move;
		return (sequences.FindActivity( "ACT_IDLE", Idle ), walk, sequences.PickActivity( "ACT_RUN", seed ) ?? walk);
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsValid || Health <= 0 || !Renderer.IsValid() ) return;
		// The ragdoll it carries was made before its body had loaded, and would leave it standing when it dies.
		if ( Renderer.Model is { IsError: false } body && _fitted != body && Renderer.GetComponent<ModelPhysics>( true ) is { } ragdoll )
		{
			_fitted = body;
			if ( ragdoll.Model != body ) ragdoll.Model = body;
		}
		// Its animations take a moment to load, and until then it would stand there with its arms out.
		Show( CurrentSequence is not null );
		if ( CurrentSequence is null ) return;
		Dress();
		Dye();
		if ( !Networking.IsHost || !NpcConVars.Enabled || _nextCry > 0 ) return;
		_nextCry = Game.Random.Float( 5, 14 );
		Cry( "Idle" );
	}

	void Show( bool shown )
	{
		if ( Renderer?.SceneObject is { } seen && seen.IsValid() && seen.RenderingEnabled != shown ) seen.RenderingEnabled = shown;
	}

	void Dress()
	{
		if ( Renderer.Model is not { IsError: false } model || _dressed == model ) return;
		_dressed = model;
		if ( model.Parts.Get( "ammo" ) is { } ammo ) Renderer.SetBodyGroup( "ammo", Look % ammo.Choices.Count );
		if ( Skins.Count > 0 && model.MaterialGroupCount > 1 ) Renderer.MaterialGroup = model.GetMaterialGroupName( Skins[Look % Skins.Count] % model.MaterialGroupCount );
		foreach ( var (group, choice) in Parts ) Renderer.SetBodyGroup( group, choice );
		_hat?.Destroy();
		_hat = null;
		if ( string.IsNullOrEmpty( Hat ) ) return;

		// On the body's own bones, so it stays on when they fall.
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

	void Dye()
	{
		// Switching the random choice on picks a colour then, as one that comes with it on would.
		if ( RandomClothes && !_wasRandom && _chosen && Networking.IsHost ) ClothesColor = ClothDye.Random();
		_wasRandom = RandomClothes;
		if ( Application.IsDedicatedServer || (_dyedModel == Renderer.Model && _dyed == ClothesColor) ) return;
		_dyedModel = Renderer.Model;
		_dyed = ClothesColor;
		ClothDye.Dye( Renderer, ClothesColor, MountContent.Of( GameObject ) );
	}

	/// <summary>Lets the parts add what their hands do to however the legs are moving.</summary>
	private protected override void PlayLocomotion( AnimationPlayer player, SourceModelSequenceData sequence, string clip, Vector3 velocity, float rate )
	{
		base.PlayLocomotion( player, sequence, clip, velocity, rate );
		foreach ( var part in _parts ) part.Pose( player );
	}

	protected override GameObject SelectCombatTarget()
	{
		if ( base.SelectCombatTarget() is { } seen && seen.IsValid() )
		{
			// Some sides take no interest in monsters, until one comes for them.
			if ( _prey != seen && seen.GetComponentInParent<BaseNpc>() is { } hunted && hunted.GetDisposition( GameObject ) == Disposition.Neutral )
				hunted.SetRelationship( GameObject, Disposition.Hostile );
			_prey = seen;
			_seen = 0;
			_known = seen.WorldPosition;
			_blinded = false;
		}
		else if ( !_prey.IsValid() || _seen > Memory || !IsLiveTarget( _prey ) || GetDisposition( _prey ) != Disposition.Hostile ) _prey = null;
		else
		{
			// It knows its way round a corner, but in smoke only where they were.
			_blinded = SmokeScreen.Hides( Scene, EyePosition, CombatNpc.Body( _prey ).Center );
			if ( !_blinded ) _known = _prey.WorldPosition;
			else if ( WorldPosition.WithZ( 0 ).Distance( _known.WithZ( 0 ) ) < Searched ) _prey = null;
		}
		return _prey;
	}

	internal bool SeesPrey => _seen < 0.5f;

	/// <summary>Goes after someone at the pace its parts allow.</summary>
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

	internal float Pace => _parts.Select( part => part.Speed ).FirstOrDefault( speed => speed is not null ) ?? RunSpeed;

	internal void Halt( GameObject facing = null )
	{
		if ( Movement?.MoveTarget is not null ) Movement.Stop();
		if ( !facing.IsValid() ) return;
		var away = (facing.WorldPosition - WorldPosition).WithZ( 0 );
		if ( away.LengthSquared > 1 ) WorldRotation = Rotation.Slerp( WorldRotation, Rotation.LookAt( away ), Math.Min( Time.Delta * 8, 1 ) );
	}

	/// <summary>How far off someone is, or far too far when they're on another floor.</summary>
	internal float Gap( GameObject target )
	{
		var between = target.WorldPosition - WorldPosition;
		return MathF.Abs( between.z ) > 80 ? between.Length + 80 : between.WithZ( 0 ).Length;
	}

	internal bool ArmsHeld => _parts.Any( part => part.HoldsArms );

	// The claws are a part of their own, which swings on the move.
	protected override void UpdateAttack( GameObject target, float distance, float meleeRange ) { }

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
		if ( NextFlinch <= 0 && damage.AcceptedDamage >= MaxHealth * StaggerShare && (tags.Contains( DamageTags.Explosion ) || tags.Contains( "melee" ) || tags.Contains( "slash" ))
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
		if ( Game.Random.Float() < MedicDrop ) SupplyBox.Throw( GameObject, mount, "models/weapons/w_medicbox.mdl", true, from, Vector3.Up * 120 );
		else if ( Game.Random.Float() < AmmoDrop ) SupplyBox.Throw( GameObject, mount, "models/weapons/w_box.mdl", false, from, Vector3.Up * 120 );
		base.OnDeath( death );
	}

	/// <summary>A zombie rat's model has no ragdoll; it falls on its side as an animal without one does.</summary>
	protected override GameObject CreateRagdoll()
	{
		if ( Renderer.IsValid() && Renderer.Model is { } model && !(model.Physics?.Parts.Count > 1) ) return Animal.Fall( Renderer, GameObject.Name );
		var corpse = base.CreateRagdoll();
		if ( !Topples || !corpse.IsValid() ) return corpse;
		// The higher a part, the harder it is pushed, so that the body tips over sideways.
		var side = WorldRotation.Right * (Game.Random.Int( 0, 1 ) == 0 ? 1 : -1);
		foreach ( var part in corpse.GetComponentsInChildren<Rigidbody>( true ) )
			part.Velocity += side * Math.Max( part.WorldPosition.z - WorldPosition.z, 0 ) * 3;
		return corpse;
	}

	/// <summary>One voice: a new cry cuts the last one short.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal void Cry( string line )
	{
		if ( Application.IsHeadless || Sounds.Sound( $"{Cries}.{line}", MountContent.Of( GameObject ) ) is not { } sound ) return;
		_voice?.Stop( 0.1f );
		// The last one outlives the zombie.
		if ( line.StartsWith( "Death", StringComparison.Ordinal ) ) Sound.Play( sound, EyePosition );
		else _voice = GameObject.PlaySound( sound );
	}

	protected override void OnDestroy()
	{
		_voice?.Stop( 0.1f );
		// The body stays behind as the ragdoll, without what it did.
		Show( true );
		foreach ( var part in _parts ) if ( part.IsValid() ) part.Destroy();
		base.OnDestroy();
	}
}

/// <summary>Something a kind of zombie does. They're asked in order, and the claws come last.</summary>
public abstract class ZombieBehaviour : CreatureBehaviour
{
	protected Zombie Zombie => Npc as Zombie;
	protected string Mount => MountContent.Of( GameObject );

	/// <summary>Whether its hands are busy, so that it doesn't claw.</summary>
	internal virtual bool HoldsArms => false;
	internal virtual bool CanStagger => true;
	/// <summary>The pace it needs now, or null to leave it alone.</summary>
	internal virtual float? Speed => null;

	/// <summary>The zombie was sent reeling, which ends whatever it was doing.</summary>
	internal virtual void Interrupt() { }
	internal virtual void OnStruck( GameObject victim ) { }
	/// <summary>On every machine, while the zombie stands or moves by itself.</summary>
	internal virtual void Pose( AnimationPlayer player ) { }

	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [];
	protected override void OnConfigure( Model model, ModelSequences sequences ) { }

	/// <summary>When a clip's event of this name comes, in seconds.</summary>
	protected float Moment( ModelSequences sequences, string clip, string name, float otherwise ) =>
		(sequences.Get( clip )?.Events.FirstOrDefault( e => e.Name == name )?.Cycle ?? otherwise) * Duration( clip, 1 );

	protected bool CanSee( GameObject target )
	{
		var hit = Scene.Trace.Ray( Npc.EyePosition, Npcs.CapturePoint( target ) ).IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "npc", "projectile", "playerclip" ).Run();
		return !hit.Hit || hit.GameObject?.Root == target.Root;
	}

	/// <summary>Everyone alive within reach of a point that the zombie is after.</summary>
	protected IEnumerable<GameObject> Victims( Vector3 center, float radius )
	{
		var found = new HashSet<GameObject>();
		foreach ( var thing in Scene.FindInPhysics( new Sphere( center, radius ) ) )
		{
			var victim = thing.GetComponentInParent<PlayerController>()?.GameObject ?? thing.GetComponentInParent<BaseNpc>()?.GameObject;
			if ( victim.IsValid() && victim != GameObject && found.Add( victim ) && Npcs.HealthOf( victim ) is { Health: > 0 } && Npc.GetDisposition( victim ) == Disposition.Hostile )
				yield return victim;
		}
	}

	protected GameObject Anchor( string attachment ) => Npc.Renderer?.GetAttachmentObject( attachment ) ?? Npc.Renderer?.GameObject;
}

/// <summary>A new zombie climbs out of the ground.</summary>
[Hide]
public sealed class ZombieRise : ZombieBehaviour
{
	/// <summary>Set once it's up, so that a saved one doesn't do it again.</summary>
	[Property] public bool Up { get; set; }
	[Sync( SyncFlags.FromHost )] bool Rising { get; set; }
	string _clip;
	float _length;
	TimeSince _began;

	internal override bool CanStagger => !Rising;
	internal override bool HoldsArms => Rising;
	public override string Animation => Rising ? _clip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_clip, false)];

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = sequences.FindActivity( "ACT_SPAWN" );
		_length = Duration( _clip, 0 );
	}

	public override bool Think( GameObject target )
	{
		if ( !Up )
		{
			Up = true;
			Rising = _clip is not null;
			_began = 0;
		}
		else if ( Rising && _began >= _length ) Rising = false;
		if ( Rising ) Zombie.Halt();
		return Rising;
	}
}

/// <summary>Twitches where it was hit, over whatever it's doing.</summary>
[Hide]
public sealed class ZombieFlinch : ZombieBehaviour
{
	string[] _clips = [];
	TimeUntil _next;

	public override IEnumerable<string> GestureChoices => _clips;

	protected override void OnConfigure( Model model, ModelSequences sequences ) =>
		_clips = sequences.All.Where( s => s.Delta && s.Name.StartsWith( "flinch_", StringComparison.OrdinalIgnoreCase ) && model.AnimationClips().ContainsKey( s.Name ) ).Select( s => s.Name ).ToArray();

	internal void Flinch( Component.IDamageable.DamageEvent damage )
	{
		if ( _next > 0 ) return;
		var part = NpcFlinch.HitRegion( damage.DamageInfo ).Gesture switch
		{
			"ACT_GESTURE_FLINCH_HEAD" => "head",
			"ACT_GESTURE_FLINCH_STOMACH" => "stomach",
			"ACT_GESTURE_FLINCH_LEFTARM" => "arm_left",
			"ACT_GESTURE_FLINCH_RIGHTARM" => "arm_right",
			"ACT_GESTURE_FLINCH_LEFTLEG" => "leg_left",
			"ACT_GESTURE_FLINCH_RIGHTLEG" => "leg_right",
			_ => "chest"
		};
		var clip = $"flinch_{part}";
		// The head and trunk go a different way for each side that they're hit from.
		if ( !part.Contains( '_' ) && damage.Instigator is { IsValid: true } attacker )
		{
			var from = WorldRotation.Inverse * (attacker.WorldPosition - WorldPosition).WithZ( 0 ).Normal;
			clip += from.x > 0.7f ? "" : from.x < -0.7f ? "_rear" : from.y > 0 ? "_left" : "_right";
		}
		if ( !_clips.Contains( clip, StringComparer.OrdinalIgnoreCase ) ) return;
		_next = 0.25f;
		PlayGesture( _clips.First( name => name.Equals( clip, StringComparison.OrdinalIgnoreCase ) ) );
	}
}
