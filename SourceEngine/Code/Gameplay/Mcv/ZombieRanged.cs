using System;

namespace Source1.Mcv;

/// <summary>Throws punji spikes from a distance, and charges once it's badly hurt.</summary>
[Title( "MCV Zombie Spikes" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieSpikes : ZombieBehaviour
{
	[Property] public float Damage { get; set; } = 16;
	[Property] public float Velocity { get; set; } = 1220;
	[Property] public float ChargeSpeed { get; set; } = 255;

	// Not in the game's settings: from how near and far it throws, how long it waits, and how hurt it must be to charge.
	const float Nearest = 180, Farthest = 1400, Wait = 3, ChargeHealth = 0.4f;
	[Sync( SyncFlags.FromHost )] bool Throwing { get; set; }
	[Sync( SyncFlags.FromHost )] bool Charging { get; set; }
	/// <summary>Whether a spike is in its hand.</summary>
	[Sync( SyncFlags.FromHost )] bool Armed { get; set; } = true;
	string _throw, _run;
	float _release, _pull, _length;
	TimeSince _began;
	TimeUntil _next = 1;
	bool _thrown;

	public override string Animation => Throwing ? _throw : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_throw, false), (_run, true)];
	public override string TranslateActivity( string activity ) => Charging && activity == "ACT_RUN" ? _run : null;
	internal override bool HoldsArms => Throwing;
	internal override float? Speed => Charging ? ChargeSpeed : null;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_throw = sequences.FindActivity( "ACT_ATTACK_THROW" );
		_run = sequences.FindActivity( "ACT_RUN_CHARGE" );
		_length = Duration( _throw, 1 );
		_release = Moment( sequences, _throw, "AE_NBZ_ATTACK_THROW", 0.15f );
		_pull = (sequences.Get( _throw )?.Events.LastOrDefault( e => e.Name == "AE_CL_BODYGROUP_SET_VALUE" )?.Cycle ?? 0.65f) * _length;
	}

	protected override void OnUpdate()
	{
		if ( Npc.IsValid() && Npc.Renderer?.Model is { } model && model.Parts.Get( "punji_stick" ) is not null ) Npc.Renderer.SetBodyGroup( "punji_stick", Armed ? 0 : 1 );
	}

	internal override void Interrupt()
	{
		Throwing = false;
		Armed = true;
		_next = Wait;
	}

	internal override void OnStruck( GameObject victim )
	{
		if ( Charging ) PlaySound( "Vietnam_Zombie_Punji.ChargeHit" );
	}

	public override bool Think( GameObject target )
	{
		if ( Throwing )
		{
			Zombie.Halt( _thrown ? null : target );
			if ( !_thrown && _began >= _release )
			{
				_thrown = true;
				Armed = false;
				if ( target.IsValid() ) Throw( target );
			}
			if ( !Armed && _began >= _pull ) Armed = true;
			// The rest of the clip only settles.
			if ( _began >= _pull + 0.6f || _began >= _length ) Interrupt();
			return true;
		}
		if ( !target.IsValid() || Npc.IsAirborne || _throw is null ) return false;
		if ( !Charging && Npc.Health < Npc.MaxHealth * ChargeHealth && _run is not null )
		{
			Charging = true;
			Zombie.Cry( "Charge" );
		}
		var gap = Zombie.Gap( target );
		if ( Charging || _next > 0 || Zombie.ArmsHeld || gap < Nearest || gap > Farthest || !Zombie.SeesPrey || !CanSee( target ) ) return false;
		Throwing = true;
		_thrown = false;
		_began = 0;
		Zombie.Halt( target );
		return true;
	}

	void Throw( GameObject target )
	{
		var from = Npc.Renderer.GetAttachment( "weapon_bone" )?.Position ?? Npc.EyePosition;
		// Where they'll be when it gets there, and up by as much as it drops.
		var aim = Npcs.CapturePoint( target );
		var time = aim.Distance( from ) / Velocity;
		aim += Sandbox.Npcs.BaseNpc.GetVelocity( target ).WithZ( 0 ) * time * 0.7f + Vector3.Up * (0.5f * ZombieSpike.Drop * time * time);
		Projectile.Spawn<ZombieSpike>( GameObject, Mount, from, (aim - from).Normal * Velocity, Damage, 0, "models/zombies/us_zombie_punji.mdl", "vietnam_zombies_punji_stick_trail" );
		PlaySound( "Vietnam_Zombie_Punji.SpikeThrow" );
	}
}

