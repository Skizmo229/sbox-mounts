using System;

namespace Source1.Mcv;

/// <summary>
/// One of the game's guns on a mounting: a machine gun, its automatic grenade launcher or a recoilless rifle. A player mans it with the use
/// key, fires it with attack, and leaves it with the use key or by setting off somewhere. It overheats, runs dry until an ammunition box is
/// used beside it, and blows up when it takes too much damage.
/// </summary>
[Title( "Mounted Gun" ), Category( "Military Conflict: Vietnam" )]
public sealed class MountedGun : BaseChair, Component.IDamageable, ITakesAmmunition
{
	/// <summary>Name of the mount that has the game's sounds, particles and models.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>The gun's model.</summary>
	[Property] public SkinnedModelRenderer Renderer { get; set; }
	/// <summary>Name that players see.</summary>
	[Property] public string Title { get; set; }
	/// <summary>Name that the gun has in the game's sound scripts, such as M2Browning.</summary>
	[Property] public string Gun { get; set; }
	/// <summary>How many rounds the gun holds.</summary>
	[Property] public int Capacity { get; set; } = 300;
	/// <summary>Rounds per second.</summary>
	[Property] public float FireRate { get; set; } = 8;
	/// <summary>Damage of a round.</summary>
	[Property] public float Damage { get; set; } = 55;
	/// <summary>How far a shot can stray for each unit that it goes.</summary>
	[Property] public float Spread { get; set; }

	// Heat runs from 0 (cold) to 1 (overheated). The defaults are the game's own (its server's vietnam_mountedgun_* settings).

	/// <summary>
	/// Heat that each round adds, as a share of full heat (1 = overheated) per shot. Times the fire rate, that is the heat per second while
	/// firing. The game: 0.013 for the machine guns (77 rounds from cold), 0.1 for the Mk 19, 0 for the recoilless guns.
	/// </summary>
	[Property, Group( "Heat" ), Title( "Heat Per Shot (share of full)" )] public float HeatPerShot { get; set; }
	/// <summary>
	/// Seconds after the next round was due before a gun that isn't overheated starts to cool. The game: 0.5 s (a quarter of its overheat
	/// time).
	/// </summary>
	[Property, Group( "Heat" ), Title( "Cooling Delay (s)" )] public float CoolingDelay { get; set; } = 0.5f;
	/// <summary>
	/// Heat that the gun loses each second while it rests, as a share of full heat per second. The game: 1.4 a second (twice its cooldown
	/// rate), so 0.7 s from full to cold.
	/// </summary>
	[Property, Group( "Heat" ), Title( "Cooling Rate (share of full / s)" )] public float CoolingRate { get; set; } = 1.4f;
	/// <summary>Seconds after its last round was due before an overheated gun starts to cool. The game: 2 s.</summary>
	[Property, Group( "Heat" ), Title( "Overheat Time (s)" )] public float OverheatTime { get; set; } = 2;
	/// <summary>
	/// Heat that an overheated gun loses each second once it cools, as a share of full heat per second. The game: 0.7 a second, so 1.4 s
	/// from full to cold.
	/// </summary>
	[Property, Group( "Heat" ), Title( "Overheat Cooling Rate (share of full / s)" )]
	public float OverheatCoolingRate { get; set; } = 0.7f;
	/// <summary>An overheated gun fires again once it has cooled to this share of full heat. The game: 0, cold again.</summary>
	[Property, Group( "Heat" ), Title( "Fires Again At (share of full)" )] public float ReadyHeat { get; set; }
	/// <summary>Cooling is multiplied by this while the gun's barrels still turn (a factor, no unit). The game: 0.8.</summary>
	[Property, Group( "Heat" ), Title( "Spinning Cooling Scale (x)" )] public float SpinningCoolingScale { get; set; } = 0.8f;
	/// <summary>Seconds that the barrels take to get up to speed before the first round. 0 for a gun whose barrels don't turn.</summary>
	[Property] public float WindUp { get; set; }
	/// <summary>Seconds that the barrels take to stop.</summary>
	[Property] public float WindDown { get; set; }
	/// <summary>Name of the bone that turns the barrels.</summary>
	[Property] public string SpinBone { get; set; }
	/// <summary>
	/// How far the aiming pose goes for each degree up. It is over 1 for a model whose barrel rises less than its pose says.
	/// </summary>
	[Property] public float UpPose { get; set; } = 1;
	/// <summary>How far the blast of a round reaches, in inches. 0 for a gun that fires bullets.</summary>
	[Property] public float BlastRadius { get; set; }
	/// <summary>Speed of a round that bursts, in inches per second.</summary>
	[Property] public float RoundSpeed { get; set; }
	/// <summary>How fast a round that bursts falls, in inches per second squared.</summary>
	[Property] public float RoundFall { get; set; }
	/// <summary>Path of the model of a round that bursts.</summary>
	[Property] public string RoundModel { get; set; }
	/// <summary>Particles of the game that a round that bursts leaves behind it.</summary>
	[Property] public string RoundTrail { get; set; }
	/// <summary>Which of the game's explosions a round makes.</summary>
	[Property] public string BlastFamily { get; set; }
	/// <summary>Particles of the game for the flash at the muzzle.</summary>
	[Property] public string MuzzleFlash { get; set; }
	/// <summary>Particles of the game for the empty cases that the gun throws out.</summary>
	[Property] public string Casings { get; set; }
	/// <summary>Whether the gun is loaded by hand, so that the next round is heard going in after a shot.</summary>
	[Property] public bool Loads { get; set; }
	/// <summary>How much damage the gun takes before it blows up.</summary>
	[Property] public float MaxHealth { get; set; } = 500;
	/// <summary>Damage of the blast when the gun blows up.</summary>
	[Property] public float ExplodeDamage { get; set; } = 40;
	/// <summary>How far that blast reaches, in inches.</summary>
	[Property] public float ExplodeRadius { get; set; } = 20;
	/// <summary>Seconds until a gun that has blown up is back. 0 for one that is gone for good.</summary>
	[Property] public float RespawnTime { get; set; }

