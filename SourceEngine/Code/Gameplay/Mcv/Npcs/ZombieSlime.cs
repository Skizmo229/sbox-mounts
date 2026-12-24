using System;

namespace Source1.Mcv;

/// <summary>A pool of slime. It bursts under whoever steps in it, and dries up after a while.</summary>
[Hide]
public sealed class ZombieSlime : Component
{
	/// <summary>What the names of the pool's particle effects start with.</summary>
	const string Effect = "vietnam_zombies_fat_orange_idle_droppedAO_";
	[Property] public string MountName { get; set; }
	[Property] public float Damage { get; set; }
	/// <summary>Seconds until the pool dries up.</summary>
	[Property] public float Lifetime { get; set; }
	/// <summary>The zombie that left the pool, which counts as the attacker.</summary>
	[Property] public GameObject Source { get; set; }
	/// <summary>A random number that picks one of the model's shapes.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int Shape { get; set; }
	SkinnedModelRenderer _renderer;
	/// <summary>The model whose shape was last set.</summary>
	Model _shaped;
	GameObject _bubbles;
	TimeSince _age;

	/// <summary>Puts a pool on the ground, for everyone. Runs on the host.</summary>
	/// <param name="normal">The direction that the ground faces.</param>
	internal static void Drop( GameObject source, string mount, Vector3 position, Vector3 normal, float damage, float lifetime )
	{
		var go = new GameObject( false, "Zombie slime" );
		go.Tags.Add( "removable" );
		go.WorldPosition = position;
		go.WorldRotation = Rotation.FromToRotation( Vector3.Up, normal ) * Rotation.FromYaw( Game.Random.Float( 0, 360 ) );
		var slime = go.AddComponent<ZombieSlime>();
		slime.MountName = mount;
		slime.Damage = damage;
		slime.Lifetime = lifetime;
		slime.Source = source;
		slime.Shape = Game.Random.Int( 0, 1000 );
		go.Enabled = true;
		go.NetworkSpawn();
		ZombieEffects.Burst( mount, Effect + "splash", position, Rotation.LookAt( normal ), "Vietnam_Zombie_OrangeBloat.GooSplash" );
	}

	protected override void OnStart()
	{
		_age = 0;
		var visual = new GameObject( GameObject, false, "Visual" ) { NetworkMode = NetworkMode.Never };
		_renderer = visual.AddComponent<SkinnedModelRenderer>();
		_renderer.UseAnimGraph = false;
		var loader = visual.AddComponent<MountedModel>();
		loader.MountName = MountName;
		loader.ModelPath = "models/zombies/toxic_slime.mdl";
		loader.Renderer = _renderer;
		visual.Enabled = true;
		if ( !Application.IsDedicatedServer ) _bubbles = MountedEffects.Attach( Effect + "small", GameObject, MountName );
	}

	protected override void OnUpdate()
	{
		if ( !_renderer.IsValid() || _renderer.Model is not { IsError: false } model || model == _shaped ) return;
		_shaped = model;
		if ( model.Parts.Get( "body" ) is { } shapes ) _renderer.SetBodyGroup( "body", Shape % shapes.Choices.Count );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( _age > Lifetime )
		{
			End( "decay", null );
			return;
		}
		// A new pool doesn't burst right away.
		if ( _age < 0.5f ) return;
		var box = new BBox( WorldPosition + new Vector3( -20, -20, -4 ), WorldPosition + new Vector3( 20, 20, 12 ) );
		foreach ( var thing in Scene.FindInPhysics( box ) )
		{
			var victim = Characters.Of( thing );
			if ( !victim.IsValid() || victim.GetComponent<Zombie>().IsValid()
				|| Npcs.HealthOf( victim ) is not { Health: > 0 } health ) continue;
			var harm = new DamageInfo( Damage, Source.IsValid() ? Source : GameObject, GameObject )
			{
				Position = victim.WorldPosition,
				Origin = WorldPosition
			};
			harm.Tags.Add( "acid" );
			health.OnDamage( harm );
			End( "explode", "Vietnam_Zombie_OrangeBloat.GooExplode" );
			return;
		}
	}

	/// <summary>Removes the pool with an effect and a sound.</summary>
	void End( string effect, string sound )
	{
		ZombieEffects.Burst( MountName, Effect + effect, WorldPosition, WorldRotation, sound );
		GameObject.Destroy();
	}

	protected override void OnDestroy() => ZombieEffects.Linger( _bubbles, 2 );
}
