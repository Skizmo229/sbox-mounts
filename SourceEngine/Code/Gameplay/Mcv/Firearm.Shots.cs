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

	/// <summary>One bullet, through up to four things. Returns the first it hit; the marks it leaves after that go in <paramref name="beyond"/>.</summary>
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
			var left = damage * MathF.Pow( script.RangeModifier ?? 1, travelled / 500 );
			ShootBullet( hit, left * BodyShare( script, hit ), Ballistics.Force );
			if ( wall == MaxWalls || !Exit( script, hit, ray.Forward, out var exit, out var divisor ) || left / divisor < 1 ) return first;

			if ( Npcs.IsCharacter( hit.GameObject ) ) body = hit.GameObject.Root;
			damage /= divisor;
			beyond.Add( Mark( exit ) );
			travelled += exit.HitPosition.Distance( hit.HitPosition );
			ray = new Ray( exit.HitPosition + ray.Forward * 0.1f, ray.Forward );
		}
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

	// The sliding recoil takes the script's own time to go from the hip's to the sights', whatever the sights take.
	float _slideAim;

	protected override bool KickView( Angles? punch = null )
	{
		if ( LocalPlayer && Firing is { } script )
		{
			if ( !BipodDown )
			{
				var slide = Vector2.Lerp( script.Slide, script.AimedSlide, _slideAim );
				_slide += new Angles( -slide.x, -slide.y, 0 );
			}
			_crosshair = Math.Min( _crosshair + script.CrosshairGrowth, 15 );
			punch ??= Jolt( script );
		}
		return base.KickView( punch );
	}

	/// <summary>A random jolt to the view, which the game turns down for the sideways part and more so for the tilt.</summary>
	internal static Angles? Jolt( ScriptWeapon script )
	{
		var (low, high) = (script.KickMin, script.KickMax);
		return low == high ? null : new Angles( -Game.Random.Float( low.pitch, high.pitch ), -Game.Random.Float( low.yaw, high.yaw ) * 2 / 3, -Game.Random.Float( low.roll, high.roll ) * 0.5f );
	}

	// Pushed back by firing on, in units.
	float _pushed;
	float _bob;
	float _crosshair;

	void UpdateKick( ScriptWeapon script )
	{
		_slideAim = script.SlideTime > 0 ? MathX.Approach( _slideAim, _aiming ? 1 : 0, Time.Delta / script.SlideTime ) : Aim;
		var firing = TimeSinceShoot < PrimaryDelay + 0.05f;
		_pushed = firing ? Math.Min( _pushed + Time.Delta * MathX.Lerp( 0.85f, 0.5f, Aim ), script.PushBack ) : _pushed * MathF.Pow( 0.85f, Time.Delta * 60 );
		_crosshair *= MathF.Exp( -5 * Time.Delta );
		_bob += Time.Delta;
	}

	/// <summary>Where firing on and walking with the sights up move the gun.</summary>
	Vector3 Sway( ScriptWeapon script )
	{
		const float cycle = 0.8f;
		var stride = HasOwner && Owner.IsOnGround ? Owner.Velocity.WithZ( 0 ).Length * 0.0016f * script.AimedBob * Aim : 0;
		var step = _bob / cycle * MathF.Tau;
		return new( -_pushed, MathF.Sin( step * 0.5f ) * stride, MathF.Sin( step ) * stride * 0.6f );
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

	protected override void OnEquipped()
	{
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