/// <summary>A sharpened stake, which stays in whatever it hits.</summary>
[Hide]
public sealed class ZombieSpike : Projectile
{
	internal const float Drop = 100;
	const float Stays = 8;
	bool _stuck;
	TimeSince _since;
	protected override float Gravity => Drop;
	protected override float TraceRadius => 2;

	protected override bool Simulate()
	{
		if ( _stuck && _since > Stays ) GameObject.Destroy();
		return !_stuck;
	}

	protected override void Hit( SceneTraceResult tr )
	{
		var flesh = DamageVictim( tr, ["slash"], DamageForce.FromDamage( Damage ) ) && Npcs.IsCharacter( tr.GameObject );
		ZombieEffects.Burst( MountName, flesh ? null : "vietnam_zombies_punji_stick_hitfx", tr.HitPosition, Rotation.LookAt( tr.Normal ), $"Vietnam_Zombie_Punji.SpikeHit{(flesh ? "Flesh" : "Wall")}" );
		if ( flesh || !tr.GameObject.IsValid() || tr.GameObject.GetComponentInParent<Rigidbody>() is not null )
		{
			GameObject.Destroy();
			return;
		}
		_stuck = true;
		_since = 0;
		WorldPosition = tr.HitPosition - Velocity.Normal * 6;
		Velocity = Vector3.Zero;
	}
}