	/// <summary>How many rounds are left.</summary>
	[Sync( SyncFlags.FromHost )] public int Ammo { get; private set; }
	/// <summary>How hot the gun is, from 0 when it is cold to 1 when it overheats.</summary>
	[Sync( SyncFlags.FromHost ), Change( nameof( OnHeatChanged ) )] public float Heat { get; private set; }
	/// <summary>Whether the gun has overheated and has to cool before it fires again.</summary>
	[Sync( SyncFlags.FromHost )] public bool Overheated { get; private set; }
	/// <summary>How much more damage the gun takes.</summary>
	[Sync( SyncFlags.FromHost )] public float Health { get; private set; }
	/// <summary>Whether the gun has blown up.</summary>
	[Sync( SyncFlags.FromHost )] public bool Broken { get; private set; }
	/// <summary>How fast the barrels turn, from 0 to the 1 that they fire at.</summary>
	[Sync( SyncFlags.FromHost )] public float Spin { get; private set; }

	/// <summary>How far a bullet goes, in inches.</summary>
	const float Range = 8192;
	/// <summary>Seconds after a player has manned the gun before they can walk off it.</summary>
	const float NoLeaving = 0.5f;
	/// <summary>The share of its rounds that a box of ammunition gives a gun.</summary>
	const float Refill = 0.385f;
	/// <summary>The clips that the gun's model uses, and whether each goes on over and over.</summary>
	static readonly (string, bool)[] Sequences =
		[("idle", true), ("activate", false), ("fire", false), ("retract", false), ("idle_inactive", true)];
	static readonly TagSet BulletTags = new( [DamageTags.Bullet] );

