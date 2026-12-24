using System;

namespace Source1.Mcv;

/// <summary>
/// One of the game's guns on a mounting: a machine gun, its automatic grenade launcher or a recoilless rifle. A player mans it
/// with the use key, fires it with attack, and leaves it with the use key or by setting off somewhere. It overheats, runs dry
/// until an ammunition box is used beside it, and blows up when it takes too much damage.
/// </summary>
[Title( "Mounted Gun" ), Category( "Military Conflict: Vietnam" )]
public sealed class MountedGun : BaseChair, Component.IDamageable, ITakesAmmunition
{
	[Property] public string MountName { get; set; }
	[Property] public SkinnedModelRenderer Renderer { get; set; }
	[Property] public string Title { get; set; }
	/// <summary>The name its sound scripts go by, such as M2Browning.</summary>
	[Property] public string Gun { get; set; }
	[Property] public int Capacity { get; set; } = 300;
	/// <summary>Rounds a second.</summary>
	[Property] public float FireRate { get; set; } = 8;
	[Property] public float Damage { get; set; } = 55;
	/// <summary>How far a shot can stray for each unit it goes.</summary>
	[Property] public float Spread { get; set; }

	// Heat runs from 0 (cold) to 1 (overheated). The defaults are the game's own (its server's vietnam_mountedgun_* settings).

	/// <summary>
	/// Heat each round adds, as a share of full heat (1 = overheated) per shot. Times the fire rate, that's the heat a
	/// second while firing. The game: 0.013 for the machine guns (77 rounds from cold), 0.1 for the Mk 19, 0 for the recoilless guns.
	/// </summary>
	[Property, Group( "Heat" ), Title( "Heat Per Shot (share of full)" )] public float HeatPerShot { get; set; }
	/// <summary>Seconds after the next round was due before a gun that isn't overheated starts to cool. The game: 0.5 s (a quarter of its overheat time).</summary>
	[Property, Group( "Heat" ), Title( "Cooling Delay (s)" )] public float CoolingDelay { get; set; } = 0.5f;
	/// <summary>Heat it loses each second while it rests, as a share of full heat per second. The game: 1.4 a second (twice its cooldown rate), so 0.7 s from full to cold.</summary>
	[Property, Group( "Heat" ), Title( "Cooling Rate (share of full / s)" )] public float CoolingRate { get; set; } = 1.4f;
	/// <summary>Seconds after its last round was due before an overheated gun starts to cool. The game: 2 s.</summary>
	[Property, Group( "Heat" ), Title( "Overheat Time (s)" )] public float OverheatTime { get; set; } = 2;
	/// <summary>Heat an overheated gun loses each second once it cools, as a share of full heat per second. The game: 0.7 a second, so 1.4 s from full to cold.</summary>
	[Property, Group( "Heat" ), Title( "Overheat Cooling Rate (share of full / s)" )] public float OverheatCoolingRate { get; set; } = 0.7f;
	/// <summary>An overheated gun fires again once it has cooled to this share of full heat. The game: 0, cold again.</summary>
	[Property, Group( "Heat" ), Title( "Fires Again At (share of full)" )] public float ReadyHeat { get; set; }
	/// <summary>Cooling is multiplied by this while its barrels still turn (a factor, no unit). The game: 0.8.</summary>
	[Property, Group( "Heat" ), Title( "Spinning Cooling Scale (x)" )] public float SpinningCoolingScale { get; set; } = 0.8f;
	/// <summary>How long its barrels take to get up to speed before the first round. Zero for a gun whose barrels don't turn.</summary>
	[Property] public float WindUp { get; set; }
	[Property] public float WindDown { get; set; }
	/// <summary>The bone that turns its barrels.</summary>
	[Property] public string SpinBone { get; set; }
	/// <summary>How far its aiming pose goes for each degree up, over 1 for a model whose barrel rises less than its pose says.</summary>
	[Property] public float UpPose { get; set; } = 1;
	/// <summary>Above zero for one that fires rounds that burst.</summary>
	[Property] public float BlastRadius { get; set; }
	[Property] public float RoundSpeed { get; set; }
	[Property] public float RoundFall { get; set; }
	[Property] public string RoundModel { get; set; }
	[Property] public string RoundTrail { get; set; }
	[Property] public string BlastFamily { get; set; }
	[Property] public string MuzzleFlash { get; set; }
	[Property] public string Casings { get; set; }
	/// <summary>The sound of the next round going in, for one that's loaded by hand.</summary>
	[Property] public bool Loads { get; set; }
	[Property] public float MaxHealth { get; set; } = 500;
	[Property] public float ExplodeDamage { get; set; } = 40;
	[Property] public float ExplodeRadius { get; set; } = 20;
	/// <summary>How long after blowing up it's back. Zero for one that's gone for good.</summary>
	[Property] public float RespawnTime { get; set; }

