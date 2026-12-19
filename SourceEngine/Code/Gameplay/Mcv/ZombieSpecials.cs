using System;

namespace Source1.Mcv;

/// <summary>Burns whoever it touches.</summary>
[Title( "MCV Zombie Fire" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieFire : ZombieBehaviour
{
	[Property] public float Damage { get; set; } = 1;
	[Property] public float Interval { get; set; } = 0.2f;
	/// <summary>How long the game leaves them burning.</summary>
	[Property] public float BurnTime { get; set; } = 2;

	const float Reach = 44;
	TimeUntil _next;

	// Whoever is set alight burns for five seconds here, and so for less each second, which comes to the same.
	void Ignite( GameObject victim ) => Burning.Ignite( victim, GameObject, GameObject, Damage / Interval * BurnTime / 5 );

	internal override void OnStruck( GameObject victim ) => Ignite( victim );

	public override bool Think( GameObject target )
	{
		if ( _next > 0 ) return false;
		_next = Interval;
		var center = WorldPosition + Vector3.Up * 36;
		foreach ( var victim in Victims( center, Reach ).ToArray() )
		{
			if ( Zombie.Gap( victim ) > Reach || !CanSee( victim ) ) continue;
			Npc.Damage( victim, center, Npcs.CapturePoint( victim ), "burn", Damage );
			Ignite( victim );
		}
		return false;
	}
}

/// <summary>Lights its dynamite, runs at its prey and goes off with it. Killed first, it goes off where it falls.</summary>
[Title( "MCV Zombie Dynamite" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieDynamite : ZombieBehaviour, INpcPart
{
	[Property] public float Damage { get; set; } = 42;
	[Property] public float Radius { get; set; } = 224;
	[Property] public float RushSpeed { get; set; } = 315;

	// Not in the game's settings: how near it lights the fuse, how near it goes off, and how long the fuse is.
	const float LightRange = 700, BlastRange = 64, Fuse = 7;
	[Sync( SyncFlags.FromHost )] bool Pulling { get; set; }
	[Sync( SyncFlags.FromHost )] bool Lit { get; set; }
	string _pull, _idle, _walk, _run;
	float _lights, _length;
	TimeSince _began;
	bool _blow, _blown;
	GameObject _spark;
	SoundHandle _hiss;

	public override string Animation => Pulling ? _pull : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_pull, false), (_idle, true), (_walk, true), (_run, true)];
	internal override bool HoldsArms => Pulling || Lit;
	internal override bool CanStagger => !Lit;
	internal override float? Speed => Lit ? RushSpeed : null;
	public override string TranslateActivity( string activity ) => !Lit ? null : activity switch { "ACT_IDLE" => _idle, "ACT_WALK" => _walk, "ACT_RUN" => _run, _ => null };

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
			// Not here: it dies of it, and the zombie is still in the middle of its own thinking.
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
		if ( Lit || _pull is null || !target.IsValid() || Zombie.ArmsHeld || Npc.IsAirborne || Zombie.Gap( target ) > LightRange || !Zombie.SeesPrey || !CanSee( target ) ) return false;
		Pulling = true;
		_began = 0;
		return true;
	}

	void INpcPart.OnNpcDeath( Component.IDamageable.DeathEvent death )
	{
		if ( Lit ) Explode();
	}

	void Explode()
	{
		if ( _blown ) return;
		_blown = true;
		var position = WorldPosition + Vector3.Up * 36;
		new Explosion { Source = GameObject, Attacker = GameObject, Position = position, Radius = Radius, Damage = Damage, ForceScale = 1.5f, Prefab = MountContent.Prefab( Mount, "explosion" ) }
			.Spawn( playPrefabSound: false, playPrefabParticle: false );
		Projectile.ExplosionEffects( position, Mount, -1, Damage, Blasts.Particle( Scene, Mount, "handgrenade", position ), default, "BaseGrenade.Explode" );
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

	void Quiet()
	{
		if ( _spark.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _spark );
		_spark = null;
		_hiss?.Stop();
		_hiss = null;
	}

	protected override void OnDisabled() => Quiet();
}

/// <summary>Stands and screams, which hurts everyone around who can see it.</summary>
[Title( "MCV Zombie Scream" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieScream : ZombieBehaviour
{
	[Property] public float Radius { get; set; } = 320;
	[Property] public float Interval { get; set; } = 0.2f;
	[Property] public float Length { get; set; } = 2.5f;

	// Not in the game's settings: what each moment of it does, and how long until the next.
	const float Damage = 1, Cooldown = 10;
	[Sync( SyncFlags.FromHost )] bool Screaming { get; set; }
	string _clip;
	float _length;
	TimeSince _began;
	TimeUntil _next = 1, _nextHarm;
	GameObject _wave;

	public override string Animation => Screaming ? _clip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_clip, false)];
	internal override bool HoldsArms => Screaming;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = sequences.FindActivity( "ACT_SCREAM" );
		_length = Duration( _clip, 1 );
	}

	internal override void Interrupt()
	{
		Screaming = false;
		_next = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( !Screaming )
		{
			if ( _clip is null || !target.IsValid() || _next > 0 || Zombie.ArmsHeld || Npc.IsAirborne || Zombie.Gap( target ) > Radius * 0.8f || !CanSee( target ) ) return false;
			Screaming = true;
			_began = 0;
			_nextHarm = 0.3f;
			Zombie.Cry( "Attack" );
			ExplosionEffect.Shake( WorldPosition, 10, Radius * 1.5f, Length );
		}
		Zombie.Halt( target );
		if ( _began <= Length && _nextHarm <= 0 )
		{
			_nextHarm = Interval;
			foreach ( var victim in Victims( Npc.EyePosition, Radius ).ToArray() )
				if ( CanSee( victim ) ) Npc.Damage( victim, Npc.EyePosition, Npcs.CapturePoint( victim ), "sonic", Damage );
		}
		if ( _began >= _length ) Interrupt();
		return true;
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var show = Screaming && Npc.IsValid() && Npc.Health > 0;
		if ( show && !_wave.IsValid() ) _wave = MountedEffects.Attach( "vietnam_zombies_screamer_scream_cont", Anchor( "mouth" ), Mount );
		else if ( !show && _wave.IsValid() ) Stop();
	}

	void Stop()
	{
		if ( _wave.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _wave );
		_wave = null;
	}

	protected override void OnDisabled() => Stop();
}