/// <summary>A machine gun in its arms: it stands still to raise it, fires for a few seconds and lowers it again.</summary>
[Title( "MCV Zombie Gun" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieGun : ZombieBehaviour
{
	[Property] public float Damage { get; set; } = 3;
	[Property] public float RoundsPerMinute { get; set; } = 550;
	/// <summary>The whole cone, in degrees.</summary>
	[Property] public float Spread { get; set; } = 10;
	[Property] public string FireSound { get; set; } = "Weapon_M60.Single";
	/// <summary>Seconds between bursts.</summary>
	[Property] public float Cooldown { get; set; } = 5;

	// Not in the game's settings.
	const float Nearest = 140, Farthest = 1800, Burst = 3.5f;
	const string Arms = "gesture", Flash = "vietnam_muzzleflash_machinegun_type4_tp";
	public enum States { Idle, Raising, Firing, Lowering }
	[Sync( SyncFlags.FromHost )] States State { get; set; }
	[Sync( SyncFlags.FromHost )] float Pitch { get; set; }
	string _raise, _loop, _lower;
	string[] _shots = [];
	float _raiseTime, _lowerTime;
	States _shown;
	TimeSince _since;
	TimeUntil _next = 1, _nextShot;
	Vector3 _aim;
	bool _cocked;
	AnimationPlayer _player;
	ModelSequences _sequences;

	string Clip => State switch { States.Raising => _raise, States.Firing => _loop, States.Lowering => _lower, _ => null };
	// The gunner's arms go up and down over its idle, and everything else is a clip of the whole body.
	bool IsArms( string clip ) => _sequences?.Get( clip )?.BoneMask is not null;
	public override string Animation => Clip is { } clip && !IsArms( clip ) ? clip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => new[] { (_raise, false), (_loop, true), (_lower, false) }.Where( x => !IsArms( x.Item1 ) );
	public override IEnumerable<string> GestureChoices => new[] { _raise, _lower }.Where( IsArms ).Concat( _shots );
	internal override bool HoldsArms => State != States.Idle;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_sequences = sequences;
		string Find( string activity ) => sequences.All.FirstOrDefault( s => !s.Delta && s.Activity == activity && model.AnimationClips().ContainsKey( s.Name ) )?.Name;
		_raise = Find( "ACT_ATTACK_M60_START" );
		_loop = Find( "ACT_ATTACK_M60_LOOP" );
		_lower = Find( "ACT_ATTACK_M60_END" );
		_shots = sequences.All.Where( s => s.Delta && s.Activity == "ACT_ATTACK_M60_SHOOT" && model.AnimationClips().ContainsKey( s.Name ) ).Select( s => s.Name ).ToArray();
		_raiseTime = Duration( _raise, 1 );
		_lowerTime = Duration( _lower, 1 );
	}

	void Enter( States state )
	{
		State = state;
		_since = 0;
	}

	internal override void Interrupt()
	{
		Enter( States.Idle );
		_next = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( State == States.Idle )
		{
			if ( !target.IsValid() || _next > 0 || _loop is null || Zombie.ArmsHeld || Npc.IsAirborne || Zombie.Gap( target ) is < Nearest or > Farthest || !Zombie.SeesPrey || !CanSee( target ) ) return false;
			Enter( States.Raising );
			_cocked = false;
			_aim = Npcs.CapturePoint( target );
			Zombie.Cry( "AttackLong" );
		}
		Zombie.Halt( target );

		if ( target.IsValid() && Zombie.SeesPrey )
		{
			// It follows its prey slowly, so running sideways helps.
			_aim = Vector3.Lerp( _aim, Npcs.CapturePoint( target ), Math.Min( Time.Delta * 4, 1 ) );
			Pitch = Rotation.LookAt( _aim - Npc.EyePosition ).Pitch();
		}
		switch ( State )
		{
			case States.Raising:
				if ( !_cocked && _since > _raiseTime * 0.55f )
				{
					_cocked = true;
					PlaySound( $"{Zombie.Cries}.GunUseStart" );
				}
				if ( _since >= _raiseTime ) Enter( States.Firing );
				break;
			case States.Firing:
				if ( !target.IsValid() || !Zombie.SeesPrey && _since > 1 || _since >= Burst || Zombie.Gap( target ) < 60 )
				{
					Enter( States.Lowering );
					PlaySound( $"{Zombie.Cries}.GunUseStop" );
				}
				else if ( _nextShot <= 0 )
				{
					_nextShot = 60 / RoundsPerMinute;
					Fire();
				}
				break;
			case States.Lowering:
				if ( _since >= _lowerTime ) Interrupt();
				break;
		}
		return true;
	}

	void Fire()
	{
		var muzzle = Npc.Renderer.GetAttachment( "muzzle" ) ?? new Transform( Npc.EyePosition, WorldRotation );
		// From the body rather than the barrel, which can be through a wall or past someone close by.
		var start = WorldPosition.WithZ( muzzle.Position.z );
		var aim = Rotation.LookAt( _aim - start );
		var spread = BulletWeapon.SampleSpreadDisk() * MathF.Tan( (Spread * 0.5f).DegreeToRadian() );
		var trace = Scene.Trace.Ray( new Ray( start, (aim.Forward + aim.Right * spread.x + aim.Up * spread.y).Normal ), 8192 ).IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "playercontroller" ).WithCollisionRules( "bullet" ).UseHitboxes().Run();
		BaseCombatWeapon.ShootBullet( trace, Damage, DamageForce.FromDamage( Damage ), GameObject, GameObject, ["bullet"] );
		if ( _shots.Length > 0 ) PlayGesture( Game.Random.FromArray( _shots ) );
		Present( new( trace.EndPosition, trace.Hit, trace.Normal, trace.GameObject, trace.Surface, muzzle.Position ) );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Present( BaseCombatWeapon.ShotEffect shot )
	{
		if ( Application.IsDedicatedServer || !Npc.IsValid() ) return;
		var muzzle = Npc.Renderer?.GetAttachment( "muzzle" ) ?? new Transform( shot.Origin ?? WorldPosition, WorldRotation );
		if ( Sounds.Sound( FireSound, Mount ) is { } sound ) Sound.Play( sound, muzzle.Position );
		if ( Anchor( "muzzle" ) is { } anchor ) MountedEffects.Attach( Flash, anchor, Mount );
		if ( shot.Hit ) BaseCombatWeapon.ImpactEffect( shot, (shot.HitPosition - muzzle.Position).Normal );
		WaterImpact.TrySplash( Scene, muzzle.Position, shot.HitPosition );
		WeaponEffects.DrawTracer( Scene, null, muzzle.Position, shot.HitPosition, Mount );
	}

	internal override void Pose( AnimationPlayer player )
	{
		_player = player;
		var clip = Clip;
		if ( clip is not null && IsArms( clip ) ) player.PlayOverlay( Arms, clip, restart: State != _shown, loop: false );
		else if ( _shown != States.Idle ) player.StopOverlay( Arms );
		_shown = State;
	}

	// The model's own aim, half of one being as far up or down as it goes.
	protected override void OnUpdate() => _player?.SetPoseParameter( "aim_Y", Math.Clamp( Pitch / 90, -0.5f, 0.5f ) );
}