	[Sync( SyncFlags.FromHost )] public int Ammo { get; private set; }
	[Sync( SyncFlags.FromHost ), Change( nameof( OnHeatChanged ) )] public float Heat { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool Overheated { get; private set; }
	[Sync( SyncFlags.FromHost )] public float Health { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool Broken { get; private set; }
	/// <summary>How fast the barrels turn, from 0 to the 1 they fire at.</summary>
	[Sync( SyncFlags.FromHost )] public float Spin { get; private set; }

	const float Range = 8192, NoLeaving = 0.5f, Refill = 0.385f;
	static readonly (string, bool)[] Sequences = [("idle", true), ("activate", false), ("fire", false), ("retract", false), ("idle_inactive", true)];
	static readonly TagSet BulletTags = new( [DamageTags.Bullet] );

	readonly AnimationPlayer _animation = new();
	PlayerController _triggerOwner;
	SkinnedModelRenderer _body;
	SoundHandle _motor, _chatter;
	TimeUntil _nextShot, _returns;
	TimeSince _manned, _lastShot, _shown;
	float _barrels;
	GameObject _barrel;
	Rotation _barrelRest;
	Vector3 _barrelAxis;
	bool _wasManned, _sentTrigger, _wasSpinning, _wasOverheated, _hidden;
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

	/// <summary>Puts back a part of what it holds, as an ammunition box does.</summary>
	bool ITakesAmmunition.Resupply()
	{
		if ( !Networking.IsHost || Broken || Ammo >= Capacity ) return false;
		Ammo = Math.Min( Capacity, Ammo + Math.Max( 1, (int)MathF.Ceiling( Capacity * Refill ) ) );
		return true;
	}

	public override void UpdatePlayerAnimator( PlayerController controller, SkinnedModelRenderer renderer )
	{
		base.UpdatePlayerAnimator( controller, renderer );
		if ( !renderer.IsValid() || !Renderer.IsValid() ) return;
		if ( _body != renderer ) ReleaseBody();
		_body = renderer;
		Reach( "ik.hand_left", "L_hand" );
		Reach( "ik.hand_right", "R_hand" );
	}

	void Reach( string hand, string grip )
	{
		if ( Renderer.GetAttachment( grip ) is not { } at ) return;
		var parameters = _body.Animation.Parameters;
		if ( parameters.TrySet( hand, _body.WorldTransform.ToLocal( at ) ) ) parameters.TrySet( $"{hand}.enabled", true );
	}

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
		// The view the game gives its gunner, which rides on the gun.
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
			if ( _manned > NoLeaving && (Input.Pressed( "forward" ) || Input.Pressed( "backward" ) || Input.Pressed( "left" ) || Input.Pressed( "right" )) )
				AskToLeave( player );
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

	void Animate( PlayerController player, bool manned )
	{
		if ( !_animation.Ensure( Renderer, Sequences, "idle_inactive" ) ) return;
		if ( manned != _wasManned ) _animation.Play( manned ? "activate" : "retract", restart: true );
		else if ( _animation.Finished && _animation.Current is "activate" or "fire" ) _animation.Play( "idle" );
		else if ( _animation.Finished && _animation.Current == "retract" ) _animation.Play( "idle_inactive" );
		if ( manned )
		{
			var aim = Aim( player );
			_animation.SetPoseParameter( "aim_yaw", aim.yaw );
			// Like the angle, the pose counts up as the barrel dips.
			_animation.SetPoseParameter( "aim_pitch", aim.pitch < 0 ? aim.pitch * UpPose : aim.pitch );
		}
		_animation.Tick();
		TurnBarrels();
	}

	void TurnBarrels()
	{
		if ( SpinBone is null || Application.IsDedicatedServer ) return;
		if ( !_barrel.IsValid() )
		{
			if ( Renderer.GetBoneObject( SpinBone ) is not { IsValid: true } bone || Renderer.GetAttachment( "muzzle" ) is not { } muzzle ) return;
			_barrel = bone;
			_barrelRest = bone.LocalRotation;
			_barrelAxis = bone.WorldRotation.Inverse * muzzle.Rotation.Forward;
			bone.Flags |= GameObjectFlags.ProceduralBone;
		}
		// Three turns a second at full speed.
		_barrels = (_barrels + Spin * 1080 * Time.Delta) % 360;
		_barrel.LocalRotation = _barrelRest * Rotation.FromAxis( _barrelAxis, _barrels );
	}

	void ReleaseBarrels()
	{
		if ( _barrel.IsValid() )
		{
			_barrel.LocalRotation = _barrelRest;
			_barrel.Flags &= ~GameObjectFlags.ProceduralBone;
		}
		_barrel = null;
	}

	Angles Aim( PlayerController player )
	{
		var aim = player.EyeAngles.Normal;
		return new Angles( aim.pitch.Clamp( PitchRange.x, PitchRange.y ), aim.yaw.Clamp( YawRange.x, YawRange.y ), 0 );
	}

	/// <summary>The sounds and smoke that go with what the gun is doing, which everyone works out from its synced state.</summary>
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
			if ( spinning && Sounds.Sound( $"Weapon_Foley_Turrets_{Gun}.MotorLoop", MountName ) is { } loop ) _motor = GameObject.PlaySound( loop );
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

	void StopChatter()
	{
		_chatter?.Stop();
		_chatter = null;
	}

	void Cue( string name )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( name, MountName ) is { } sound ) GameObject.PlaySound( sound );
	}

