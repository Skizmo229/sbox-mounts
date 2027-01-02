using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A chicken, rooster, water buffalo or rat. <see cref="AnimalBehaviour"/> decides what it does. The chicken and the rat are the game's
/// class CChicken, which has a rat mode. The rooster and the buffalo are only props there, so their behavior is made for this mount.
/// A <see cref="CreatureNpc.Friendly"/> animal follows the player who uses it, as the game's chickens do.
/// </summary>
[Title( "MCV Animal" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class Animal : CreatureNpc, Component.INetworkSpawn, ITripwireEvader
{
	/// <summary>
	/// The engine's own property, with a slider in the Sandbox game's menu. Without limits, the menu shows a bare number there. More health
	/// than the animal began with counts as full health.
	/// </summary>
	[Property, Title( "Health" ), Range( 1, 1000 ), Step( 1 ), ClientEditable]
	public new float Health
	{
		get => base.Health;
		set
		{
			base.Health = value;
			if ( Networking.IsHost && value > MaxHealth ) MaxHealth = value;
		}
	}

	/// <summary>Prefix of the animal's sound scripts, such as Vietnam_Creature_Chicken.</summary>
	[Property] public string SoundPrefix { get; set; }
	/// <summary>Run clip of a model that marks none as ACT_RUN. The walk clip is <see cref="CreatureNpc.Move"/>.</summary>
	[Property] public string Run { get; set; }
	/// <summary>In inches per second. 0 takes the walk clip's own speed, so that the feet don't slide.</summary>
	[Property] public float WalkSpeed { get; set; }
	/// <summary>In inches per second. 0 takes the run clip's own speed, so that the feet don't slide.</summary>
	[Property] public float RunSpeed { get; set; }
	/// <summary>How near people may come before the animal moves off, in inches. 0 lets them walk right up to it.</summary>
	[Property] public float ShyDistance { get; set; } = 120;
	/// <summary>How far away a shot still scares the animal, in inches.</summary>
	[Property] public float HearingRange { get; set; } = 1500;
	/// <summary>Seconds that the animal keeps fleeing after the last scare.</summary>
	[Property] public float PanicTime { get; set; } = 6;
	/// <summary>How far the animal wanders from its home, in inches.</summary>
	[Property] public float WanderRadius { get; set; } = 256;
	/// <summary>Whether the animal charges and rams whoever hurts it, instead of fleeing.</summary>
	[Property] public bool ChargesAttackers { get; set; }
	/// <summary>Damage of a ram, if the animal charges.</summary>
	[Property] public float RamDamage { get; set; } = 30;
	/// <summary>Whether an explosion tears the animal apart, so that no body is left.</summary>
	[Property] public bool GibsOnExplosion { get; set; }
	/// <summary>Whether the animal runs under a mine's tripwire without setting it off.</summary>
	[Property] public bool FitsUnderTripwires { get; set; }

	/// <summary>Picks one of the model's skins. From 0 to 99, or -1 until the host has chosen it.</summary>
	[Sync( SyncFlags.FromHost )] public int SkinSeed { get; private set; } = -1;

	bool _isGibbed;
	Model _skinSetFor;
	Model _ragdollSetFor;
	TimeUntil _nextPainSound;

	public override string Faction => "Animal";
	// Soldiers and zombies ignore animals, and animals ignore everyone.
	protected override void SetupRelationships() { }
	protected override GameObject SelectCombatTarget() => null;

	private protected override (string Idle, string Walk, string Run) LocomotionClips( ModelSequences sequences )
	{
		var walk = sequences.FindActivity( "ACT_WALK", Move );
		var run = sequences.FindActivity( "ACT_RUN", Run ?? walk );
		// The rat's walk and run are the same animation by two names. With both, it would keep changing between them.
		if ( sequences.Get( walk ) is { GroundSpeed: > 0 } slow && sequences.Get( run )?.GroundSpeed == slow.GroundSpeed ) run = walk;
		return (sequences.FindActivity( "ACT_IDLE", Idle ), walk, run);
	}

	void INetworkSpawn.OnNetworkSpawn( Connection owner ) => PickSkin();

	protected override void OnStart()
	{
		PickSkin();
		base.OnStart();
	}

	void PickSkin()
	{
		if ( !Networking.IsHost || SkinSeed >= 0 ) return;
		SkinSeed = Game.Random.Int( 0, 99 );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsValid || Health <= 0 || !Renderer.IsValid() || Renderer.Model is not { IsError: false } body ) return;
		if ( body.Physics?.Parts.Count > 0 ) NpcCorpse.PrepareRagdoll( Renderer, body, ref _ragdollSetFor );
		if ( _skinSetFor == body || SkinSeed < 0 ) return;
		_skinSetFor = body;
		if ( body.MaterialGroupCount > 1 ) Renderer.MaterialGroup = body.GetMaterialGroupName( SkinSeed % body.MaterialGroupCount );
	}

	/// <summary>Plays one of the animal's sounds on every machine, such as Idle or Panic, if the game has it.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal void PlayVoice( string line )
	{
		if ( Application.IsHeadless || string.IsNullOrEmpty( SoundPrefix )
			|| Sounds.Sound( $"{SoundPrefix}.{line}", MountContent.Of( GameObject ) ) is not { } sound ) return;
		// The object is destroyed soon after death, so this sound can't be attached to it.
		if ( line == "Death" ) Sound.Play( sound, WorldPosition + Vector3.Up * 16 );
		else GameObject.PlaySound( sound );
	}

	protected override void PlayAlertSound( GameObject target ) { }

	protected override void PlayPainSound( IDamageable.DamageEvent damage )
	{
		if ( _nextPainSound > 0 ) return;
		_nextPainSound = Game.Random.Float( 0.6f, 1.4f );
		PlayVoice( "Pain" );
	}

	protected override void OnDamaged( IDamageable.DamageEvent damage )
	{
		// Turns on whoever was neutral until now, so that soldiers see a charging buffalo as an enemy
		if ( !Passive && damage.Instigator.IsValid() && GetDisposition( damage.Instigator ) == Disposition.Neutral )
			SetRelationship( damage.Instigator, Disposition.Hostile, priority: 10 );
		base.OnDamaged( damage );
	}

	protected override void OnDeath( IDamageable.DeathEvent death )
	{
		var tags = death.DamageInfo?.Tags;
		// As the game does with its chickens.
		_isGibbed = GibsOnExplosion && tags is not null && (tags.Contains( DamageTags.Explosion ) || tags.Contains( "blast" ));
		if ( _isGibbed )
			ZombieEffects.PlayEffect( MountContent.Of( GameObject ), "vietnam_impact_blood_gib_small",
				WorldPosition + Vector3.Up * 8, Rotation.Identity, "BaseCombatCharacter.CorpseGib" );
		PlayVoice( "Death" );
		base.OnDeath( death );
	}

	/// <summary>
	/// The body that stays behind, or null if an explosion tore the animal apart. A model without a real ragdoll falls on its side in the
	/// pose it died in, instead of staying on its feet.
	/// </summary>
	protected override GameObject CreateRagdoll()
	{
		if ( _isGibbed )
		{
			if ( Renderer.IsValid() ) Renderer.Enabled = false;
			return null;
		}
		// A real ragdoll has a physics body per limb. The rooster's model has one in all, the buffalo's and the rat's have none.
		if ( !Renderer.IsValid() || Renderer.Model is not { } model || model.Physics?.Parts.Count > 1 ) return base.CreateRagdoll();
		return NpcCorpse.SpawnStiffOnSide( Renderer, GameObject.Name );
	}
}
