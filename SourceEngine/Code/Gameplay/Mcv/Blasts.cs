using System;

namespace Source1.Mcv;

/// <summary>The game authors each explosion once per kind of ground.</summary>
static class Blasts
{
	static string Ground( char material ) => material switch
	{
		'Q' => "asphalt",
		'R' => "brick",
		'D' or 'J' or (char)1 => "dirt",
		'B' or 'F' or 'H' => "flesh",
		'O' => "foliage",
		'Y' => "glass",
		'M' or 'G' or 'V' or 'P' or (char)12 or (char)14 or (char)15 or (char)16 => "metal",
		(char)11 => "mud",
		'U' or (char)8 => "paper",
		(char)2 or (char)5 => "plaster",
		'L' or (char)4 => "plastic",
		'N' => "sand",
		'K' => "snow",
		'T' => "tile",
		'S' or (char)10 => "water",
		'W' or (char)13 => "wood",
		(char)6 or (char)7 or (char)9 => "cloth",
		_ => "default"
	};

	/// <summary>The particle for a family of explosions on the ground at or under a point. Families with a single effect are named in full.</summary>
	internal static string Particle( Scene scene, string mount, string family, Vector3 position )
	{
		var name = $"vietnam_explosion_{family}";
		var ground = scene.Trace.Ray( position + Vector3.Up * 8, position + Vector3.Down * 48 ).WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" ).Run();
		var material = ground.Hit && Sandbox.Mounting.Directory.Get( mount ) is SourceGameMount source ? source.SurfaceGameMaterial( ground.Surface ) : '\0';
		var surface = $"{name}_{Ground( material )}";
		return MountedEffects.Exists( surface, mount ) ? surface : MountedEffects.Exists( $"{name}_default", mount ) ? $"{name}_default" : name;
	}

	/// <summary>
	/// Which way an explosion faces, as the game's explosion manifest has it: the hand grenade's, mortar's, artillery's and phosphorus's
	/// stand upright; the others (rockets, launcher grenades, M34, XM202) face out of what they hit, along their own x axis. Without a
	/// surface given, the ground under the point is used; in the open, up.
	/// </summary>
	internal static Rotation Facing( Scene scene, string family, Vector3 position, Vector3? surface = null )
	{
		if ( family is "handgrenade" or "mortarshell" or "artillery" or "phosphorus" or "napamstrike_main" ) return Rotation.Identity;
		var normal = surface ?? scene.Trace.Ray( position + Vector3.Up * 8, position + Vector3.Down * 48 ).WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" ).Run() switch
		{
			{ Hit: true } ground => ground.Normal,
			_ => Vector3.Up
		};
		// Source's VectorAngles: straight up or down keeps a yaw of 0.
		var flat = normal.WithZ( 0 ).Length;
		var yaw = flat < 0.0001f ? 0 : MathF.Atan2( normal.y, normal.x ).RadianToDegree();
		var pitch = MathF.Atan2( -normal.z, flat ).RadianToDegree();
		return Rotation.From( pitch, yaw, 0 );
	}

	/// <summary>Sets the characters and props around a burst alight that it can see.</summary>
	internal static void Ignite( Scene scene, Vector3 origin, float radius, GameObject attacker, GameObject weapon )
	{
		if ( radius <= 0 ) return;
		var reached = new HashSet<GameObject>();
		foreach ( var found in scene.FindInPhysics( new Sphere( origin, radius ) ) )
		{
			if ( found.GetComponentInParent<Component.IDamageable>() is not Component victim || !reached.Add( victim.GameObject ) ) continue;
			var sight = scene.Trace.Ray( origin + Vector3.Up * 8, victim.GameObject.GetBounds().Center ).WithoutTags( "trigger", "projectile", "playerclip" ).Run();
			if ( sight.Hit && sight.GameObject?.GetComponentInParent<Component.IDamageable>() != (Component.IDamageable)victim ) continue;
			Burning.Ignite( victim.GameObject, attacker, weapon );
		}
	}
}

/// <summary>
/// A character or prop set alight. It hurts them the same whatever lit it, for as long as that lights them for,
/// and lighting someone who is already burning changes nothing.
/// </summary>
[Hide]
public sealed class Burning : Component
{
	const float Duration = 4;
	const float Damage = 3, Interval = 0.2f;
	[Sync( SyncFlags.FromHost )] TimeUntil Expires { get; set; }
	TimeUntil _next;
	GameObject _attacker, _weapon, _flames;

	internal static void Ignite( GameObject target, GameObject attacker, GameObject weapon, float duration = Duration )
	{
		if ( !Networking.IsHost || !target.IsValid() ) return;
		if ( target.GetComponent<Prop>() is { } prop )
		{
			if ( prop.Health > 0 ) PropFire.Ignite( prop );
			return;
		}
		if ( !Npcs.IsCharacter( target ) || Npcs.HealthOf( target ) is not { Health: > 0 } ) return;
		var burn = target.GetComponent<Burning>();
		if ( !burn.IsValid() )
		{
			burn = target.AddComponent<Burning>();
			target.Network.Refresh( burn );
		}
		if ( burn.Expires > 0 ) return;
		burn._next = Interval;
		burn.Expires = duration;
		burn._attacker = attacker;
		burn._weapon = weapon;
	}