	void Attach( string effect, string attachment )
	{
		if ( Renderer.IsValid() && Renderer.GetAttachmentObject( attachment ) is { IsValid: true } anchor )
			MountedEffects.Attach( effect, anchor, MountName );
	}

	void DrawReadout()
	{
		if ( !Scene.Camera.IsValid() ) return;
		using var painter = Scene.Camera.BeginHud();
		var screen = Scene.Camera.ScreenRect.Size;
		var scale = screen.y / 1080;
		var centre = new Vector2( screen.x * 0.5f, screen.y * 0.82f );

		// A small cross where the gun points, as its view has no weapon's crosshair.
		var middle = screen * 0.5f;
		painter.Fill = Color.White.WithAlpha( 0.8f );
		painter.Rect( new Rect( middle.x - 7 * scale, middle.y - scale, 14 * scale, 2 * scale ) );
		painter.Rect( new Rect( middle.x - scale, middle.y - 7 * scale, 2 * scale, 14 * scale ) );

		var note = Ammo <= 0 ? "out of ammunition" : Overheated ? "overheated" : $"{Ammo} / {Capacity}";
		painter.TextStyle = new TextStyle { Color = Ammo > 0 && !Overheated ? Color.White : new Color( 1, 0.3f, 0.2f ), FontSize = 24 * scale, Alignment = TextFlag.Center };
		painter.Text( $"{Title}   {note}", new Rect( centre.x - 300 * scale, centre.y - 34 * scale, 600 * scale, 30 * scale ) );
		if ( HeatPerShot <= 0 ) return;
		var bar = new Rect( centre.x - 110 * scale, centre.y, 220 * scale, 6 * scale );
		painter.Fill = Color.Black.WithAlpha( 0.5f );
		painter.Rect( bar );
		painter.Fill = Overheated ? new Color( 1, 0.25f, 0.15f ) : Color.Lerp( Color.White, new Color( 1, 0.55f, 0.1f ), Heat );
		painter.Rect( new Rect( bar.Left, bar.Top, bar.Width * Heat.Clamp( 0, 1 ), bar.Height ) );
	}

	void OnHeatChanged( float previous, float heat )
	{
		if ( !Application.IsDedicatedServer && Renderer.IsValid() ) Renderer.Attributes.Set( "SourceEntityHeat", heat );
	}

