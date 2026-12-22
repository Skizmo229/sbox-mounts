using System;

namespace Source1.Mcv;

/// <summary>What a shot does: damage by distance and by where it hits, what it goes through, its kick, heat and effects.</summary>
public partial class Firearm
{
	const int MaxWalls = 4;

	protected override SceneTraceResult[] TraceVolley( int count, Vector2 spread )
	{
		if ( Script is not { } script ) return base.TraceVolley( count, spread );
		var hits = new SceneTraceResult[count];
		var beyond = new List<ShotEffect>();
		var aim = AimRay;
		for ( var i = 0; i < count; i++ )
			hits[i] = Shoot( script, aim with { Forward = aim.Forward.WithAimCone( spread.x, spread.y ) }, beyond );
		if ( beyond.Count > 0 ) ImpactsBeyond( [.. beyond] );
		AddHeat( script );
		return hits;
	}

	(GameObject Attacker, string[] Tags) _unseen;

	/// <summary>
	/// Bullets go through a character's movement box to the hitboxes in it. A trace holds only eight tags to leave out, and the
	/// collision rules fill them all, so what to leave out has to come first or it's dropped.
	/// </summary>
	protected override SceneTrace BulletTrace( Ray ray, float distance, float radius )
	{
		var attacker = Attacker;
		if ( _unseen.Tags is null || _unseen.Attacker != attacker ) _unseen = (attacker, ["playercontroller", OwnedProjectileTag( attacker )]);
		return Scene.Trace.Ray( ray, distance ).IgnoreGameObjectHierarchy( AimIgnoreRoot )
			.WithoutTags( _unseen.Tags ).WithCollisionRules( "bullet" ).Radius( radius ).UseHitboxes();
	}

	/// <summary>
	/// One bullet, through up to four things, or off one of them. Returns the first it hit; the marks it leaves after that go in <paramref name="beyond"/>.
	/// </summary>
	SceneTraceResult Shoot( ScriptWeapon script, Ray ray, List<ShotEffect> beyond )
	{
		SceneTraceResult first = default;
		var damage = Ballistics.Damage;
		var travelled = 0f;
		// Each body is hurt once, however many of its parts are in the way.
		GameObject body = null;
		for ( var wall = 0; ; wall++ )
		{
			// A line, as the game's own are. A trace with a radius can report a hit at distance 0 when it's exactly square to a surface.
			var trace = BulletTrace( ray, Ballistics.Range - travelled, 0 );
			var hit = (body.IsValid() ? trace.IgnoreGameObjectHierarchy( body ) : trace).Run();
			if ( wall == 0 ) first = hit;
			else if ( hit.Hit ) beyond.Add( Mark( hit ) );
			if ( !hit.Hit ) return first;

			travelled += hit.Distance;
			// The whole way so far counts again at each thing it hits, as in the game.
			damage *= MathF.Pow( script.RangeModifier ?? 1, travelled / 500 );
			if ( damage > RicochetDamage && Ricochet( hit, ray.Forward, out var away, out var sound ) )
			{
				// All it had left goes to whatever is in its new way, none to what turned it. It ends there.
				Ricocheted( hit.HitPosition, sound );
				var last = BulletTrace( new Ray( hit.HitPosition + hit.Normal * 0.1f, away ), Ballistics.Range - travelled, 0 ).Run();
				if ( !last.Hit ) return first;
				beyond.Add( Mark( last ) );
				ShootBullet( last, damage * BodyShare( script, last ), Ballistics.Force );
				return first;
			}
			ShootBullet( hit, damage * BodyShare( script, hit ), Ballistics.Force );
			if ( wall == MaxWalls || !Exit( script, hit, ray.Forward, out var exit, out var divisor ) || damage / divisor < 1 ) return first;

			if ( Npcs.IsCharacter( hit.GameObject ) ) body = hit.GameObject.Root;
			damage /= divisor;
			beyond.Add( Mark( exit ) );
			travelled += exit.HitPosition.Distance( hit.HitPosition );
			ray = new Ray( exit.HitPosition + ray.Forward * 0.1f, ray.Forward );
		}
	}