	protected override void OnStart() => KillIcon.Ready( KillIcon.Flame );

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || Expires <= 0 || _next > 0 ) return;
		if ( Npcs.HealthOf( GameObject ) is not { Health: > 0 } health || SourceWaterMap.IsUnderwater( Scene, WorldPosition + Vector3.Up * 24 ) )
		{
			Expires = 0;
			return;
		}
		// Counted from when it was due, so that the frame rate doesn't change what it does.
		_next = _next + Interval;
		var hit = new DamageInfo( Damage, _attacker.IsValid() ? _attacker : null, _weapon.IsValid() ? _weapon : KillIcon.Named( Scene, KillIcon.Flame ) ) { Position = WorldPosition };
		hit.Tags.Add( "burn" );
		health.OnDamage( hit );
	}

	protected override void OnUpdate()
	{
		var burning = Expires > 0;
		if ( Application.IsDedicatedServer || _flames.IsValid() == burning ) return;
		if ( !burning )
		{
			StopFlames();
			return;
		}
		var renderer = GetComponent<PlayerController>()?.Renderer ?? GetComponentInChildren<SkinnedModelRenderer>();
		if ( renderer.IsValid() ) _flames = MountedEffects.Attach( "burning_character", renderer.GameObject, Rounds.Mount );
	}

	protected override void OnDisabled() => StopFlames();

	void StopFlames()
	{
		if ( _flames.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flames );
		_flames = null;
	}
}

/// <summary>
/// One of the burning pieces a phosphorus strike throws: twenty of them leave the blast 14 units out of the ground, each on its own way
/// out of it at 525 units a second sideways and 770 up, bounce about for 5 s with the
/// game's tendril trail, and burn who they touch.
/// </summary>
[Hide]
public sealed class PhosphorusBit : Projectile
{
	const int Count = 20;
	// The blast's own white cloud hides people for a while, over two thirds of its radius.
	const float ScreenLasts = 8, ScreenShare = 2 / 3f;
	const float Out = 14, Across = 525, Up = 770, Burns = 5;
	// It hurts nobody and loses no speed for the first half second. After that a touch does 2 damage every 0.1 s and sets alight for 4 s.
	const float Harmless = 0.5f, Touch = 2, TouchWait = 0.1f, Alight = 4;
	// The corner of its box, 6 units either way.
	const float Reach = 10;
	const float Bounce = 0.4f, RestSpeed = 16;
	bool _resting;
	TimeUntil _nextTouch;

	protected override float Gravity => 500;
	protected override float Lifetime => Burns;
	protected override bool DrawModel => false;
	protected override float TraceRadius => 1;

	/// <summary>Throws a phosphorus strike's pieces out of a surface.</summary>
	internal static void Throw( GameObject attacker, string mount, Vector3 position, Vector3 normal, float radius )
	{
		SmokeScreen.Leave( position, radius * ScreenShare, ScreenLasts );
		var from = position + normal * Out;
		for ( var i = 0; i < Count; i++ )
		{
			var way = Vector3.Random.Normal;
			if ( way.Dot( normal ) < 0 ) way = -way;
			Spawn<PhosphorusBit>( attacker, mount, from, new Vector3( way.x * Across, way.y * Across, way.z * Up ), 0, 0, null,
				"vietnam_explosion_phosphorusstrike_tendrils" );
		}
	}

	protected override void Hit( SceneTraceResult tr )
	{
		if ( tr.HasTag( "source1_sky" ) )
		{
			GameObject.Destroy();
			return;
		}
		var early = Age < Harmless;
		Reflect( tr, early ? 1 : Bounce );
		if ( early ) return;
		if ( Velocity.Length < RestSpeed )
		{
			_resting = true;
			Velocity = Vector3.Zero;
		}
		else Landed( WorldPosition, MountName );
	}

	protected override bool Simulate()
	{
		if ( Age >= Harmless && _nextTouch <= 0 ) Burn();
		if ( !_resting ) return true;
		if ( Age > Burns ) GameObject.Destroy();
		return false;
	}

	void Burn()
	{
		_nextTouch = TouchWait;
		var touched = new HashSet<GameObject>();
		foreach ( var found in Scene.FindInPhysics( new Sphere( WorldPosition, Reach ) ) )
		{
			if ( found.GetComponentInParent<IDamageable>() is not Component victim || !touched.Add( victim.GameObject ) ) continue;
			var attacker = Attacker.IsValid() ? Attacker : null;
			var strike = KillIcon.Named( Scene, KillIcon.Phosphorus );
			Burning.Ignite( victim.GameObject, attacker, strike, Alight );
			if ( !Npcs.IsCharacter( victim.GameObject ) ) continue;
			var hit = new DamageInfo( Touch, attacker, strike ) { Position = WorldPosition };
			hit.Tags.Add( "burn" );
			((IDamageable)victim).OnDamage( hit );
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Landed( Vector3 position, string mount )
	{
		if ( Application.IsDedicatedServer ) return;
		MountedEffects.Spawn( "vietnam_explosion_phosphorusstrike_tendrilshit", new Transform( position ), mount );
		if ( Sounds.Sound( "PhosphorusStrike.CollideSizzleTouch", mount ) is { } sizzle ) Sound.Play( sizzle, position );
	}
}