	[Rpc.Host]
	void SetTrigger( PlayerController player, bool down )
	{
		if ( !player.IsValid() || player != GetOccupant() || Rpc.Caller != Connection.Local && player.Network.Owner != Rpc.Caller ) return;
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
	/// As the game does it: a gun cools once it has rested a while after the round that was due last, and one that overheated
	/// waits longer, cools slower, and fires again only once it is cool enough.
	/// </summary>
	void Cool()
	{
		var rested = _lastShot - (FireRate > 0 ? 1 / FireRate : 0);
		if ( rested > (Overheated ? OverheatTime : CoolingDelay) )
			Heat = Heat.Approach( 0, Time.Delta * (Overheated ? OverheatCoolingRate : CoolingRate) * (Spin > 0 ? SpinningCoolingScale : 1) );
		if ( Overheated && Heat <= ReadyHeat ) Overheated = false;
	}

	void Fire( PlayerController player )
	{
		var aim = WorldRotation * Rotation.From( Aim( player ) );
		var muzzle = Renderer.GetAttachment( "muzzle" )?.Position ?? WorldTransform.PointToWorld( Vector3.Up * 30 ) + aim.Forward * 30;
		var eye = CalculateEyeTransform( player ).Position;
		var sight = Scene.Trace.Ray( eye, eye + aim.Forward * Range )
			.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( player.GameObject ).AsBullet().Run();
		// From the muzzle to what's under the sight.
		var toward = sight.EndPosition - muzzle;
		var direction = toward.Length > 64 && Vector3.Dot( toward.Normal, aim.Forward ) > 0.9f ? toward.Normal : aim.Forward;
		var disc = Game.Random.Float( 0, MathF.PI * 2 );
		var stray = MathF.Sqrt( Game.Random.Float() ) * Spread;
		direction = (direction + (aim.Right * MathF.Cos( disc ) + aim.Up * MathF.Sin( disc )) * stray).Normal;

		Ammo--;
		_lastShot = 0;
		Heat = MathF.Min( 1, Heat + HeatPerShot );
		if ( Heat >= 1 ) Overheated = true;
		if ( BlastRadius > 0 )
		{
			var round = Projectile.Spawn<ExplosiveRound>( player.GameObject, MountName, muzzle, direction * RoundSpeed, Damage, BlastRadius, RoundModel, RoundTrail );
			round.Family = BlastFamily;
			KillIcon.Pass( GameObject, round.GameObject );
			round.Fall = RoundFall;
			round.LaunchIgnoreRoot = GameObject;
			ShowShot( muzzle + direction * 64, false, Vector3.Zero, null, null );
			return;
		}
		var hit = Scene.Trace.Ray( muzzle, muzzle + direction * Range )
			.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( player.GameObject ).AsBullet().Run();
		BaseCombatWeapon.ShootBullet( hit, Damage, DamageForce.FromDamage( Damage ), player.GameObject, GameObject, BulletTags );
		ShowShot( hit.EndPosition, hit.Hit, hit.Normal, hit.GameObject, hit.Surface );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowShot( Vector3 end, bool hit, Vector3 normal, GameObject struck, Surface surface )
	{
		if ( Application.IsDedicatedServer || !Renderer.IsValid() ) return;
		_shown = 0;
		// The minigun's fire is one sound for as long as it goes on.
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
		// A blast reaches whoever is at it only through here.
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
		new Explosion { Source = GameObject, Attacker = damage.Attacker, Position = at, Radius = ExplodeRadius, Damage = ExplodeDamage, ForceScale = 1 }
			.Spawn( playPrefabSound: false, playPrefabParticle: false );
		if ( RespawnTime <= 0 ) Invoke( 0.5f, GameObject.Destroy );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void BlowUp( Vector3 at )
	{
		if ( Application.IsDedicatedServer ) return;
		MountedEffects.Spawn( "vietnam_turrets_explosion", new Transform( at ), MountName );
		if ( Sounds.Sound( "Weapon_Turrets_Generic.Explosion", MountName ) is { } sound ) Sound.Play( sound, at );
	}

	void Restore()
	{
		Ammo = Capacity;
		Health = MaxHealth;
		Heat = 0;
		Spin = 0;
		Overheated = false;
		Broken = false;
	}

	/// <summary>A gun that has blown up is out of sight until it's back.</summary>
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
