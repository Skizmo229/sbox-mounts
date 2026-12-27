namespace Source1;

// Casings and splashes that a mount can have of its own.
static partial class WeaponEffects
{
	/// <summary>Ejects a casing as <see cref="EjectBrass"/> does, but with the bounce sound of the weapon's script.</summary>
	/// <param name="forward">The way it flies.</param>
	/// <param name="bounceSound">A sound script, or null for the usual one.</param>
	internal static GameObject EjectScriptedBrass( string model, Vector3 position, Vector3 forward, Rotation rotation,
		string mount, string bounceSound )
	{
		var velocity = forward * Game.Random.Float( 150, 200 )
			+ new Vector3( Game.Random.Float( -64, 64 ), Game.Random.Float( -64, 64 ), Game.Random.Float( 0, 64 ) );
		var spin = new Angles( Game.Random.Float( -1024, 1024 ), Game.Random.Float( -1024, 1024 ), Game.Random.Float( -1024, 1024 ) );
		return SpawnShell( model, position, rotation, velocity, spin, mount, Game.Random.Float( 1, 2 ),
			bounceSound ?? (model == Shells[2] ? "Bounce.ShotgunShell" : "Bounce.Shell") );
	}

	/// <summary>Plays the mount's own splash (<see cref="SourceGameMount.GetWaterParticle"/>). False if it has none.</summary>
	internal static bool TrySpawnWaterParticle( Vector3 position, string mount, WaterImpact.Sizes size ) =>
		Sandbox.Mounting.Directory.Get( mount ) is SourceGameMount source && source.GetWaterParticle( size ) is { } particle
			&& MountedEffects.Spawn( particle, new Transform( position ), mount ).IsValid();
}

public sealed partial class WaterImpact
{
	/// <summary>
	/// A ripple is for something that enters the water softly, a small splash for a blade, and a large one for a bullet or anything heavy.
	/// </summary>
	public enum Sizes { Ripple, Small, Large }
}