	readonly AnimationPlayer _animation = new();
	/// <summary>On the host, the gunner while they hold the trigger.</summary>
	PlayerController _triggerOwner;
	/// <summary>The body of the gunner whose hands are on the grips.</summary>
	SkinnedModelRenderer _body;
	/// <summary>
	/// The sound of the motor that turns the barrels, and that of a minigun's fire, which goes on for as long as it does.
	/// </summary>
	SoundHandle _motor, _chatter;
	/// <summary>When the gun may fire again, and when a gun that has blown up is back.</summary>
	TimeUntil _nextShot, _returns;
	/// <summary>How long ago the gun was last manned or left, when it last fired, and when a shot was last shown on this machine.</summary>
	TimeSince _manned, _lastShot, _shown;
	/// <summary>How far the barrels have turned, in degrees.</summary>
	float _barrels;
	/// <summary>The bone that turns the barrels, how it rests, and the axis that it turns about.</summary>
	GameObject _barrel;
	Rotation _barrelRest;
	Vector3 _barrelAxis;
	bool _wasManned, _sentTrigger, _wasSpinning, _wasOverheated, _hidden;
	/// <summary>When the next round is heard going in, for a gun that is loaded by hand.</summary>
	TimeUntil? _cycle;

	protected override void OnStart()
	{
		base.OnStart();
		var picture = $"prop_mountedgun_{Gun?.ToLowerInvariant()}";
		KillIcon.Ready( picture );
		if ( !Networking.IsHost ) return;
		Ammo = Capacity;
		Health = MaxHealth;
		KillIcon.Give( GameObject, picture );
	}

	public override bool CanEnter( PlayerController player ) => !Broken && base.CanEnter( player );

	/// <summary>Puts a part of what the gun holds back in it, as an ammunition box does.</summary>
	bool ITakesAmmunition.Resupply()
	{
		if ( !Networking.IsHost || Broken || Ammo >= Capacity ) return false;
		Ammo = Math.Min( Capacity, Ammo + Math.Max( 1, (int)MathF.Ceiling( Capacity * Refill ) ) );
		return true;
	}

	/// <summary>Puts the gunner's hands on the grips.</summary>
	public override void UpdatePlayerAnimator( PlayerController controller, SkinnedModelRenderer renderer )
	{
		base.UpdatePlayerAnimator( controller, renderer );
		if ( !renderer.IsValid() || !Renderer.IsValid() ) return;
		if ( _body != renderer ) ReleaseBody();
		_body = renderer;
		Reach( "ik.hand_left", "L_hand" );
		Reach( "ik.hand_right", "R_hand" );
	}

	/// <summary>Puts one of the gunner's hands on a grip.</summary>
	/// <param name="hand">Name of what the player's animation moves the hand with.</param>
	/// <param name="grip">Name of the attachment on the gun's model.</param>
	void Reach( string hand, string grip )
	{
		if ( Renderer.GetAttachment( grip ) is not { } at ) return;
		var parameters = _body.Animation.Parameters;
		if ( parameters.TrySet( hand, _body.WorldTransform.ToLocal( at ) ) ) parameters.TrySet( $"{hand}.enabled", true );
	}

	/// <summary>Takes the hands of the last gunner off the grips.</summary>
	void ReleaseBody()
	{
		if ( _body.IsValid() )
		{
			_body.Animation.Parameters.TrySet( "ik.hand_left.enabled", false );
			_body.Animation.Parameters.TrySet( "ik.hand_right.enabled", false );
		}
		_body = null;
	}

	public override Transform CalculateEyeTransform( PlayerController player )
	{
		var eye = base.CalculateEyeTransform( player );
		// The game's own view for its gunner rides on the gun.
		return Renderer.IsValid() && Renderer.GetAttachment( "camera" ) is { } camera ? eye.WithPosition( camera.Position ) : eye;
	}

	protected override void OnUpdate()
	{
		var player = GetOccupant();
		var manned = player.IsValid();
		if ( _body.IsValid() && player?.Renderer != _body ) ReleaseBody();
		ShowBroken();
		var local = manned && !player.IsProxy && !Application.IsDedicatedServer;
		if ( manned != _wasManned )
		{
			_manned = 0;
			if ( !Broken ) Cue( $"Weapon_Foley_Turrets_{Gun}.{(manned ? "BeginUse" : "StopUse")}" );
		}
		if ( local )
		{
			// The game has its gunners walk off the gun.
			var isWalking = Input.Pressed( "forward" ) || Input.Pressed( "backward" )
				|| Input.Pressed( "left" ) || Input.Pressed( "right" );
			if ( _manned > NoLeaving && isWalking ) AskToLeave( player );
			DrawReadout();
		}
		var pressed = local && Input.Down( "attack1" );
		if ( pressed != _sentTrigger )
		{
			_sentTrigger = pressed;
			if ( local ) SetTrigger( player, pressed );
		}
		Animate( player, manned );
		PresentState();
		_wasManned = manned;
	}

