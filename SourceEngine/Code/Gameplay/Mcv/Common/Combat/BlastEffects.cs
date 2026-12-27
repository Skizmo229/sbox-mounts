using System;

namespace Source1.Mcv;

/// <summary>Picks the game's particle effects for explosions, and sets on fire what an incendiary one reaches.</summary>
static class BlastEffects
{
	/// <summary>How the explosion effects' names end for a surface material, by the game's letter for it (gamematerial).</summary>
	static string GetGroundName( char material ) => material switch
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

	static SceneTraceResult TraceGround( Scene scene, Vector3 position ) =>
		scene.Trace.Ray( position + Vector3.Up * 8, position + Vector3.Down * 48 )
			.WithoutTags( TraceTags.NonGround ).Run();

	/// <summary>The particle system for an explosion on the ground at a point or just under it.</summary>
	/// <param name="explosionType">
	/// The part of the effect's name after "vietnam_explosion_", such as handgrenade, without the material. Some have the same effect on
	/// every ground.
	/// </param>
	internal static string FindParticle( Scene scene, string mount, string explosionType, Vector3 position )
	{
		var name = $"vietnam_explosion_{explosionType}";
		var ground = TraceGround( scene, position );
		var material = ground.Hit && Sandbox.Mounting.Directory.Get( mount ) is SourceGameMount source
			? source.SurfaceGameMaterial( ground.Surface )
			: '\0';
		var onGround = $"{name}_{GetGroundName( material )}";
		if ( MountedEffects.Exists( onGround, mount ) ) return onGround;
		return MountedEffects.Exists( $"{name}_default", mount ) ? $"{name}_default" : name;
	}

	/// <summary>
	/// Which way an explosion faces, by the game's explosion manifest. Those of hand grenades, mortars, artillery, phosphorus and napalm
	/// stand upright. The others (rockets, launcher grenades, M34, XM202) have their x axis along the normal of what they hit.
	/// </summary>
	/// <param name="explosionType">As in <see cref="FindParticle"/>. "napamstrike" is the game's own spelling.</param>
	/// <param name="surfaceNormal">Of what was hit, or null for the ground's. Up if there is no ground.</param>
	internal static Rotation GetRotation( Scene scene, string explosionType, Vector3 position, Vector3? surfaceNormal = null )
	{
		if ( explosionType is "handgrenade" or "mortarshell" or "artillery" or "phosphorus" or "napamstrike_main" )
			return Rotation.Identity;
		var normal = surfaceNormal ?? (TraceGround( scene, position ) is { Hit: true } ground ? ground.Normal : Vector3.Up);
		// Straight up or down has a yaw of 0, as in Source's VectorAngles.
		var horizontalLength = normal.WithZ( 0 ).Length;
		var yaw = horizontalLength < 0.0001f ? 0 : MathF.Atan2( normal.y, normal.x ).RadianToDegree();
		var pitch = MathF.Atan2( -normal.z, horizontalLength ).RadianToDegree();
		return Rotation.From( pitch, yaw, 0 );
	}

	/// <summary>Sets on fire the characters and props around an explosion, unless something shields them. Runs on the host.</summary>
	internal static void IgniteInRadius( Scene scene, Vector3 origin, float radius, GameObject attacker, GameObject weapon )
	{
		if ( radius <= 0 ) return;
		var checkedVictims = new HashSet<GameObject>();
		foreach ( var found in scene.FindInPhysics( new Sphere( origin, radius ) ) )
		{
			if ( found.GetComponentInParent<Component.IDamageable>() is not Component victim
				|| !checkedVictims.Add( victim.GameObject ) ) continue;
			var lineOfSight = scene.Trace.Ray( origin + Vector3.Up * 8, victim.GameObject.GetBounds().Center )
				.WithoutTags( TraceTags.NonTarget ).Run();
			if ( lineOfSight.Hit
				&& lineOfSight.GameObject?.GetComponentInParent<Component.IDamageable>() != (Component.IDamageable)victim ) continue;
			Burning.Ignite( victim.GameObject, attacker, weapon );
		}
	}
}
