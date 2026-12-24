using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// One of the game's three fish, alive. <see cref="FishSwim"/> swims it around in any water. MCV has a living fish of its own (its class
/// CFish, in the pool of the hospital map): one hit kills it, it swims off from gunfire and footsteps, and once dead it rolls over and
/// floats. This fish does the same. How it thrashes around and dies on land is ours, because the game's fish never leaves its pool.
/// </summary>
[Title( "MCV Fish" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class Fish : CreatureNpc, Component.INetworkSpawn
{
	/// <summary>Models of different sizes, one of which is picked when the fish spawns. Empty keeps the prefab's model.</summary>
	[Property] public List<string> Bodies { get; set; } = [];
	/// <summary>How fast the fish swims around, in inches a second.</summary>
	[Property, ClientEditable, Range( 5, 100 )] public float Speed { get; set; } = 20;
	/// <summary>How fast the fish flees, in inches a second.</summary>
	[Property, ClientEditable, Range( 20, 300 )] public float PanicSpeed { get; set; } = 80;
	/// <summary>How far from the place where it was put the fish swims, in inches.</summary>
	[Property, ClientEditable, Range( 32, 2048 )] public float Roam { get; set; } = 256;
	/// <summary>Seconds that the fish lives out of the water.</summary>
	[Property, ClientEditable, Range( 1, 120 )] public float Breath { get; set; } = 18;
	/// <summary>How far away a shot still scares the fish, in inches.</summary>
	[Property] public float HearingRange { get; set; } = 500;

	/// <summary>Which of the model's colors the fish has. Below 0, a color is picked when the fish spawns.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int Coat { get; set; } = -1;

	/// <summary>The model that the skin and the frame were last set for.</summary>
	Model _fitted;

	/// <summary>The box that the fish fills, from its middle and along its own axes. A guess until the model has loaded.</summary>
	internal BBox Frame { get; private set; } = new( new Vector3( -7, -1.5f, -2 ), new Vector3( 5, 1.5f, 3.5f ) );

	public override string Faction => "Animal";
	// A fish is nobody's enemy, like the other animals.
	protected override void SetupRelationships() { }
	protected override GameObject SelectCombatTarget() => null;
	protected override void PlayAlertSound( GameObject target ) { }

	private protected override (string Idle, string Walk, string Run) LocomotionClips( ModelSequences sequences ) =>
		("idle", "swim", "runaway");

	void INetworkSpawn.OnNetworkSpawn( Connection owner ) => Choose();

	protected override void OnStart()
	{
		Choose();
		base.OnStart();
	}

	/// <summary>
	/// Picks the color and the size, if they aren't picked yet. A fish that comes with a map is asked before all of its parts
	/// are there, and again when it starts.
	/// </summary>
	void Choose()
	{
		if ( !Networking.IsHost ) return;
		// The game's maps use the colors orange, yellow, red and brown (0 to 3). Its models also have a blue one (4), which no
		// map uses: one fish in twenty gets it.
		if ( Coat < 0 ) Coat = Game.Random.Int( 0, 19 ) == 0 ? 4 : Game.Random.Int( 0, 3 );
		if ( Bodies.Count == 0 || Renderer?.GetComponent<MountedModel>( true ) is not { SpawnModel: null } mounted ) return;
		// A copy of the fish, or the fish after a saved game is loaded, then has only this model to pick from.
		Bodies = [Game.Random.FromList( Bodies )];
		mounted.SpawnModel = Bodies[0];
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsValid || Coat < 0 || !Renderer.IsValid() || Renderer.Model is not { IsError: false } body || _fitted == body ) return;
		_fitted = body;
		if ( body.MaterialGroupCount > 1 ) Renderer.MaterialGroup = body.GetMaterialGroupName( Coat % body.MaterialGroupCount );
		// The box is at least three inches thick, more than the fish looks: the physics engine loses contact with things as thin as a coin.
		var bounds = body.Bounds;
		Frame = new( bounds.Mins.WithY( MathF.Min( bounds.Mins.y, -1.5f ) ), bounds.Maxs.WithY( MathF.Max( bounds.Maxs.y, 1.5f ) ) );
		if ( GetComponentInChildren<BoxCollider>( true ) is not { } box ) return;
		box.Center = Frame.Center;
		box.Scale = Frame.Size;
	}

	/// <summary>Plays the swimming clips faster the faster the fish goes, so that the tail beats faster.</summary>
	private protected override void PlayLocomotion( AnimationPlayer player, SourceModelSequenceData sequence, string clip, Vector3 velocity,
		float rate )
	{
		var speed = velocity.Length;
		rate = clip switch
		{
			"swim" => Math.Clamp( speed / 18, 0.6f, 2 ),
			"runaway" => Math.Clamp( speed / 70, 0.7f, 1.8f ),
			_ => 1
		};
		base.PlayLocomotion( player, sequence, clip, velocity, rate );
	}

	/// <summary>
	/// Leaves a body that looks just like the fish, to float up or to lie where it fell. The fish's model has no ragdoll.
	/// </summary>
	protected override GameObject CreateRagdoll()
	{
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } ) return base.CreateRagdoll();
		var corpse = Animal.Corpse( Renderer, GameObject.Name, Renderer.WorldTransform, Frame );
		corpse.Tags.Add( SourceGameMount.LooseDebrisTag );
		corpse.AddComponent<DeadFish>();
		var velocity = GetComponent<Rigidbody>( true ) is { MotionEnabled: true } body ? body.Velocity : Animation.MoveVelocity;
		corpse.Enabled = true;
		if ( corpse.GetComponent<Rigidbody>() is { } loose ) loose.Velocity = velocity;
		corpse.NetworkSpawn( true, null );
		return corpse;
	}
}

/// <summary>
/// Tells how deep a point is in any kind of water: that of a mounted map, the engine's own, or a volume tagged
/// "water" as in the Sandbox game's maps.
/// </summary>
static class FishWater
{
	/// <summary>
	/// How far a point is under the surface with its waves, in inches, or null if the point isn't in water. Infinite very deep down.
	/// </summary>
	internal static float? Depth( Scene scene, Vector3 point )
	{
		if ( WaterBody.Find( scene, point ) is not { } body || !body.IsValid() )
			return SourceWaterMap.ExplosionDepth( scene, point, includeSlime: true );
		var below = body.ToSurface( point );
		var depth = body.SampleHeight( below ) - below.z;
		return depth > 0 ? depth : null;
	}

	/// <summary>Whether a point is in water.</summary>
	internal static bool Contains( Scene scene, Vector3 point ) =>
		WaterBody.Find( scene, point ).IsValid()
			? Depth( scene, point ).HasValue
			: SourceWaterMap.IsUnderwater( scene, point )
				|| scene.Trace.Ray( point, point + Vector3.Up * 0.1f ).WithTag( "water" ).HitTriggersOnly().Run().StartedSolid;
}
