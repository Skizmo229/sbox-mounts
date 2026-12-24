namespace Source1;

static partial class WeaponEffects
{
	/// <summary>Ejects a casing as <see cref="EjectBrass"/> does, with the sound of its bounce named by the weapon's script.</summary>
	internal static GameObject EjectScripted( string model, Vector3 position, Vector3 forward, Rotation facing, string mount, string bounce )
	{
		var velocity = forward * Game.Random.Float( 150, 200 ) + new Vector3( Game.Random.Float( -64, 64 ), Game.Random.Float( -64, 64 ), Game.Random.Float( 0, 64 ) );
		var spin = new Angles( Game.Random.Float( -1024, 1024 ), Game.Random.Float( -1024, 1024 ), Game.Random.Float( -1024, 1024 ) );
		return SpawnShell( model, position, facing, velocity, spin, mount, Game.Random.Float( 1, 2 ), bounce ?? (model == Shells[2] ? "Bounce.ShotgunShell" : "Bounce.Shell") );
	}

	/// <summary>Plays the mount's own effect for water, if it has one.</summary>
	internal static bool WaterParticle( Vector3 position, string mount, WaterImpact.Sizes size ) =>
		Sandbox.Mounting.Directory.Get( mount ) is SourceGameMount source && source.WaterParticle( size ) is { } particle
			&& MountedEffects.Spawn( particle, new Transform( position ), mount ).IsValid();
}

static partial class MountedEffects
{
	/// <summary>The system to play now: its replacement while as many of it are playing as it allows.</summary>
	static GameObject Affordable( string name, string mountName )
	{
		var prefab = Prefab( name, mountName );
		if ( !prefab.IsValid() || prefab.GetComponent<SourceParticleLimit>( true ) is not { } limit || Game.ActiveScene is not { } scene ) return prefab;
		return scene.GetAllComponents<SourceParticleLimit>().Count( playing => playing.System == limit.System ) >= limit.Count
			? Prefab( limit.Replacement, mountName ) ?? prefab : prefab;
	}
}

public sealed partial class WaterImpact
{
	/// <summary>What entered the water: a ripple for something soft, small for a blade and large for a bullet or anything heavy.</summary>
	public enum Sizes { Ripple, Small, Large }
}
