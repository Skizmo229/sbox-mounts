using System;

namespace Source1.Mcv;

/// <summary>
/// Makes a zombie light its dynamite, run at its prey and blow up beside them. If it is killed after lighting the
/// dynamite, it blows up where it falls.
/// </summary>
[Title( "MCV Zombie Dynamite" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieDynamite : ZombieBehaviour, INpcPart
{
	/// <summary>Damage of the explosion.</summary>
	[Property] public float Damage { get; set; } = 42;
	/// <summary>Radius of the explosion, in inches.</summary>
	[Property] public float Radius { get; set; } = 224;
	/// <summary>Running speed once the dynamite is lit, in inches a second.</summary>
	[Property] public float RushSpeed { get; set; } = 315;

	// The game's settings have none of these, so the numbers are ours: how near the prey must be to light the dynamite and to blow up, in
	// inches. If the zombie doesn't get that near, it blows up this many seconds (Fuse) after it starts to light the dynamite.
	const float LightRange = 700, BlastRange = 64, Fuse = 7;
	/// <summary>Whether the zombie is lighting the dynamite now.</summary>
	[Sync( SyncFlags.FromHost )] bool Pulling { get; set; }
	/// <summary>Whether the dynamite is lit.</summary>
	[Sync( SyncFlags.FromHost )] bool Lit { get; set; }
	// The clips for lighting the dynamite, and for standing, walking and running with it.
	string _pull, _idle, _walk, _run;
	// In seconds from the start of the clip: when the dynamite is lit, and when the clip ends.
	float _lights, _length;
	TimeSince _began;
	// Whether to blow up in the next update, and whether that has happened.
	bool _blow, _blown;
	GameObject _spark;
	SoundHandle _hiss;

	public override string Animation => Pulling ? _pull : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_pull, false), (_idle, true), (_walk, true), (_run, true)];
	internal override bool HoldsArms => Pulling || Lit;
	internal override bool CanStagger => !Lit;
	internal override float? Speed => Lit ? RushSpeed : null;
	public override string TranslateActivity( string activity )
	{
		if ( !Lit ) return null;
		return activity switch
		{
			"ACT_IDLE" => _idle,
			"ACT_WALK" => _walk,
			"ACT_RUN" => _run,
			_ => null
		};
	}

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_pull = sequences.FindActivity( "ACT_GRENADE_PINPULL" );
		_idle = sequences.FindActivity( "ACT_IDLE_GRENADE" );
		_walk = sequences.FindActivity( "ACT_WALK_GRENADE" );
		_run = sequences.FindActivity( "ACT_RUN_GRENADE" );
		_lights = Moment( sequences, _pull, "AE_ZOMBINE_PULLPIN", 0.28f );
		_length = Duration( _pull, 1 );
	}

	internal override void Interrupt() => Pulling = false;

	public override bool Think( GameObject target )
	{
		if ( Lit && (_began >= Fuse || target.IsValid() && Zombie.Gap( target ) <= BlastRange) )
		{
			// The explosion kills the zombie, which must not happen in the middle of its own thinking. So it waits for the next update.
			_blow = true;
			return true;
		}
		if ( Pulling )
		{
			if ( !Lit && _began >= _lights ) Lit = true;
			if ( _began >= _length )
			{
				Pulling = false;
				Zombie.Cry( "AttackSpecial" );
			}
			Zombie.Halt( target );
			return true;
		}
		if ( Lit || _pull is null || !target.IsValid() || Zombie.ArmsHeld || Npc.IsAirborne
			|| Zombie.Gap( target ) > LightRange || !Zombie.SeesPrey || !CanSee( target ) ) return false;
		Pulling = true;
		_began = 0;
		return true;
	}

	void INpcPart.OnNpcDeath( Component.IDamageable.DeathEvent death )
	{
		if ( Lit ) Explode();
	}

	/// <summary>Blows up once, and kills the zombie if it is still alive.</summary>
	void Explode()
	{
		if ( _blown ) return;
		_blown = true;
		var position = WorldPosition + Vector3.Up * 36;
		new Explosion
		{
			Source = GameObject,
			Attacker = GameObject,
			Position = position,
			Radius = Radius,
			Damage = Damage,
			ForceScale = 1.5f,
			Prefab = MountContent.Prefab( Mount, "explosion" )
		}.Spawn( playPrefabSound: false, playPrefabParticle: false );
		var particle = Blasts.Particle( Scene, Mount, "handgrenade", position );
		Projectile.ExplosionEffects( position, Mount, -1, Damage, particle, default, "BaseGrenade.Explode" );
		if ( Npc.Health <= 0 ) return;
		var own = new DamageInfo( Npc.MaxHealth * 10, GameObject, GameObject ) { Position = position, Origin = WorldPosition };
		own.Tags.Add( DamageTags.Explosion );
		((IDamageable)Npc).OnDamage( own );
	}

	protected override void OnUpdate()
	{
		if ( _blow )
		{
			_blow = false;
			Explode();
			return;
		}
		if ( Application.IsDedicatedServer ) return;
		var show = Lit && Npc.IsValid() && Npc.Health > 0;
		if ( show == _spark.IsValid() ) return;
		if ( !show )
		{
			Quiet();
			return;
		}
		_spark = MountedEffects.Attach( "vietnam_weaponeffect_dynamite_fuse", Anchor( "dynamite" ), Mount );
		if ( _hiss is null && Sounds.Sound( "Weapon_C4.FuseBurningLoop", Mount ) is { } hiss ) _hiss = GameObject.PlaySound( hiss );
	}

	/// <summary>Ends the fuse's sparks and hiss.</summary>
	void Quiet()
	{
		if ( _spark.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _spark );
		_spark = null;
		_hiss?.Stop();
		_hiss = null;
	}

	protected override void OnDisabled() => Quiet();
}
