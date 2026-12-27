using System;

namespace Source1.Mcv;

/// <summary>A pool of slime. It bursts under whoever steps in it, and dries up after a while.</summary>
[Hide]
public sealed class ZombieSlimePool : Component
{
	const string EffectPrefix = "vietnam_zombies_fat_orange_idle_droppedAO_";
	[Property] public string MountName { get; set; }
	[Property] public float Damage { get; set; }
	/// <summary>Seconds until the pool dries up.</summary>
	[Property] public float Lifetime { get; set; }
	/// <summary>The zombie that left the pool.</summary>
	[Property] public GameObject Attacker { get; set; }
	/// <summary>Picks one of the model's shapes. From 0 to 1000.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int ShapeSeed { get; set; }
	SkinnedModelRenderer _renderer;
	Model _shapeSetFor;
	GameObject _bubbleEffect;
	TimeSince _sinceSpawn;

	/// <summary>Host only.</summary>
	/// <param name="normal">Normal of the ground.</param>
	internal static void Spawn( GameObject attacker, string mount, Vector3 position, Vector3 normal, float damage, float lifetime )
	{
		var go = new GameObject( false, "Zombie slime" );
		go.Tags.Add( "removable" );
		go.WorldPosition = position;
		go.WorldRotation = Rotation.FromToRotation( Vector3.Up, normal ) * Rotation.FromYaw( Game.Random.Float( 0, 360 ) );
		var slime = go.AddComponent<ZombieSlimePool>();
		slime.MountName = mount;
		slime.Damage = damage;
		slime.Lifetime = lifetime;
		slime.Attacker = attacker;
		slime.ShapeSeed = Game.Random.Int( 0, 1000 );
		go.Enabled = true;
		go.NetworkSpawn();
		ZombieEffects.PlayEffect( mount, EffectPrefix + "splash", position, Rotation.LookAt( normal ),
			"Vietnam_Zombie_OrangeBloat.GooSplash" );
	}

	protected override void OnStart()
	{
		_sinceSpawn = 0;
		_renderer = AttachedModel.Create( GameObject, "Visual", MountName, "models/zombies/toxic_slime.mdl", isSaved: true );
		if ( !Application.IsDedicatedServer ) _bubbleEffect = MountedEffects.Attach( EffectPrefix + "small", GameObject, MountName );
	}

	protected override void OnUpdate()
	{
		if ( !_renderer.IsValid() || _renderer.Model is not { IsError: false } model || model == _shapeSetFor ) return;
		_shapeSetFor = model;
		if ( model.Parts.Get( "body" ) is { } shapes ) _renderer.SetBodyGroup( "body", ShapeSeed % shapes.Choices.Count );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( _sinceSpawn > Lifetime )
		{
			Remove( "decay", null );
			return;
		}
		// A new pool doesn't burst right away.
		if ( _sinceSpawn < 0.5f ) return;
		var box = new BBox( WorldPosition + new Vector3( -20, -20, -4 ), WorldPosition + new Vector3( 20, 20, 12 ) );
		foreach ( var thing in Scene.FindInPhysics( box ) )
		{
			var victim = Characters.FindOwner( thing );
			if ( !victim.IsValid() || victim.GetComponent<Zombie>().IsValid()
				|| Npcs.HealthOf( victim ) is not { Health: > 0 } health ) continue;
			var harm = new DamageInfo( Damage, Attacker.IsValid() ? Attacker : GameObject, GameObject )
			{
				Position = victim.WorldPosition,
				Origin = WorldPosition
			};
			harm.Tags.Add( "acid" );
			health.OnDamage( harm );
			Remove( "explode", "Vietnam_Zombie_OrangeBloat.GooExplode" );
			return;
		}
	}

	void Remove( string effect, string sound )
	{
		ZombieEffects.PlayEffect( MountName, EffectPrefix + effect, WorldPosition, WorldRotation, sound );
		GameObject.Destroy();
	}

	protected override void OnDestroy() => NpcEffects.DetachAndFade( _bubbleEffect, 2 );
}
