using System;

namespace Source1.Mcv;

/// <summary>
/// Makes a zombie fire the machine gun in its arms. It stands still, raises the gun, fires for a few seconds and lowers the gun again.
/// </summary>
[Title( "MCV Zombie Gun" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieGun : ZombieBehaviour
{
	/// <summary>Damage per bullet.</summary>
	[Property] public float Damage { get; set; } = 3;
	[Property] public float RoundsPerMinute { get; set; } = 550;
	/// <summary>Full angle of the cone of fire, in degrees.</summary>
	[Property] public float Spread { get; set; } = 10;
	[Property] public string FireSound { get; set; } = "Weapon_M60.Single";
	/// <summary>Seconds after a burst before the next one.</summary>
	[Property] public float Cooldown { get; set; } = 5;

	// Chosen for this mount. The game's settings have none of these.

	/// <summary>In inches.</summary>
	const float MinRange = 140;
	/// <summary>In inches.</summary>
	const float MaxRange = 1800;
	/// <summary>In seconds.</summary>
	const float BurstDuration = 3.5f;

	/// <summary>Animation layer for clips that move only the arms.</summary>
	const string ArmsLayer = "gesture";
	const string MuzzleFlashEffect = "vietnam_muzzleflash_machinegun_type4_tp";

	public enum States { Idle, Raising, Firing, Lowering }
	[Sync( SyncFlags.FromHost )] States State { get; set; }
	/// <summary>In degrees.</summary>
	[Sync( SyncFlags.FromHost )] float AimPitch { get; set; }
	string _raiseClip;
	string _fireClip;
	string _lowerClip;
	/// <summary>Additive clips of single shots.</summary>
	string[] _shotClips = [];
	float _raiseDuration;
	float _lowerDuration;
	/// <summary>The state that the arms' layer was last set for.</summary>
	States _shownState;
	TimeSince _sinceStateChange;
	TimeUntil _nextBurst = 1;
	TimeUntil _nextShot;
	Vector3 _aimPosition;
	bool _hasPlayedReadySound;
	AnimationPlayer _player;
	ModelSequences _sequences;

	string CurrentClip => State switch
	{
		States.Raising => _raiseClip,
		States.Firing => _fireClip,
		States.Lowering => _lowerClip,
		_ => null
	};
	/// <summary>True for the zombie gunner's clips of raising and lowering the gun. All others move the whole body.</summary>
	bool IsArmsOnly( string clip ) => _sequences?.Get( clip )?.BoneMask is not null;
	public override string Animation => CurrentClip is { } clip && !IsArmsOnly( clip ) ? clip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices =>
		new[] { (_raiseClip, false), (_fireClip, true), (_lowerClip, false) }.Where( x => !IsArmsOnly( x.Item1 ) );
	public override IEnumerable<string> GestureChoices => new[] { _raiseClip, _lowerClip }.Where( IsArmsOnly ).Concat( _shotClips );
	internal override bool KeepsArmsBusy => State != States.Idle;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_sequences = sequences;
		string Find( string activity ) => sequences.All
			.FirstOrDefault( s => !s.Delta && s.Activity == activity && model.AnimationClips().ContainsKey( s.Name ) )?.Name;
		_raiseClip = Find( "ACT_ATTACK_M60_START" );
		_fireClip = Find( "ACT_ATTACK_M60_LOOP" );
		_lowerClip = Find( "ACT_ATTACK_M60_END" );
		_shotClips = sequences.All
			.Where( s => s.Delta && s.Activity == "ACT_ATTACK_M60_SHOOT" && model.AnimationClips().ContainsKey( s.Name ) )
			.Select( s => s.Name ).ToArray();
		_raiseDuration = Duration( _raiseClip, 1 );
		_lowerDuration = Duration( _lowerClip, 1 );
	}

	void SetState( States state )
	{
		State = state;
		_sinceStateChange = 0;
	}

	internal override void Interrupt()
	{
		SetState( States.Idle );
		_nextBurst = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( State == States.Idle )
		{
			if ( !target.IsValid() || _nextBurst > 0 || _fireClip is null || Zombie.AreArmsBusy || Npc.IsAirborne
				|| Zombie.GetGroundDistance( target ) is < MinRange or > MaxRange
				|| !Zombie.SeesPrey || !HasLineOfSight( target ) ) return false;
			SetState( States.Raising );
			_hasPlayedReadySound = false;
			_aimPosition = Npcs.CapturePoint( target );
			Zombie.PlayVoice( "AttackLong" );
		}
		Zombie.Halt( target );

		if ( target.IsValid() && Zombie.SeesPrey )
		{
			// The aim lags behind, so it helps to run sideways.
			_aimPosition = Vector3.Lerp( _aimPosition, Npcs.CapturePoint( target ), Math.Min( Time.Delta * 4, 1 ) );
			AimPitch = Rotation.LookAt( _aimPosition - Npc.EyePosition ).Pitch();
		}
		switch ( State )
		{
			case States.Raising:
				if ( !_hasPlayedReadySound && _sinceStateChange > _raiseDuration * 0.55f )
				{
					_hasPlayedReadySound = true;
					PlaySound( $"{Zombie.SoundPrefix}.GunUseStart" );
				}
				if ( _sinceStateChange >= _raiseDuration ) SetState( States.Firing );
				break;
			case States.Firing:
				if ( !target.IsValid() || !Zombie.SeesPrey && _sinceStateChange > 1 || _sinceStateChange >= BurstDuration
					|| Zombie.GetGroundDistance( target ) < 60 )
				{
					SetState( States.Lowering );
					PlaySound( $"{Zombie.SoundPrefix}.GunUseStop" );
				}
				else if ( _nextShot <= 0 )
				{
					_nextShot = 60 / RoundsPerMinute;
					Fire();
				}
				break;
			case States.Lowering:
				if ( _sinceStateChange >= _lowerDuration ) Interrupt();
				break;
		}
		return true;
	}

	void Fire()
	{
		var muzzle = Npc.Renderer.GetAttachment( "muzzle" ) ?? new Transform( Npc.EyePosition, WorldRotation );
		// The bullet starts at the body, because the barrel can be through a wall or past someone who is close.
		var start = WorldPosition.WithZ( muzzle.Position.z );
		var aim = Rotation.LookAt( _aimPosition - start );
		var spread = BulletWeapon.SampleSpreadDisk() * MathF.Tan( (Spread * 0.5f).DegreeToRadian() );
		var direction = (aim.Forward + aim.Right * spread.x + aim.Up * spread.y).Normal;
		var trace = Scene.Trace.Ray( new Ray( start, direction ), 8192 ).IgnoreGameObjectHierarchy( GameObject ).AsBullet().Run();
		BaseCombatWeapon.ShootBullet( trace, Damage, DamageForce.FromDamage( Damage ), GameObject, GameObject, ["bullet"] );
		if ( _shotClips.Length > 0 ) PlayGesture( Game.Random.FromArray( _shotClips ) );
		ShowShot( new( trace.EndPosition, trace.Hit, trace.Normal, trace.GameObject, trace.Surface, muzzle.Position ) );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void ShowShot( BaseCombatWeapon.ShotEffect shot )
	{
		if ( Application.IsDedicatedServer || !Npc.IsValid() ) return;
		var muzzle = Npc.Renderer?.GetAttachment( "muzzle" ) ?? new Transform( shot.Origin ?? WorldPosition, WorldRotation );
		if ( Sounds.Sound( FireSound, MountName ) is { } sound ) Sound.Play( sound, muzzle.Position );
		if ( GetEffectAnchor( "muzzle" ) is { } anchor ) MountedEffects.Attach( MuzzleFlashEffect, anchor, MountName );
		if ( shot.Hit ) BaseCombatWeapon.ImpactEffect( shot, (shot.HitPosition - muzzle.Position).Normal );
		WaterImpact.TrySplash( Scene, muzzle.Position, shot.HitPosition );
		WeaponEffects.DrawTracer( Scene, null, muzzle.Position, shot.HitPosition, MountName );
	}

	internal override void ApplyPose( AnimationPlayer player )
	{
		_player = player;
		var clip = CurrentClip;
		if ( clip is not null && IsArmsOnly( clip ) ) player.PlayOverlay( ArmsLayer, clip, restart: State != _shownState, loop: false );
		else if ( _shownState != States.Idle ) player.StopOverlay( ArmsLayer );
		_shownState = State;
	}

	// The model's pose parameter goes from -0.5 to 0.5.
	protected override void OnUpdate() => _player?.SetPoseParameter( "aim_Y", Math.Clamp( AimPitch / 90, -0.5f, 0.5f ) );
}
