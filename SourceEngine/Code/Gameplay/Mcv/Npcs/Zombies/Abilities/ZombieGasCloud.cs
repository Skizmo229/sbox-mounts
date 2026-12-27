using System;

namespace Source1.Mcv;

/// <summary>
/// A cloud of gas from a <see cref="ZombieGas"/>. Gives <see cref="ZombiePoison"/> to everyone in it, except zombies and those who wear a
/// gas mask.
/// </summary>
[Hide]
public sealed class ZombieGasCloud : Component
{
	[Property] public string MountName { get; set; }
	/// <summary>In inches.</summary>
	[Property] public float Radius { get; set; }
	/// <summary>In seconds.</summary>
	[Property] public float Lifetime { get; set; }
	/// <summary>The zombie that let out the gas.</summary>
	[Property] public GameObject Attacker { get; set; }
	TimeSince _sinceSpawn;
	TimeUntil _nextPoisoning = 0.5f;
	GameObject _effect;

	/// <summary>Host only.</summary>
	internal static void Spawn( GameObject attacker, string mount, Vector3 position, float radius, float lifetime )
	{
		var go = new GameObject( false, "Zombie gas" );
		go.Tags.Add( "removable" );
		go.WorldPosition = position;
		var cloud = go.AddComponent<ZombieGasCloud>();
		cloud.MountName = mount;
		cloud.Radius = radius;
		cloud.Lifetime = lifetime;
		cloud.Attacker = attacker;
		go.Enabled = true;
		go.NetworkSpawn();
	}

	protected override void OnStart()
	{
		_sinceSpawn = 0;
		if ( !Application.IsDedicatedServer ) _effect = MountedEffects.Attach( "zombies_fat_fart_cloud", GameObject, MountName );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( _sinceSpawn > Lifetime )
		{
			GameObject.Destroy();
			return;
		}
		if ( _nextPoisoning > 0 ) return;
		_nextPoisoning = 0.5f;
		foreach ( var person in Scene.FindInPhysics( new Sphere( WorldPosition, Radius ) )
			.Select( Characters.FindOwner ).Where( person => person.IsValid() ).Distinct().ToArray() )
			if ( !person.GetComponent<Zombie>().IsValid() && !GasMask.IsWearing( person ) ) ZombiePoison.Apply( person, Attacker );
	}

	protected override void OnDestroy() => NpcEffects.DetachAndFade( _effect, 4 );
}
