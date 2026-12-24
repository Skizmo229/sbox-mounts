namespace Source1;

// Casings and water effects that a mount can have of its own.
static partial class WeaponEffects
{
	/// <summary>Ejects a casing as <see cref="EjectBrass"/> does, with the sound of its bounce from the weapon's script.</summary>
	/// <param name="model">The casing's model.</param>
	/// <param name="position">Where it leaves the weapon.</param>
	/// <param name="forward">The way it flies.</param>
	/// <param name="facing">How it is turned.</param>
	/// <param name="mount">The mount that has the model.</param>
	/// <param name="bounce">The sound script of its bounce, or null for the usual one.</param>
	internal static GameObject EjectScripted( string model, Vector3 position, Vector3 forward, Rotation facing,
		string mount, string bounce )
	{
		var velocity = forward * Game.Random.Float( 150, 200 )
			+ new Vector3( Game.Random.Float( -64, 64 ), Game.Random.Float( -64, 64 ), Game.Random.Float( 0, 64 ) );
		var spin = new Angles( Game.Random.Float( -1024, 1024 ), Game.Random.Float( -1024, 1024 ), Game.Random.Float( -1024, 1024 ) );
		return SpawnShell( model, position, facing, velocity, spin, mount, Game.Random.Float( 1, 2 ),
			bounce ?? (model == Shells[2] ? "Bounce.ShotgunShell" : "Bounce.Shell") );
	}

	/// <summary>
	/// Plays the mount's own effect for water (<see cref="SourceGameMount.WaterParticle"/>). Returns false if it has none.
	/// </summary>
	internal static bool WaterParticle( Vector3 position, string mount, WaterImpact.Sizes size ) =>
		Sandbox.Mounting.Directory.Get( mount ) is SourceGameMount source && source.WaterParticle( size ) is { } particle
			&& MountedEffects.Spawn( particle, new Transform( position ), mount ).IsValid();
}

// Limits how many of a costly particle system play at once.
static partial class MountedEffects
{
	/// <summary>
	/// The prefab to play for a particle system. That is its cheaper replacement while as many of the system are playing as its
	/// <see cref="SourceParticleLimit"/> allows.
	/// </summary>
	static GameObject Affordable( string name, string mountName )
	{
		var prefab = Prefab( name, mountName );
		if ( !prefab.IsValid() || prefab.GetComponent<SourceParticleLimit>( true ) is not { } limit
			|| Game.ActiveScene is not { } scene ) return prefab;
		return scene.GetAllComponents<SourceParticleLimit>().Count( playing => playing.System == limit.System ) >= limit.Count
			? Prefab( limit.Replacement, mountName ) ?? prefab : prefab;
	}
}

public sealed partial class WaterImpact
{
	/// <summary>
	/// How large a splash is: a ripple for something that enters the water softly, small for a blade, and large for a bullet or anything
	/// heavy.
	/// </summary>
	public enum Sizes { Ripple, Small, Large }
}
