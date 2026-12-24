using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// One of the game's three fish, alive. MCV has a living fish of its own (CFish, in the hospital's pool): one hit kills it, it swims
/// off from gunfire and footsteps, and dead it rolls over and floats. <see cref="FishSwim"/> does the same here in any water. How it
/// thrashes about and dies on land is ours: the game's never leaves its pool.
/// </summary>
[Title( "MCV Fish" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class Fish : CreatureNpc, Component.INetworkSpawn
{
	/// <summary>The sizes one is picked from. Empty keeps the prefab's.</summary>
	[Property] public List<string> Bodies { get; set; } = [];
	/// <summary>How fast it swims about, and how fast it flees.</summary>
	[Property, ClientEditable, Range( 5, 100 )] public float Speed { get; set; } = 20;
	[Property, ClientEditable, Range( 20, 300 )] public float PanicSpeed { get; set; } = 80;
	/// <summary>How far from where it was put it swims.</summary>
	[Property, ClientEditable, Range( 32, 2048 )] public float Roam { get; set; } = 256;
	/// <summary>How many seconds it lives out of the water.</summary>
	[Property, ClientEditable, Range( 1, 120 )] public float Breath { get; set; } = 18;
	/// <summary>How far off a shot still frightens it.</summary>
	[Property] public float HearingRange { get; set; } = 500;

	/// <summary>Which of its model's colours it has. Below 0 it picks one when it comes.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int Coat { get; set; } = -1;

	Model _fitted;

	/// <summary>The space it fills, about its middle and along its own axes.</summary>
	internal BBox Frame { get; private set; } = new( new Vector3( -7, -1.5f, -2 ), new Vector3( 5, 1.5f, 3.5f ) );

	public override string Faction => "Animal";
	// It's nobody's enemy, as the other animals are.
	protected override void SetupRelationships() { }
	protected override GameObject SelectCombatTarget() => null;
	protected override void PlayAlertSound( GameObject target ) { }

	private protected override (string Idle, string Walk, string Run) LocomotionClips( ModelSequences sequences ) => ("idle", "swim", "runaway");

	void INetworkSpawn.OnNetworkSpawn( Connection owner ) => Choose();

	protected override void OnStart()
	{
		Choose();
		base.OnStart();
	}

	/// <summary>Whatever it hasn't picked yet. One that comes with a map is asked before it's all there, and again when it starts.</summary>
	void Choose()
	{
		if ( !Networking.IsHost ) return;
		// Orange, yellow, red and brown are the colours that the game's maps use. Its models have a blue one too, which no map does: a rare find.
		if ( Coat < 0 ) Coat = Game.Random.Int( 0, 19 ) == 0 ? 4 : Game.Random.Int( 0, 3 );
		if ( Bodies.Count == 0 || Renderer?.GetComponent<MountedModel>( true ) is not { SpawnModel: null } mounted ) return;
		// A copy of it, or it after a saved game, has only this one to pick from.
		Bodies = [Game.Random.FromList( Bodies )];
		mounted.SpawnModel = Bodies[0];
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsValid || Coat < 0 || !Renderer.IsValid() || Renderer.Model is not { IsError: false } body || _fitted == body ) return;
		_fitted = body;
		if ( body.MaterialGroupCount > 1 ) Renderer.MaterialGroup = body.GetMaterialGroupName( Coat % body.MaterialGroupCount );
		// A little thicker than it looks: physics loses hold of a thing as thin as a coin.
		var bounds = body.Bounds;
		Frame = new( bounds.Mins.WithY( MathF.Min( bounds.Mins.y, -1.5f ) ), bounds.Maxs.WithY( MathF.Max( bounds.Maxs.y, 1.5f ) ) );
		if ( GetComponentInChildren<BoxCollider>( true ) is not { } box ) return;
		box.Center = Frame.Center;
		box.Scale = Frame.Size;
	}

	/// <summary>Its tail beats faster the faster it goes.</summary>
	private protected override void PlayLocomotion( AnimationPlayer player, SourceModelSequenceData sequence, string clip, Vector3 velocity, float rate )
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

	/// <summary>Its model has no ragdoll. It leaves itself behind just as it is, to float up or to lie where it fell.</summary>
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

/// <summary>A dead fish. In water it rises, rolling over as it does, and bobs belly up at the surface, as the game's does; on land it just lies there.</summary>
[Hide]
public sealed class DeadFish : Component
{
	// How fast it rises, how deep its middle floats, and how fast it turns over.
	const float RiseSpeed = 14, Afloat = 1.2f, RollSpeed = 1.6f;

	Rigidbody _body;
	float _side, _phase;
	Vector3 _drift;
	bool _wet;

	protected override void OnStart()
	{
		_body = GetComponent<Rigidbody>();
		_side = Game.Random.Int( 0, 1 ) == 0 ? 1 : -1;
		_phase = Game.Random.Float( 0, 10 );
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || !_body.IsValid() || !_body.MotionEnabled ) return;
		var depth = FishWater.Depth( Scene, WorldPosition );
		if ( _wet != depth.HasValue )
		{
			_wet = depth.HasValue;
			_drift = _body.Velocity;
			// It floats the same in every kind of water. Some lift things by themselves, which something this heavy hardly feels.
			_body.Gravity = !_wet;
			_body.MassOverride = _wet ? 100 : 0;
		}
		if ( depth is not { } below ) return;

		_drift *= Math.Max( 1 - 2.5f * Time.Delta, 0 );
		var bob = MathF.Sin( Time.Now * 1.4f + _phase ) * 0.4f;
		_body.Velocity = _drift + Vector3.Up * Math.Clamp( (below - Afloat + bob) * 2, -RiseSpeed, RiseSpeed );

		var up = WorldRotation.Up;
		var turn = up.Cross( Vector3.Down ) + WorldRotation.Forward.Cross( WorldRotation.Forward.WithZ( 0 ).Normal );
		// Straight up, it could go over either way.
		if ( up.z > 0.95f ) turn += WorldRotation.Forward * _side;
		_body.AngularVelocity = turn * RollSpeed;
	}
}

/// <summary>Finds out about any kind of water: a mounted map's, the engine's own, or a volume tagged "water" as the Sandbox game's maps have.</summary>
static class FishWater
{
	/// <summary>How far under the surface a point is, waves and all, or null out of the water. Very deep down it's infinite.</summary>
	internal static float? Depth( Scene scene, Vector3 point )
	{
		if ( WaterBody.Find( scene, point ) is not { } body || !body.IsValid() ) return SourceWaterMap.ExplosionDepth( scene, point, includeSlime: true );
		var below = body.ToSurface( point );
		var depth = body.SampleHeight( below ) - below.z;
		return depth > 0 ? depth : null;
	}

	internal static bool Contains( Scene scene, Vector3 point ) => WaterBody.Find( scene, point ).IsValid() ? Depth( scene, point ).HasValue
		: SourceWaterMap.IsUnderwater( scene, point ) || scene.Trace.Ray( point, point + Vector3.Up * 0.1f ).WithTag( "water" ).HitTriggersOnly().Run().StartedSolid;
}
