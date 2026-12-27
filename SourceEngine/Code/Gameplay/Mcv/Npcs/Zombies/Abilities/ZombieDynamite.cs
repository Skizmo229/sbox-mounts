using System;

namespace Source1.Mcv;

/// <summary>
/// Makes a zombie light its dynamite, run at its prey and blow up beside them. Killed with lit dynamite, it blows up where it falls.
/// </summary>
[Title( "MCV Zombie Dynamite" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieDynamite : ZombieBehaviour, INpcPart
{
	/// <summary>Damage of the explosion.</summary>
	[Property] public float Damage { get; set; } = 42;
	/// <summary>Radius of the explosion, in inches.</summary>
	[Property] public float Radius { get; set; } = 224;
	/// <summary>Running speed once the dynamite is lit, in inches per second.</summary>
	[Property] public float RushSpeed { get; set; } = 315;

	// Chosen for this mount. The game's settings have none of these.

	/// <summary>Distance from the prey at which the zombie lights the dynamite, in inches.</summary>
	const float IgniteRange = 700;
	/// <summary>Distance from the prey at which it blows up, in inches.</summary>
	const float DetonateRange = 64;
	/// <summary>Seconds from starting to light the dynamite to the explosion, if the zombie doesn't get near enough before.</summary>
	const float FuseTime = 7;

	/// <summary>Whether the clip of lighting the dynamite is playing.</summary>
	[Sync( SyncFlags.FromHost )] bool IsLighting { get; set; }
	[Sync( SyncFlags.FromHost )] bool IsLit { get; set; }
	string _lightClip;
	string _litIdleClip;
	string _litWalkClip;
	string _litRunClip;
	/// <summary>Seconds from the start of the clip until the dynamite is lit.</summary>
	float _ignitionTime;
	float _clipDuration;
	TimeSince _sinceStart;
	bool _explodesNextUpdate;
	bool _hasExploded;
	GameObject _fuseEffect;
	SoundHandle _fuseSound;

	public override string Animation => IsLighting ? _lightClip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices =>
		[(_lightClip, false), (_litIdleClip, true), (_litWalkClip, true), (_litRunClip, true)];
	internal override bool KeepsArmsBusy => IsLighting || IsLit;
	internal override bool CanStagger => !IsLit;
	internal override float? ChaseSpeed => IsLit ? RushSpeed : null;
	public override string TranslateActivity( string activity )
	{
		if ( !IsLit ) return null;
		return activity switch
		{
			"ACT_IDLE" => _litIdleClip,
			"ACT_WALK" => _litWalkClip,
			"ACT_RUN" => _litRunClip,
			_ => null
		};
	}

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_lightClip = sequences.FindActivity( "ACT_GRENADE_PINPULL" );
		_litIdleClip = sequences.FindActivity( "ACT_IDLE_GRENADE" );
		_litWalkClip = sequences.FindActivity( "ACT_WALK_GRENADE" );
		_litRunClip = sequences.FindActivity( "ACT_RUN_GRENADE" );
		_ignitionTime = GetEventTime( sequences, _lightClip, "AE_ZOMBINE_PULLPIN", 0.28f );
		_clipDuration = Duration( _lightClip, 1 );
	}

	internal override void Interrupt() => IsLighting = false;

	public override bool Think( GameObject target )
	{
		if ( IsLit && (_sinceStart >= FuseTime || target.IsValid() && Zombie.GetGroundDistance( target ) <= DetonateRange) )
		{
			// The explosion kills the zombie, which must not happen inside its own Think.
			_explodesNextUpdate = true;
			return true;
		}
		if ( IsLighting )
		{
			if ( !IsLit && _sinceStart >= _ignitionTime ) IsLit = true;
			if ( _sinceStart >= _clipDuration )
			{
				IsLighting = false;
				Zombie.PlayVoice( "AttackSpecial" );
			}
			Zombie.Halt( target );
			return true;
		}
		if ( IsLit || _lightClip is null || !target.IsValid() || Zombie.AreArmsBusy || Npc.IsAirborne
			|| Zombie.GetGroundDistance( target ) > IgniteRange || !Zombie.SeesPrey || !HasLineOfSight( target ) ) return false;
		IsLighting = true;
		_sinceStart = 0;
		return true;
	}

	void INpcPart.OnNpcDeath( Component.IDamageable.DeathEvent death )
	{
		if ( IsLit ) Explode();
	}

	/// <summary>Also kills the zombie if it is still alive.</summary>
	void Explode()
	{
		if ( _hasExploded ) return;
		_hasExploded = true;
		var position = WorldPosition + Vector3.Up * 36;
		new Explosion
		{
			Source = GameObject,
			Attacker = GameObject,
			Position = position,
			Radius = Radius,
			Damage = Damage,
			ForceScale = 1.5f,
			Prefab = MountContent.Prefab( MountName, "explosion" )
		}.Spawn( playPrefabSound: false, playPrefabParticle: false );
		var particle = BlastEffects.FindParticle( Scene, MountName, "handgrenade", position );
		Projectile.ExplosionEffects( position, MountName, -1, Damage, particle, default, "BaseGrenade.Explode" );
		if ( Npc.Health <= 0 ) return;
		var selfDamage = new DamageInfo( Npc.MaxHealth * 10, GameObject, GameObject ) { Position = position, Origin = WorldPosition };
		selfDamage.Tags.Add( DamageTags.Explosion );
		((IDamageable)Npc).OnDamage( selfDamage );
	}

	protected override void OnUpdate()
	{
		if ( _explodesNextUpdate )
		{
			_explodesNextUpdate = false;
			Explode();
			return;
		}
		if ( Application.IsDedicatedServer ) return;
		var show = IsLit && Npc.IsValid() && Npc.Health > 0;
		if ( show == _fuseEffect.IsValid() ) return;
		if ( !show )
		{
			StopFuseEffects();
			return;
		}
		_fuseEffect = MountedEffects.Attach( "vietnam_weaponeffect_dynamite_fuse", GetEffectAnchor( "dynamite" ), MountName );
		if ( _fuseSound is null && Sounds.Sound( "Weapon_C4.FuseBurningLoop", MountName ) is { } hiss )
			_fuseSound = GameObject.PlaySound( hiss );
	}

	void StopFuseEffects()
	{
		NpcEffects.Stop( ref _fuseEffect );
		_fuseSound?.Stop();
		_fuseSound = null;
	}

	protected override void OnDisabled() => StopFuseEffects();
}
