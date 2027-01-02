using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// One of the game's zombies. It wanders around until it sees an enemy, then runs them down. What only some kinds do is in
/// <see cref="ZombieBehaviour"/> components beside this one. The numbers are the game's own, from cfg/zombie_skill.cfg.
/// </summary>
[Title( "MCV Zombie" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class Zombie : CreatureNpc, Component.INetworkSpawn, ITeamMember, ITripwireEvader, IBlindInSmoke
{
	/// <summary>
	/// The engine's own property, with a slider in the Sandbox game's menu. Without limits, the menu shows a bare number there. More health
	/// than the zombie began with counts as full health.
	/// </summary>
	[Property, Title( "Health" ), Range( 1, 10000 ), Step( 1 ), ClientEditable]
	public new float Health
	{
		get => base.Health;
		set
		{
			base.Health = value;
			if ( Networking.IsHost && value > MaxHealth ) MaxHealth = value;
		}
	}

	/// <summary>Prefix of the zombie's sound scripts, such as Vietnam_Zombie_Horde.</summary>
	[Property] public string SoundPrefix { get; set; } = "Vietnam_Zombie_Horde";
	/// <summary>Models to pick the body from. Empty keeps the prefab's model.</summary>
	[Property] public List<string> ModelChoices { get; set; } = [];
	/// <summary>Models to pick a hat from. Empty for no hat.</summary>
	[Property] public List<string> HatChoices { get; set; } = [];
	/// <summary>Chance to have a hat, from 0 to 1.</summary>
	[Property] public float HatChance { get; set; } = 0.5f;
	/// <summary>Skins of the model to pick from. Empty keeps the first skin.</summary>
	[Property] public List<int> SkinChoices { get; set; } = [];
	/// <summary>Choices of body groups that are the same on every zombie of this kind, such as a burning hound's flames.</summary>
	[Property] public Dictionary<string, int> BodyGroups { get; set; } = [];
	/// <summary>
	/// Whether the body is pushed over when the zombie dies. The elephant's ragdoll would stay standing on its four stiff legs.
	/// </summary>
	[Property] public bool FallsOverOnDeath { get; set; }
	/// <summary>In inches per second.</summary>
	[Property] public float WalkSpeed { get; set; } = 125;
	/// <summary>In inches per second.</summary>
	[Property] public float RunSpeed { get; set; } = 225;
	/// <summary>Whether fire does the zombie no harm.</summary>
	[Property] public bool Fireproof { get; set; }
	/// <summary>Whether the zombie runs under a mine's tripwire without setting it off.</summary>
	[Property] public bool FitsUnderTripwires { get; set; }
	/// <summary>A melee hit or explosion makes the zombie stagger if it takes this fraction of its full health at once.</summary>
	[Property] public float StaggerHealthFraction { get; set; } = 0.25f;
	/// <summary>Chance to drop a medical box on death, from 0 to 1.</summary>
	[Property] public float MedicDropChance { get; set; }
	/// <summary>Chance to drop an ammunition box on death if there is no medical box, from 0 to 1.</summary>
	[Property] public float AmmoDropChance { get; set; }

	/// <summary>
	/// Dye of the clothes. White keeps the game's own color. Only works for zombies of the horde: their textures mark the cloth for tinting
	/// ($blendtintbybasealpha), and those of the other zombies don't.
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Clothes" )] public Color ClothesColor { get; set; } = Color.White;
	/// <summary>Dyes the clothes in a random color when the zombie spawns, or when this is switched on later.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Clothes" )] public bool RandomClothesColor { get; set; }

	/// <summary>Null for no hat.</summary>
	[Sync( SyncFlags.FromHost )] public string HatModel { get; private set; }
	/// <summary>Picks the skin and body groups, the same on every machine. From 0 to 1000.</summary>
	[Sync( SyncFlags.FromHost )] public int AppearanceSeed { get; private set; }

	TimeUntil _nextCry;
	TimeUntil _nextPainSound;
	Model _ragdollSetFor;
	SoundHandle _voice;
	ZombieBehaviour[] _zombieBehaviours = [];

	Teams.FlagSide? ITeamMember.Team => Teams.FlagSide.Zombies;

	// Here ZombieFlinch plays the small flinches and ReactToHit the stagger, instead of the base class by the model's activities.
	private protected override bool IsFlinchGesture( string activity ) => false;
	private protected override bool IsFullFlinch( string activity ) => activity == "ACT_SHOVED";

	void INetworkSpawn.OnNetworkSpawn( Connection owner ) => PickAppearance();

	protected override void OnStart()
	{
		PickAppearance();
		base.OnStart();
		_zombieBehaviours = GetComponents<ZombieBehaviour>().ToArray();
		_nextCry = Game.Random.Float( 2, 8 );
	}

	/// <summary>Zombies stay friendly to monsters and to each other, even when one is hit by another's bullet.</summary>
	protected override void SetupRelationships()
	{
		base.SetupRelationships();
		SetRelationship( Factions.Monster, Disposition.Friendly );
	}

	private protected override (string Idle, string Walk, string Run) LocomotionClips( ModelSequences sequences )
	{
		// The model has several walks and runs. The seed is the same on every machine.
		var seed = GameObject.Id.GetHashCode();
		var walk = sequences.PickActivity( "ACT_WALK", seed ) ?? Move;
		return (sequences.FindActivity( "ACT_IDLE", Idle ), walk, sequences.PickActivity( "ACT_RUN", seed ) ?? walk);
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsValid || Health <= 0 || !Renderer.IsValid() ) return;
		if ( Renderer.Model is { IsError: false } body ) NpcCorpse.PrepareRagdoll( Renderer, body, ref _ragdollSetFor );
		// Until its clips have loaded, the zombie would stand there with its arms out.
		SetBodyVisible( CurrentSequence is not null );
		if ( CurrentSequence is null ) return;
		ApplyAppearance();
		ApplyDye();
		if ( !Networking.IsHost || !NpcConVars.Enabled || _nextCry > 0 ) return;
		_nextCry = Game.Random.Float( 5, 14 );
		PlayVoice( "Idle" );
	}

	protected override void OnDestroy()
	{
		_voice?.Stop( 0.1f );
		// The body stays behind as the ragdoll.
		SetBodyVisible( true );
		foreach ( var behaviour in _zombieBehaviours )
			if ( behaviour.IsValid() ) behaviour.Destroy();
		base.OnDestroy();
	}

	private protected override void PlayLocomotion( AnimationPlayer player, SourceModelSequenceData sequence, string clip, Vector3 velocity,
		float rate )
	{
		base.PlayLocomotion( player, sequence, clip, velocity, rate );
		foreach ( var behaviour in _zombieBehaviours ) behaviour.ApplyPose( player );
	}

	/// <summary>Whether a behavior needs the arms, so that other attacks have to wait.</summary>
	internal bool AreArmsBusy => _zombieBehaviours.Any( behaviour => behaviour.KeepsArmsBusy );

	// ZombieClaws attacks instead, because the claws can swing while the zombie runs.
	protected override void UpdateAttack( GameObject target, float distance, float meleeRange ) { }

	/// <summary>Hits the first enemy that a swing passes through, or the props.</summary>
	private protected override bool SweepMelee( Vector3 from, Vector3 end, Vector3 center, string hitEvent )
	{
		var (victim, position, prop) = TraceMelee( from, end, center, AttackDamage );
		if ( !victim.IsValid() ) return prop is not null;
		var push = (CombatNpc.Body( victim ).Center - center).Normal * DamageForce.FromDamage( AttackDamage );
		Damage( victim, center, position, "melee", AttackDamage, impulse: push );
		foreach ( var behaviour in _zombieBehaviours ) behaviour.OnClawHit( victim );
		return true;
	}

	protected override void OnDamaging( IDamageable.DamageEvent damage )
	{
		if ( Fireproof && damage.DamageInfo.Tags.Contains( "burn" ) ) damage.AcceptedDamage = 0;
		base.OnDamaging( damage );
	}

	protected override void OnDamaged( IDamageable.DamageEvent damage )
	{
		// Turns on whoever was neutral until now
		if ( damage.Instigator.IsValid() && GetDisposition( damage.Instigator ) == Disposition.Neutral )
			SetRelationship( damage.Instigator, Disposition.Hostile, priority: 10 );
		base.OnDamaged( damage );
	}

	private protected override void ReactToHit( IDamageable.DamageEvent damage )
	{
		var tags = damage.DamageInfo.Tags;
		var isBlow = tags.Contains( DamageTags.Explosion ) || tags.Contains( "melee" ) || tags.Contains( "slash" );
		if ( NextFlinch <= 0 && damage.AcceptedDamage >= MaxHealth * StaggerHealthFraction && isBlow
			&& _zombieBehaviours.All( behaviour => behaviour.CanStagger ) && PlayFullFlinch( "ACT_SHOVED", Game.Random.Float( 4, 6 ) ) )
		{
			foreach ( var behaviour in _zombieBehaviours ) behaviour.Interrupt();
			return;
		}
		GetComponent<ZombieFlinch>()?.PlayFlinch( damage );
	}

	protected override void PlayAlertSound( GameObject target )
	{
		_nextCry = Game.Random.Float( 5, 14 );
		PlayVoice( "Alert" );
	}

	protected override void PlayPainSound( IDamageable.DamageEvent damage )
	{
		if ( _nextPainSound > 0 ) return;
		_nextPainSound = Game.Random.Float( 0.8f, 2 );
		PlayVoice( "Pain" );
	}

	protected override void OnDeath( IDamageable.DeathEvent death )
	{
		PlayVoice( death.DamageInfo?.Tags.Contains( "burn" ) == true ? "DeathFire" : "Death" );
		var mount = MountContent.Of( GameObject );
		var from = WorldPosition + Vector3.Up * 40;
		if ( Game.Random.Float() < MedicDropChance )
			SupplyBox.Throw( GameObject, mount, "models/weapons/w_medicbox.mdl", true, from, Vector3.Up * 120 );
		else if ( Game.Random.Float() < AmmoDropChance )
			SupplyBox.Throw( GameObject, mount, "models/weapons/w_box.mdl", false, from, Vector3.Up * 120 );
		base.OnDeath( death );
	}

	/// <summary>The body that stays behind: a ragdoll, or a stiff copy if the model has none.</summary>
	protected override GameObject CreateRagdoll()
	{
		if ( Renderer.IsValid() && Renderer.Model is { } model && !(model.Physics?.Parts.Count > 1) )
			return NpcCorpse.SpawnStiffOnSide( Renderer, GameObject.Name );
		var corpse = base.CreateRagdoll();
		if ( !FallsOverOnDeath || !corpse.IsValid() ) return corpse;
		// Pushes the higher parts harder, so that the body tips over sideways.
		var side = WorldRotation.Right * (Game.Random.Int( 0, 1 ) == 0 ? 1 : -1);
		foreach ( var part in corpse.GetComponentsInChildren<Rigidbody>( true ) )
			part.Velocity += side * Math.Max( part.WorldPosition.z - WorldPosition.z, 0 ) * 3;
		return corpse;
	}

	/// <summary>Plays one of the zombie's voice sounds on every machine. A new one cuts the last one short.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal void PlayVoice( string line )
	{
		if ( Application.IsHeadless || Sounds.Sound( $"{SoundPrefix}.{line}", MountContent.Of( GameObject ) ) is not { } sound ) return;
		_voice?.Stop( 0.1f );
		// The object is destroyed soon after death, so this sound can't be attached to it.
		if ( line.StartsWith( "Death", StringComparison.Ordinal ) ) Sound.Play( sound, EyePosition );
		else _voice = GameObject.PlaySound( sound );
	}
}
