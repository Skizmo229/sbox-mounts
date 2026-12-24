using System;

namespace Source1.Mcv;

/// <summary>
/// A cloud of gas from a fat zombie. It poisons everyone in it who isn't a zombie and has no gas mask on (<see cref="ZombiePoison"/>).
/// </summary>
[Hide]
public sealed class ZombieCloud : Component
{
	[Property] public string MountName { get; set; }
	/// <summary>In inches.</summary>
	[Property] public float Radius { get; set; }
	/// <summary>In seconds.</summary>
	[Property] public float Lifetime { get; set; }
	/// <summary>The zombie that let out the gas, which counts as the attacker.</summary>
	[Property] public GameObject Source { get; set; }
	TimeSince _age;
	TimeUntil _nextBreath = 0.5f;
	GameObject _smoke;

	/// <summary>Puts a cloud into the world, for everyone. Runs on the host.</summary>
	internal static void Release( GameObject source, string mount, Vector3 position, float radius, float lifetime )
	{
		var go = new GameObject( false, "Zombie gas" );
		go.Tags.Add( "removable" );
		go.WorldPosition = position;
		var cloud = go.AddComponent<ZombieCloud>();
		cloud.MountName = mount;
		cloud.Radius = radius;
		cloud.Lifetime = lifetime;
		cloud.Source = source;
		go.Enabled = true;
		go.NetworkSpawn();
	}

	protected override void OnStart()
	{
		_age = 0;
		if ( !Application.IsDedicatedServer ) _smoke = MountedEffects.Attach( "zombies_fat_fart_cloud", GameObject, MountName );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( _age > Lifetime )
		{
			GameObject.Destroy();
			return;
		}
		if ( _nextBreath > 0 ) return;
		_nextBreath = 0.5f;
		foreach ( var person in Scene.FindInPhysics( new Sphere( WorldPosition, Radius ) )
			.Select( Characters.Of ).Where( person => person.IsValid() ).Distinct().ToArray() )
			if ( !person.GetComponent<Zombie>().IsValid() && !GasMask.Wears( person ) ) ZombiePoison.Give( person, Source );
	}

	protected override void OnDestroy() => ZombieEffects.Linger( _smoke, 4 );
}