	// Below this much damage a bullet no longer glances off anything.
	const float RicochetDamage = 30;
	// How far off a mirror's way it may go, along each axis.
	const float RicochetScatter = 0.04362f;

	/// <summary>
	/// Whether a bullet glances off what it hit: only at a slight angle, at the most 8.6 degrees for metal, and even then not often.
	/// </summary>
	bool Ricochet( in SceneTraceResult hit, Vector3 forward, out Vector3 away, out string sound )
	{
		away = default;
		sound = null;
		if ( hit.Distance <= 0 || hit.HasTag( "source1_sky" ) || Npcs.IsCharacter( hit.GameObject ) ) return false;
		var into = -forward.Dot( hit.Normal );
		// Nothing deflects a bullet that comes in steeper than this.
		if ( into is < 0 or >= 0.15f ) return false;
		var (chance, steepest, kind) = SourceWaterMap.IsUnderwater( Scene, hit.HitPosition ) ? (5, 0.12f, "Water")
			: ContentMount?.SurfaceGameMaterial( ImpactSurface( hit ) ) switch
			{
				'M' => (25, 0.15f, "Metal"),
				'C' => (10, 0.12f, "Concrete"),
				'D' => (5, 0.08f, "Dirt"),
				'J' => (2, 0.05f, "Grass"),
				_ => (0, 0f, null)
			};
		if ( into >= steepest || Game.Random.Int( 0, 100 ) >= chance ) return false;
		float Off() => Game.Random.Float( -RicochetScatter, RicochetScatter );
		away = (forward + hit.Normal * (2 * into) + new Vector3( Off(), Off(), Off() )).Normal;
		sound = $"Bullet.Ricochet{kind}";
		return true;
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void Ricocheted( Vector3 position, string sound )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( sound, MountContent.OfWeapon( this ) ) is { } heard ) Sound.Play( heard, position );
	}

	static ShotEffect Mark( in SceneTraceResult hit ) => new( hit.HitPosition, true, hit.Normal, hit.GameObject, ImpactSurface( hit ), hit.StartPosition, NoEvents: true );

	internal static float BodyShare( ScriptWeapon script, in SceneTraceResult hit )
	{
		var part = hit.Hitbox?.Tags;
		var share = script.HitScale( part );
		// The sandbox doubles what a head takes by itself.
		return part?.Has( DamageTags.Headshot ) == true && Npcs.IsCharacter( hit.GameObject ) ? share * 0.5f : share;
	}

	/// <summary>Finds the far side of what a bullet hit, if its material lets this one through and it's thin enough.</summary>
	bool Exit( ScriptWeapon script, in SceneTraceResult hit, Vector3 forward, out SceneTraceResult exit, out float divisor )
	{
		exit = default;
		divisor = 1;
		if ( hit.HasTag( "source1_sky" ) ) return false;
		var surface = ImpactSurface( hit );
		(var depth, divisor) = script.Penetration.GetValueOrDefault( Material( ContentMount?.SurfaceGameMaterial( surface ) ?? '\0' ), (0, 1) );
		// The nearest open air behind it. Something else may stand just past a thin wall.
		const float step = 4;
		for ( var reach = Math.Min( step, depth ); depth > 0; reach = Math.Min( reach + step, depth ) )
		{
			var back = BulletTrace( new Ray( hit.HitPosition + forward * reach, -forward ), reach, 0 ).Run();
			if ( back.Hit && !back.StartedSolid && back.Distance > 0 && back.Distance < reach - 0.01f )
			{
				exit = back;
				return true;
			}
			if ( reach >= depth ) break;
		}
		return false;
	}

	static ScriptWeapon.Materials Material( char surface ) => surface switch
	{
		'M' => ScriptWeapon.Materials.Metal,
		'Y' or 'L' => ScriptWeapon.Materials.Glass,
		'C' or 'R' or (char)2 or (char)3 => ScriptWeapon.Materials.Concrete,
		'W' or 'T' or (char)13 => ScriptWeapon.Materials.Wood,
		_ => ScriptWeapon.Materials.Other
	};

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ImpactsBeyond( ShotEffect[] marks )
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var mark in marks ) OnShootImpact( mark );
	}

	// Each shot slides the view evenly over this long. The next takes over from what is left of it.
	const float SlideLength = 0.075f;
	Angles _slide;
	float _slideLeft;
	// How long an automatic has been fired without a break, and the same up to SlideTime, which runs back down afterwards.
	float _held, _heldSlide;

	protected override bool KickView( Angles? punch = null )
	{
		if ( LocalPlayer && Firing is { } script )
		{
			if ( !BipodDown )
			{
				var slide = !_aiming ? script.Slide : Vector2.Lerp( script.AimedSlide, script.HeldSlide, script.SlideTime > 0 ? _heldSlide / script.SlideTime : 0 );
				if ( Owner.IsDucking ) slide *= 0.5f;
				_slide = new Angles( -slide.x, slide.y * Game.Random.Float( 0.8f, 1.1f ) * (Game.Random.Int( 1 ) == 0 ? 1 : -1), 0 );
				_slideLeft = SlideLength;
			}
			if ( script.Shake.Scale > 0 ) (ShakeAmplitude, ShakeFrequency, ShakeDuration) = ShotShake( script );
			_crosshair = Math.Min( _crosshair + script.CrosshairGrowth, 15 );
			punch ??= Jolt( script );
		}
		return base.KickView( punch );
	}

	/// <summary>The sights shake as hard but slower and shorter than the hip, crouching steadies it, and firing on wears it down to a quarter.</summary>
	(float, float, float) ShotShake( ScriptWeapon script )
	{
		var (scale, frequency, duration) = script.Shake;
		if ( _aiming ) (frequency, duration) = (frequency * 0.8f, duration * 0.7f);
		else scale *= 0.7f;
		return (scale * MathX.Lerp( 1, 0.25f, Math.Min( _held, 1 ) ) * (Owner.IsDucking ? 0.75f : 1), frequency, duration);
	}

	/// <summary>A random jolt to the view, which the game turns down for the sideways part and more so for the tilt.</summary>
	internal static Angles? Jolt( ScriptWeapon script )
	{
		var (low, high) = (script.KickMin, script.KickMax);
		return low == high ? null : new Angles( -Game.Random.Float( low.pitch, high.pitch ), -Game.Random.Float( low.yaw, high.yaw ) * 2 / 3, -Game.Random.Float( low.roll, high.roll ) * 0.5f );
	}

	// Pushed back by firing on, in units.
	float _pushed;
	float _bob, _bobSpeed;
	float _crosshair;

	// How far the view has widened for a sprint.
	float _sprint;

	void UpdateKick( ScriptWeapon script )
	{
		if ( _slideLeft > 0 )
		{
			var step = Math.Min( _slideLeft, Time.Delta );
			_slideLeft -= step;
			Owner.EyeAngles += _slide * (step / SlideLength);
		}
		var held = PrimaryAutomatic && PrimaryDelay < 1 && Clip1 > 0 && Input.Down( "attack1" ) && TimeSinceShoot < PrimaryDelay + 0.05f;
		_held = held ? _held + Time.Delta : 0;
		_heldSlide = Math.Clamp( _heldSlide + (held ? Time.Delta : -Time.Delta), 0, script.SlideTime );
		_sprint = Math.Clamp( _sprint + Time.Delta * (SprintsNow ? 4 * (1 - _sprint) : -3 * _sprint), 0, 1 );
		var firing = TimeSinceShoot < PrimaryDelay + 0.05f;
		_pushed = firing ? Math.Min( _pushed + Time.Delta * MathX.Lerp( 0.85f, 0.5f, Aim ), script.PushBack ) : _pushed * MathF.Pow( 0.85f, Time.Delta * 60 );
		_crosshair *= MathF.Exp( -5 * Time.Delta );
		// A stride goes by the ground covered.
		_bobSpeed = _bobSpeed.Approach( Math.Min( Owner.Velocity.WithZ( 0 ).Length, 320 ), Time.Delta * 640 );
		_bob += Time.Delta * _bobSpeed / 320;
	}

	/// <summary>Where firing on and walking with the sights up move the gun.</summary>
	Vector3 Sway( ScriptWeapon script )
	{
		const float cycle = 0.8f * 2 / 7;
		// A heavier gun swings further, and off the ground it hardly does.
		var stride = HasOwner ? _bobSpeed * (Owner.IsOnGround ? 0.00625f : 0.00125f) * Math.Max( script.Mass, 2 ) / 8 * script.AimedBob * Aim : 0;
		var step = _bob / cycle * MathF.Tau;
		// It goes up and down with each step, and hardly sideways.
		var side = Math.Clamp( (0.3f + 0.7f * MathF.Sin( step * 0.5f )) * stride * 0.4f, -8, 8 ) * 0.075f;
		return new( -_pushed, -side, Math.Clamp( (0.3f + 0.7f * MathF.Sin( step )) * stride * 0.25f, -7, 4 ) * 1.15f );
	}

	float _heat;
	TimeUntil _overheated;

	void AddHeat( ScriptWeapon script )
	{
		if ( script.Heat.Rate <= 0 || NpcControlled ) return;
		_heat += script.Heat.Rate;
		if ( _heat < 1 ) return;
		_heat = 1;
		_overheated = script.Heat.Duration;
		Overheat();
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void Overheat()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( "Weapon_Foley_Turrets_DSHK.Overheat", MountContent.OfWeapon( this ) ) is { } sound ) Sounds.PlayWeaponSound( this, sound );
		AttachToMuzzle( "vietnam_turrets_overheat" );
	}

	void AttachToMuzzle( string particle )
	{
		var mount = MountContent.OfWeapon( this );
		if ( WeaponModel is WeaponViewModel view )
		{
			if ( view.Renderer.GetAttachmentObject( view.Muzzle ) is { IsValid: true } port ) MountedEffects.Attach( particle, view.EffectAnchor( port ), mount );
		}
		else if ( WeaponModel?.MuzzleGameObject is { IsValid: true } muzzle ) MountedEffects.Attach( particle, muzzle, mount );
	}

	readonly MuzzleLight _light = new();
	float _smoke;
	TimeUntil _nextSmoke;
	TimeUntil? _boltWorked;

	/// <summary>The muzzle in the world, pointing where the gun shoots.</summary>
	Transform ShotFrom => new( WeaponModel is WeaponViewModel view ? view.MuzzlePosition : GetMuzzleTransform().Position, Rotation.LookAt( AimRay.Forward ) );

	protected override void OnShootEffects( ShotEffect shot )
	{
		if ( IsPair && !shot.NoEvents ) NextHand();
		base.OnShootEffects( shot );
		if ( shot.NoEvents || Application.IsDedicatedServer || Firing is not { } script ) return;
		if ( script.Flash is not null ) _light.Flash( Scene, script.Light, MountContent.OfWeapon( this ), ShotFrom );
		if ( UsesPrimaryClip && Clip1 > 0 && Clip1 <= PrimaryClipSize * 0.2f ) Sounds.PlayWeaponSound( this, "nearlyempty" );
		if ( !GrenadeMode ) _boltWorked = PrimaryDelay * 0.35f;
		if ( script.AfterSmoke is not { } smoke || script.AfterSmokeShots <= 0 || ++_smoke < script.AfterSmokeShots || _nextSmoke > 0 ) return;
		_nextSmoke = 2;
		AttachToMuzzle( smoke );
	}

	/// <summary>
	/// The special attack of a double-barrelled gun: everything it has loaded, in one go and with one kick. A pair of them fires
	/// all four barrels. With a single shell left it's an ordinary shot.
	/// </summary>
	void FireBarrels( ScriptWeapon script )
	{
		var barrels = Math.Min( Clip1, script.Barrels );
		if ( barrels < 2 )
		{
			if ( barrels == 1 ) FirePrimary();
			else if ( NextPrimaryFire <= 0 ) DryFire();
			return;
		}
		if ( !CanPrimaryAttack() || !FiresUnderwater && BlockSubmergedShot( blockBothTriggers: true ) || !TakePrimaryAmmo( barrels ) ) return;
		var volley = FireVolley( Ballistics.Pellets * barrels );
		SetNextFire( PrimaryDelay );
		BarrelEffects( volley, barrels );
		DoRecoil();
	}

	// Each barrel is heard by itself, this long after the one before.
	const float BarrelGap = 0.015f;
	int _barrelsShown, _barrelsUnheard;
	float _barrelHeard;

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void BarrelEffects( ShotEffect[] volley, int barrels )
	{
		_barrelsShown = barrels;
		foreach ( var pellet in volley ) OnShootEffects( pellet );
		_barrelsShown = 0;
		_barrelsUnheard = barrels - 1;
		_barrelHeard = Time.Now;
	}

	void UpdateBarrels()
	{
		// On the frame nearest to its time, but never the same one as the last.
		if ( _barrelsUnheard <= 0 || Time.Now <= _barrelHeard || _barrelHeard + BarrelGap - Time.Now > Time.Delta * 0.5f ) return;
		_barrelsUnheard--;
		_barrelHeard = Time.Now;
		Sounds.PlayWeaponSound( this, "single_shot" );
	}

	/// <summary>Each frame for everyone who sees the gun.</summary>
	void UpdateShotEffects()
	{
		if ( Script is not { } script ) return;
		UpdateBarrels();
		_light.Update( script.Light, ShotFrom );
		_smoke = Math.Max( 0, _smoke - Time.Delta * 0.5f );
		if ( TimeSinceShoot > PrimaryDelay ) _heat = Math.Max( 0, _heat - script.Heat.Cooling * Time.Delta );
		if ( _boltWorked is not { } worked || worked > 0 ) return;
		_boltWorked = null;
		Foley.Heard( this, "player_reload_cycle" );
	}

	internal override bool PerPelletTracers => Ballistics.Pellets > 1 || base.PerPelletTracers;

	protected override void DrawTracer( Vector3 start, Vector3 end )
	{
		if ( Script is not { } script )
		{
			base.DrawTracer( start, end );
			return;
		}
		if ( IsPair && WeaponModel is WeaponViewModel view ) start = view.MuzzlePosition;
		var tracer = Game.Random.Int( 0, script.TracerVariety ) == 0 ? script.Tracer : script.FaintTracer;
		if ( tracer is not null ) MountedEffects.Spawn( tracer, new Transform( start, Rotation.LookAt( end - start ) ), MountContent.OfWeapon( this ), end );
	}

	readonly FirstDraw _firstDraw = new();
	internal bool DrawsFirst => _firstDraw.Plays;
	internal override string SelectDrawClip() => _firstDraw.Clip( this );

	protected override void OnEquipped()
	{
		_firstDraw.Begin( this );
		base.OnEquipped();
		Foley.Heard( this, "player_deploy" );
		Foley.Heard( this, "player_grenade_on" );
	}

	/// <summary>An empty rifle takes a whole stripper clip, and single rounds otherwise.</summary>
	protected override void OnReloadStarted()
	{
		if ( Setup.ViewModel is { } model && Setup.MagazineReloadTimes is not null && ModelSequences.Of( model ).FindActivity( "ACT_VM_SHOTGUN_RELOAD" ) is not null )
			IncrementalReloading = Clip1 > 0;
		if ( IsPair ) TimePairReload();
		Foley.Heard( this, "player_reload" );
		base.OnReloadStarted();
	}

	protected override void OnReloadInserted()
	{
		base.OnReloadInserted();
		Foley.Heard( this, "player_reload_loop" );
	}
}

/// <summary>A casing with the bounce, trail and smoke its gun's script names.</summary>
sealed record ScriptShell( ScriptWeapon Script, string Attachment ) : ShellEjection( Script.Shell, Attachment )
{
	public override void Eject( GameObject port, Rotation eye, Vector3 inherited, string mount, ViewModel view = null )
	{
		var forward = port.WorldRotation.Forward;
		var shell = WeaponEffects.EjectBrass( Model, view?.DrawnPosition( port ) ?? port.WorldPosition, view?.DrawnDirection( forward ) ?? forward, eye, mount, Script.ShellBounce );
		if ( Script.ShellTrail is not null ) MountedEffects.Attach( Script.ShellTrail, shell, mount );
		if ( Script.ShellSmoke is not null ) MountedEffects.Attach( Script.ShellSmoke, view?.EffectAnchor( port ) ?? port, mount );
	}
}
