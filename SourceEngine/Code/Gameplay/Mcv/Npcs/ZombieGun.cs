using System;

namespace Source1.Mcv;

/// <summary>
/// Makes a zombie fire the machine gun in its arms. The zombie stands still, raises the gun, fires for a
/// few seconds and lowers the gun again.
/// </summary>
[Title( "MCV Zombie Gun" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieGun : ZombieBehaviour
{
	/// <summary>Damage of a bullet.</summary>
	[Property] public float Damage { get; set; } = 3;
	[Property] public float RoundsPerMinute { get; set; } = 550;
	/// <summary>The full angle of the cone that the bullets go in, in degrees.</summary>
	[Property] public float Spread { get; set; } = 10;
	[Property] public string FireSound { get; set; } = "Weapon_M60.Single";
	/// <summary>Seconds to wait after a burst before the next one.</summary>
	[Property] public float Cooldown { get; set; } = 5;

	// The game's settings have none of these, so the numbers are ours: from how near to how far the zombie fires, in inches,
	// and the seconds that a burst lasts.
	const float Nearest = 140, Farthest = 1800, Burst = 3.5f;
	/// <summary>The animation layer that has the clips of the arms alone.</summary>
	const string Arms = "gesture";
	const string Flash = "vietnam_muzzleflash_machinegun_type4_tp";

	/// <summary>What the zombie is doing with its gun.</summary>
	public enum States { Idle, Raising, Firing, Lowering }
	[Sync( SyncFlags.FromHost )] States State { get; set; }
	/// <summary>How far up or down the gun is aimed, in degrees.</summary>
	[Sync( SyncFlags.FromHost )] float Pitch { get; set; }
	/// <summary>
	/// The clips for raising the gun, firing it and lowering it, and those of single shots, which go on top of the others.
	/// </summary>
	string _raise, _loop, _lower;
	string[] _shots = [];
	float _raiseTime, _lowerTime;
	/// <summary>The state that the animation was last set for.</summary>
	States _shown;
	TimeSince _since;
	TimeUntil _next = 1, _nextShot;
	/// <summary>The place that the gun is aimed at.</summary>
	Vector3 _aim;
	/// <summary>Whether the sound of readying the gun was played in this attack.</summary>
	bool _cocked;
	AnimationPlayer _player;
	ModelSequences _sequences;

	string Clip => State switch
	{
		States.Raising => _raise,
		States.Firing => _loop,
		States.Lowering => _lower,
		_ => null
	};
	// The zombie gunner raises and lowers its arms on top of its idle clip. All other clips move the whole body.
	bool IsArms( string clip ) => _sequences?.Get( clip )?.BoneMask is not null;
	public override string Animation => Clip is { } clip && !IsArms( clip ) ? clip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices =>
		new[] { (_raise, false), (_loop, true), (_lower, false) }.Where( x => !IsArms( x.Item1 ) );
	public override IEnumerable<string> GestureChoices => new[] { _raise, _lower }.Where( IsArms ).Concat( _shots );
	internal override bool HoldsArms => State != States.Idle;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_sequences = sequences;
		string Find( string activity ) => sequences.All
			.FirstOrDefault( s => !s.Delta && s.Activity == activity && model.AnimationClips().ContainsKey( s.Name ) )?.Name;
		_raise = Find( "ACT_ATTACK_M60_START" );
		_loop = Find( "ACT_ATTACK_M60_LOOP" );
		_lower = Find( "ACT_ATTACK_M60_END" );
		_shots = sequences.All
			.Where( s => s.Delta && s.Activity == "ACT_ATTACK_M60_SHOOT" && model.AnimationClips().ContainsKey( s.Name ) )
			.Select( s => s.Name ).ToArray();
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
			if ( !target.IsValid() || _next > 0 || _loop is null || Zombie.ArmsHeld || Npc.IsAirborne
				|| Zombie.Gap( target ) is < Nearest or > Farthest || !Zombie.SeesPrey || !CanSee( target ) ) return false;
			Enter( States.Raising );
			_cocked = false;
			_aim = Npcs.CapturePoint( target );
			Zombie.Cry( "AttackLong" );
		}
		Zombie.Halt( target );

		if ( target.IsValid() && Zombie.SeesPrey )
		{
			// The aim follows the prey slowly, so it helps to run sideways.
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

	/// <summary>Fires one bullet.</summary>
	void Fire()
	{
		var muzzle = Npc.Renderer.GetAttachment( "muzzle" ) ?? new Transform( Npc.EyePosition, WorldRotation );
		// The bullet starts at the body and not at the barrel, which can be through a wall or past someone who is close.
		var start = WorldPosition.WithZ( muzzle.Position.z );
		var aim = Rotation.LookAt( _aim - start );
		var spread = BulletWeapon.SampleSpreadDisk() * MathF.Tan( (Spread * 0.5f).DegreeToRadian() );
		var direction = (aim.Forward + aim.Right * spread.x + aim.Up * spread.y).Normal;
		var trace = Scene.Trace.Ray( new Ray( start, direction ), 8192 ).IgnoreGameObjectHierarchy( GameObject ).AsBullet().Run();
		BaseCombatWeapon.ShootBullet( trace, Damage, DamageForce.FromDamage( Damage ), GameObject, GameObject, ["bullet"] );
		if ( _shots.Length > 0 ) PlayGesture( Game.Random.FromArray( _shots ) );
		Present( new( trace.EndPosition, trace.Hit, trace.Normal, trace.GameObject, trace.Surface, muzzle.Position ) );
	}

	/// <summary>Shows and sounds a shot on every machine.</summary>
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

	// Aims the gun up or down with the model's own parameter, which goes from -0.5 to 0.5.
	protected override void OnUpdate() => _player?.SetPoseParameter( "aim_Y", Math.Clamp( Pitch / 90, -0.5f, 0.5f ) );
}