	/// <summary>Plays the gun's clips, and points it where the gunner aims.</summary>
	void Animate( PlayerController player, bool manned )
	{
		if ( !_animation.Ensure( Renderer, Sequences, "idle_inactive" ) ) return;
		// The network can bring back the prefab's setting, with which nothing moves the model and the gun hangs below its mounting.
		if ( !Renderer.UseAnimGraph ) Renderer.UseAnimGraph = true;
		if ( manned != _wasManned ) _animation.Play( manned ? "activate" : "retract", restart: true );
		else if ( _animation.Finished && _animation.Current is "activate" or "fire" ) _animation.Play( "idle" );
		else if ( _animation.Finished && _animation.Current == "retract" ) _animation.Play( "idle_inactive" );
		if ( manned )
		{
			var aim = Aim( player );
			_animation.SetPoseParameter( "aim_yaw", aim.yaw );
			// Like the angle, the pose gets bigger as the barrel dips.
			_animation.SetPoseParameter( "aim_pitch", aim.pitch < 0 ? aim.pitch * UpPose : aim.pitch );
		}
		_animation.Tick();
		TurnBarrels();
	}

	/// <summary>Turns the barrels of a minigun.</summary>
	void TurnBarrels()
	{
		if ( SpinBone is null || Application.IsDedicatedServer ) return;
		if ( !_barrel.IsValid() )
		{
			if ( Renderer.GetBoneObject( SpinBone ) is not { IsValid: true } bone ) return;
			if ( Renderer.GetAttachment( "muzzle" ) is not { } muzzle ) return;
			_barrel = bone;
			_barrelRest = bone.LocalRotation;
			_barrelAxis = bone.WorldRotation.Inverse * muzzle.Rotation.Forward;
			bone.Flags |= GameObjectFlags.ProceduralBone;
		}
		// At full speed, the barrels turn three times a second.
		_barrels = (_barrels + Spin * 1080 * Time.Delta) % 360;
		_barrel.LocalRotation = _barrelRest * Rotation.FromAxis( _barrelAxis, _barrels );
	}

	/// <summary>Puts the barrels back as the model has them.</summary>
	void ReleaseBarrels()
	{
		if ( _barrel.IsValid() )
		{
			_barrel.LocalRotation = _barrelRest;
			_barrel.Flags &= ~GameObjectFlags.ProceduralBone;
		}
		_barrel = null;
	}

	/// <summary>Where a gunner aims, as far as the gun goes that way.</summary>
	Angles Aim( PlayerController player )
	{
		var aim = player.EyeAngles.Normal;
		return new Angles( aim.pitch.Clamp( PitchRange.x, PitchRange.y ), aim.yaw.Clamp( YawRange.x, YawRange.y ), 0 );
	}

	/// <summary>
	/// Plays the sounds and smoke that go with what the gun is doing. Every player's machine works that out from the gun's synced state.
	/// </summary>
	void PresentState()
	{
		if ( Application.IsDedicatedServer ) return;
		var spinning = WindUp > 0 && GetOccupant().IsValid() && Spin > 0 && !Broken;
		if ( spinning != _wasSpinning )
		{
			_wasSpinning = spinning;
			_motor?.Stop();
			_motor = null;
			Cue( $"Weapon_Foley_Turrets_{Gun}.{(spinning ? "WindUp" : "WindDown")}" );
			if ( spinning && Sounds.Sound( $"Weapon_Foley_Turrets_{Gun}.MotorLoop", MountName ) is { } loop )
				_motor = GameObject.PlaySound( loop );
		}
		if ( Overheated && !_wasOverheated )
		{
			Cue( $"Weapon_Foley_Turrets_{Gun}.Overheat" );
			Attach( "vietnam_turrets_overheat", "muzzle" );
		}
		_wasOverheated = Overheated;
		if ( _chatter is not null && _shown > 0.15f ) StopChatter();
		if ( _cycle is { } cycle && cycle )
		{
			_cycle = null;
			Cue( $"Weapon_Foley_Turrets_{Gun}.Cycle" );
		}
	}

