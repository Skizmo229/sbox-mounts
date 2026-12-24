using System;

namespace Source1.Mcv;

/// <summary>Which of the game's explosion effects to play where, and what an explosion sets on fire.</summary>
static class Blasts
{
	/// <summary>
	/// The name of a kind of ground in the names of the explosion effects, by the game's letter for a surface material. The game has each
	/// explosion once for each kind of ground.
	/// </summary>
	static string GroundName( char material ) => material switch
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

	/// <summary>The ground at a point or just under it.</summary>
	static SceneTraceResult GroundAt( Scene scene, Vector3 position ) =>
		scene.Trace.Ray( position + Vector3.Up * 8, position + Vector3.Down * 48 )
			.WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" ).Run();

	/// <summary>The name of the particle effect for an explosion on the ground at a point or just under it.</summary>
	/// <param name="scene">The scene of the explosion.</param>
	/// <param name="mount">The mount that has the effects.</param>
	/// <param name="family">
	/// Which of the game's explosions it is, such as handgrenade: the part of the effects' names between "vietnam_explosion_" and the kind
	/// of ground. An explosion with the same effect on every ground has nothing after this part.
	/// </param>
	/// <param name="position">Where the explosion is.</param>
	internal static string Particle( Scene scene, string mount, string family, Vector3 position )
	{
		var name = $"vietnam_explosion_{family}";
		var ground = GroundAt( scene, position );
		var material = ground.Hit && Sandbox.Mounting.Directory.Get( mount ) is SourceGameMount source
			? source.SurfaceGameMaterial( ground.Surface )
			: '\0';
		var onGround = $"{name}_{GroundName( material )}";
		if ( MountedEffects.Exists( onGround, mount ) ) return onGround;
		return MountedEffects.Exists( $"{name}_default", mount ) ? $"{name}_default" : name;
	}

	/// <summary>
	/// Which way an explosion faces, by the game's explosion manifest. The explosions of hand grenades, mortars, artillery and phosphorus
	/// stand upright. The others (rockets, launcher grenades, M34, XM202) face out of what they hit, along their own x axis.
	/// </summary>
	/// <param name="scene">The scene of the explosion.</param>
	/// <param name="family">Which of the game's explosions it is, as in <see cref="Particle"/>.</param>
	/// <param name="position">Where the explosion is.</param>
	/// <param name="surface">
	/// The normal of the surface it hit, or null to use the ground under it. Without any ground there, it faces up.
	/// </param>
	internal static Rotation Facing( Scene scene, string family, Vector3 position, Vector3? surface = null )
	{
		if ( family is "handgrenade" or "mortarshell" or "artillery" or "phosphorus" or "napamstrike_main" ) return Rotation.Identity;
		var normal = surface ?? (GroundAt( scene, position ) is { Hit: true } ground ? ground.Normal : Vector3.Up);
		// As in Source's VectorAngles, straight up or down has a yaw of 0.
		var flat = normal.WithZ( 0 ).Length;
		var yaw = flat < 0.0001f ? 0 : MathF.Atan2( normal.y, normal.x ).RadianToDegree();
		var pitch = MathF.Atan2( -normal.z, flat ).RadianToDegree();
		return Rotation.From( pitch, yaw, 0 );
	}

	/// <summary>Sets on fire the characters and props around an explosion, unless something shields them from it.</summary>
	internal static void Ignite( Scene scene, Vector3 origin, float radius, GameObject attacker, GameObject weapon )
	{
		if ( radius <= 0 ) return;
		var reached = new HashSet<GameObject>();
		foreach ( var found in scene.FindInPhysics( new Sphere( origin, radius ) ) )
		{
			if ( found.GetComponentInParent<Component.IDamageable>() is not Component victim
				|| !reached.Add( victim.GameObject ) ) continue;
			var sight = scene.Trace.Ray( origin + Vector3.Up * 8, victim.GameObject.GetBounds().Center )
				.WithoutTags( "trigger", "projectile", "playerclip" ).Run();
			if ( sight.Hit && sight.GameObject?.GetComponentInParent<Component.IDamageable>() != (Component.IDamageable)victim ) continue;
			Burning.Ignite( victim.GameObject, attacker, weapon );
		}
	}
}
