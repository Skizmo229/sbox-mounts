namespace Source1.Mcv;

/// <summary>What surfaces do to bullets, by the character that the game's surface files give a surface's material.</summary>
static class BulletSurfaces
{
	/// <summary>How a surface deflects bullets.</summary>
	/// <param name="Chance">In percent.</param>
	/// <param name="MaxSteepness">Sine of the largest angle between bullet and surface.</param>
	/// <param name="Sound">The game's sound for it.</param>
	internal readonly record struct Ricochet( int Chance, float MaxSteepness, string Sound );

	/// <summary>The largest <see cref="Ricochet.MaxSteepness"/> of any surface: 8.6 degrees, for metal.</summary>
	internal const float MaxSteepness = 0.15f;

	/// <summary>For anything that is hit under water.</summary>
	internal static Ricochet WaterRicochet => new( 5, 0.12f, "Bullet.RicochetWater" );

	internal static Ricochet GetRicochet( char? surface ) => surface switch
	{
		'M' => new( 25, MaxSteepness, "Bullet.RicochetMetal" ),
		'C' => new( 10, 0.12f, "Bullet.RicochetConcrete" ),
		'D' => new( 5, 0.08f, "Bullet.RicochetDirt" ),
		'J' => new( 2, 0.05f, "Bullet.RicochetGrass" ),
		_ => new( 0, 0, null )
	};

	/// <summary>The material that weapon scripts have penetration values for.</summary>
	internal static WeaponScriptData.Materials GetPenetrationMaterial( char surface ) => surface switch
	{
		'M' => WeaponScriptData.Materials.Metal,
		'Y' or 'L' => WeaponScriptData.Materials.Glass,
		'C' or 'R' or (char)2 or (char)3 => WeaponScriptData.Materials.Concrete,
		'W' or 'T' or (char)13 => WeaponScriptData.Materials.Wood,
		_ => WeaponScriptData.Materials.Other
	};
}