	/// <summary>Stops the sound of a minigun's fire.</summary>
	void StopChatter()
	{
		_chatter?.Stop();
		_chatter = null;
	}

	/// <summary>Plays one of the game's sounds at the gun.</summary>
	void Cue( string name )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( name, MountName ) is { } sound ) GameObject.PlaySound( sound );
	}

	/// <summary>Attaches particles of the game to a point of the gun's model.</summary>
	void Attach( string effect, string attachment )
	{
		if ( Renderer.IsValid() && Renderer.GetAttachmentObject( attachment ) is { IsValid: true } anchor )
			MountedEffects.Attach( effect, anchor, MountName );
	}

	/// <summary>
	/// Draws a cross where the gun points, its name and rounds, and how hot it is. Sizes are for a screen that is 1080 pixels high.
	/// </summary>
	void DrawReadout()
	{
		if ( !Scene.Camera.IsValid() ) return;
		using var painter = Scene.Camera.BeginHud();
		var screen = Scene.Camera.ScreenRect.Size;
		var scale = screen.y / 1080;
		var center = new Vector2( screen.x * 0.5f, screen.y * 0.82f );

		// The gun's view has no weapon whose crosshair would show where it points.
		var middle = screen * 0.5f;
		painter.Fill = Color.White.WithAlpha( 0.8f );
		painter.Rect( new Rect( middle.x - 7 * scale, middle.y - scale, 14 * scale, 2 * scale ) );
		painter.Rect( new Rect( middle.x - scale, middle.y - 7 * scale, 2 * scale, 14 * scale ) );

		var note = Ammo <= 0 ? "out of ammunition" : Overheated ? "overheated" : $"{Ammo} / {Capacity}";
		painter.TextStyle = new TextStyle
		{
			Color = Ammo > 0 && !Overheated ? Color.White : new Color( 1, 0.3f, 0.2f ),
			FontSize = 24 * scale,
			Alignment = TextFlag.Center
		};
		painter.Text( $"{Title}   {note}", new Rect( center.x - 300 * scale, center.y - 34 * scale, 600 * scale, 30 * scale ) );
		if ( HeatPerShot <= 0 ) return;
		var bar = new Rect( center.x - 110 * scale, center.y, 220 * scale, 6 * scale );
		painter.Fill = Color.Black.WithAlpha( 0.5f );
		painter.Rect( bar );
		painter.Fill = Overheated ? new Color( 1, 0.25f, 0.15f ) : Color.Lerp( Color.White, new Color( 1, 0.55f, 0.1f ), Heat );
		painter.Rect( new Rect( bar.Left, bar.Top, bar.Width * Heat.Clamp( 0, 1 ), bar.Height ) );
	}

	/// <summary>Has the gun's material glow as it gets hot.</summary>
	void OnHeatChanged( float previous, float heat )
	{
		if ( !Application.IsDedicatedServer && Renderer.IsValid() ) Renderer.Attributes.Set( "SourceEntityHeat", heat );
	}

	/// <summary>Tells the host whether the gunner holds the trigger.</summary>
	[Rpc.Host]
	void SetTrigger( PlayerController player, bool down )
	{
		if ( !player.IsValid() || player != GetOccupant() ) return;
		if ( Rpc.Caller != Connection.Local && player.Network.Owner != Rpc.Caller ) return;
		_triggerOwner = down ? player : null;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( Broken )
		{
			if ( RespawnTime > 0 && _returns ) Restore();
			return;
		}
		if ( !_triggerOwner.IsValid() || _triggerOwner != GetOccupant() ) _triggerOwner = null;
		Cool();
		var held = _triggerOwner.IsValid() && !Overheated && Ammo > 0;
		if ( WindUp > 0 ) Spin = Spin.Approach( held ? 1 : 0, Time.Delta / (held ? WindUp : WindDown) );
		var firing = held && (WindUp <= 0 || Spin >= 1);
		if ( !firing )
		{
			if ( _nextShot < 0 ) _nextShot = 0;
			return;
		}
		if ( _nextShot > 0 ) return;
		// Carry the part of an interval that a step overshot, so that the rate holds.
		_nextShot = Math.Max( (float)_nextShot, -Time.Delta ) + 1 / FireRate;
		Fire( _triggerOwner );
	}

	/// <summary>
	/// Cools the gun as the game does: it cools once it has rested a while after the round that was due last. A gun that has overheated
	/// waits longer, cools slower, and only fires again once it is cool enough.
	/// </summary>
	void Cool()
	{
		// Seconds since the next round would have been due.
		var rested = _lastShot - (FireRate > 0 ? 1 / FireRate : 0);
		if ( rested > (Overheated ? OverheatTime : CoolingDelay) )
		{
			var rate = Overheated ? OverheatCoolingRate : CoolingRate;
			Heat = Heat.Approach( 0, Time.Delta * rate * (Spin > 0 ? SpinningCoolingScale : 1) );
		}
		if ( Overheated && Heat <= ReadyHeat ) Overheated = false;
	}

	/// <summary>Fires a round.</summary>
	void Fire( PlayerController player )
	{
		var aim = WorldRotation * Rotation.From( Aim( player ) );
		var muzzle = Renderer.GetAttachment( "muzzle" )?.Position ?? WorldTransform.PointToWorld( Vector3.Up * 30 ) + aim.Forward * 30;
		var eye = CalculateEyeTransform( player ).Position;
		var sight = Scene.Trace.Ray( eye, eye + aim.Forward * Range )
			.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( player.GameObject ).AsBullet().Run();
		// The shot goes from the muzzle to what is under the sight, unless that is too near or too far to the side.
		var toward = sight.EndPosition - muzzle;
		var direction = toward.Length > 64 && Vector3.Dot( toward.Normal, aim.Forward ) > 0.9f ? toward.Normal : aim.Forward;
		var disc = Game.Random.Float( 0, MathF.PI * 2 );
		var stray = MathF.Sqrt( Game.Random.Float() ) * Spread;
		direction = (direction + (aim.Right * MathF.Cos( disc ) + aim.Up * MathF.Sin( disc )) * stray).Normal;

		Ammo--;
		_lastShot = 0;
		Heat = MathF.Min( 1, Heat + HeatPerShot );
		if ( Heat >= 1 ) Overheated = true;
		if ( BlastRadius > 0 ) FireRound( player, muzzle, direction );
		else FireBullet( player, muzzle, direction );
	}

	/// <summary>Fires a round that bursts.</summary>
	void FireRound( PlayerController player, Vector3 muzzle, Vector3 direction )
	{
		var round = Projectile.Spawn<ExplosiveRound>(
			player.GameObject, MountName, muzzle, direction * RoundSpeed, Damage, BlastRadius, RoundModel, RoundTrail );
		round.Family = BlastFamily;
		KillIcon.Pass( GameObject, round.GameObject );
		round.Fall = RoundFall;
		round.LaunchIgnoreRoot = GameObject;
		ShowShot( muzzle + direction * 64, false, Vector3.Zero, null, null );
	}

	/// <summary>Fires a bullet, which hits at once.</summary>
	void FireBullet( PlayerController player, Vector3 muzzle, Vector3 direction )
	{
		var hit = Scene.Trace.Ray( muzzle, muzzle + direction * Range )
			.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( player.GameObject ).AsBullet().Run();
		BaseCombatWeapon.ShootBullet( hit, Damage, DamageForce.FromDamage( Damage ), player.GameObject, GameObject, BulletTags );
		ShowShot( hit.EndPosition, hit.Hit, hit.Normal, hit.GameObject, hit.Surface );
	}

	/// <summary>Shows everybody a shot, and plays its sounds.</summary>
	/// <param name="end">Where the shot ends.</param>
	/// <param name="hit">Whether a bullet has hit something there.</param>
	/// <param name="normal">Direction out of what it hit.</param>
	/// <param name="struck">What it hit.</param>
	/// <param name="surface">Surface of what it hit.</param>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowShot( Vector3 end, bool hit, Vector3 normal, GameObject struck, Surface surface )
	{
		if ( Application.IsDedicatedServer || !Renderer.IsValid() ) return;
		_shown = 0;
		// A minigun's fire is one sound for as long as it goes on.
		if ( WindUp <= 0 ) Cue( $"Weapon_Turrets_{Gun}.Single" );
		else if ( _chatter is not { IsPlaying: true } && Sounds.Sound( $"Weapon_Turrets_{Gun}.SingleLoop", MountName ) is { } loop )
			_chatter = GameObject.PlaySound( loop );
		if ( _animation.IsReady ) _animation.Play( "fire", restart: true );
		Attach( MuzzleFlash, "muzzle" );
		if ( Casings is not null ) Attach( Casings, "shell_eject" );
		if ( Loads ) _cycle = 0.8f;
		if ( BlastRadius > 0 ) return;
		var muzzle = Renderer.GetAttachment( "muzzle" )?.Position ?? WorldPosition;
		BaseCombatWeapon.ImpactEffect( new( end, hit, normal, struck, surface, muzzle ), (end - muzzle).Normal );
		MountedEffects.Spawn( "vietnam_turrets_tracer_dshk_primary", new Transform( muzzle ), MountName, end );
	}

	public override void OnDamage( in DamageInfo damage )
	{
		if ( !Networking.IsHost ) return;
		// A blast reaches the gunner only through the gun.
		base.OnDamage( damage );
		if ( Broken || damage.Damage <= 0 ) return;
		Health -= damage.Damage;
		if ( Health > 0 ) return;
		Broken = true;
		_triggerOwner = null;
		if ( GetOccupant() is { } player ) AskToLeave( player );
		_returns = RespawnTime;
		var at = GameObject.GetBounds().Center;
		BlowUp( at );
		new Explosion
		{
			Source = GameObject,
			Attacker = damage.Attacker,
			Position = at,
			Radius = ExplodeRadius,
			Damage = ExplodeDamage,
			ForceScale = 1
		}.Spawn( playPrefabSound: false, playPrefabParticle: false );
		if ( RespawnTime <= 0 ) Invoke( 0.5f, GameObject.Destroy );
	}

	/// <summary>Shows everybody that the gun blows up.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	void BlowUp( Vector3 at )
	{
		if ( Application.IsDedicatedServer ) return;
		MountedEffects.Spawn( "vietnam_turrets_explosion", new Transform( at ), MountName );
		if ( Sounds.Sound( "Weapon_Turrets_Generic.Explosion", MountName ) is { } sound ) Sound.Play( sound, at );
	}

	/// <summary>Brings back a gun that has blown up.</summary>
	void Restore()
	{
		Ammo = Capacity;
		Health = MaxHealth;
		Heat = 0;
		Spin = 0;
		Overheated = false;
		Broken = false;
	}

	/// <summary>Hides a gun that has blown up until it is back.</summary>
	void ShowBroken()
	{
		if ( Broken == _hidden ) return;
		_hidden = Broken;
		foreach ( var renderer in GetComponentsInChildren<ModelRenderer>( true ) ) renderer.Enabled = !_hidden;
		foreach ( var collider in GetComponentsInChildren<Collider>( true ) ) collider.Enabled = !_hidden;
	}

	protected override void OnDisabled()
	{
		_motor?.Stop();
		_motor = null;
		StopChatter();
		_triggerOwner = null;
		_sentTrigger = _wasSpinning = false;
		ReleaseBarrels();
		ReleaseBody();
	}

	protected override void OnDestroy() => _animation.Dispose();
}
