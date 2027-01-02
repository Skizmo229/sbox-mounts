using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A living fish. <see cref="FishMovement"/> moves it. It does what the game's class CFish does (in the pool of the hospital map): one hit
/// kills it, it flees from gunfire and footsteps, and once dead it rolls over and floats (<see cref="DeadFish"/>). The game's fish never
/// leaves its pool, so what it does on land is made for this mount.
/// </summary>
[Title( "MCV Fish" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class Fish : CreatureNpc, Component.INetworkSpawn
{
	/// <summary>
	/// Half the least width of the collision box, in inches. The physics engine loses contact with things as thin as a coin.
	/// </summary>
	const float MinHalfWidth = 1.5f;

	/// <summary>
	/// The engine's own property, with a slider in the Sandbox game's menu. Without limits, the menu shows a bare number there. More health
	/// than the fish began with counts as full health.
	/// </summary>
	[Property, Title( "Health" ), Range( 1, 100 ), Step( 1 ), ClientEditable]
	public new float Health
	{
		get => base.Health;
		set
		{
			base.Health = value;
			if ( Networking.IsHost && value > MaxHealth ) MaxHealth = value;
		}
	}

	/// <summary>Models of different sizes, one of which is picked when the fish spawns. Empty keeps the prefab's model.</summary>
	[Property] public List<string> ModelChoices { get; set; } = [];
	/// <summary>In inches per second.</summary>
	[Property, ClientEditable, Range( 5, 100 )] public float SwimSpeed { get; set; } = 20;
	/// <summary>Speed of a fleeing fish, in inches per second.</summary>
	[Property, ClientEditable, Range( 20, 300 )] public float PanicSpeed { get; set; } = 80;
	/// <summary>How far from its home the fish swims, in inches.</summary>
	[Property, ClientEditable, Range( 32, 2048 )] public float WanderRadius { get; set; } = 256;
	/// <summary>Seconds that the fish lives out of the water.</summary>
	[Property, ClientEditable, Range( 1, 120 )] public float LandSurvivalTime { get; set; } = 18;
	/// <summary>How far away a shot still scares the fish, in inches.</summary>
	[Property] public float HearingRange { get; set; } = 500;

	/// <summary>The model's skin, which is the fish's color. Below 0, one is picked when the fish spawns.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int Skin { get; set; } = -1;

	/// <summary>The model that the skin and the box were last set for.</summary>
	Model _fittedModel;

	/// <summary>The fish's box in its own space. An estimate until the model has loaded.</summary>
	internal BBox BodyBounds { get; private set; } = new( new Vector3( -7, -1.5f, -2 ), new Vector3( 5, 1.5f, 3.5f ) );

	public override string Faction => "Animal";
	// Nobody's enemy, like the other animals.
	protected override void SetupRelationships() { }
	protected override GameObject SelectCombatTarget() => null;
	protected override void PlayAlertSound( GameObject target ) { }

	private protected override (string Idle, string Walk, string Run) LocomotionClips( ModelSequences sequences ) =>
		("idle", "swim", "runaway");

	void INetworkSpawn.OnNetworkSpawn( Connection owner ) => PickAppearance();

	protected override void OnStart()
	{
		PickAppearance();
		base.OnStart();
	}

	/// <summary>
	/// Picks the color and the size, unless they are set. For a fish that comes with a map this runs before its renderer is there, and
	/// again in <see cref="OnStart"/>.
	/// </summary>
	void PickAppearance()
	{
		if ( !Networking.IsHost ) return;
		// The game's maps use orange, yellow, red and brown (0 to 3). The models also have a blue skin (4) that no map uses.
		if ( Skin < 0 ) Skin = Game.Random.Int( 0, 19 ) == 0 ? 4 : Game.Random.Int( 0, 3 );
		if ( ModelChoices.Count == 0 || Renderer?.GetComponent<MountedModel>( true ) is not { SpawnModel: null } mounted ) return;
		// A copy of the fish, or the fish of a loaded game, then keeps this model.
		ModelChoices = [Game.Random.FromList( ModelChoices )];
		mounted.SpawnModel = ModelChoices[0];
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsValid || Skin < 0 || !Renderer.IsValid() || Renderer.Model is not { IsError: false } body || _fittedModel == body ) return;
		_fittedModel = body;
		if ( body.MaterialGroupCount > 1 ) Renderer.MaterialGroup = body.GetMaterialGroupName( Skin % body.MaterialGroupCount );
		var bounds = body.Bounds;
		BodyBounds = new( bounds.Mins.WithY( MathF.Min( bounds.Mins.y, -MinHalfWidth ) ),
			bounds.Maxs.WithY( MathF.Max( bounds.Maxs.y, MinHalfWidth ) ) );
		if ( GetComponentInChildren<BoxCollider>( true ) is not { } box ) return;
		box.Center = BodyBounds.Center;
		box.Scale = BodyBounds.Size;
	}

	/// <summary>The tail beats faster the faster the fish swims.</summary>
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

	/// <summary>The fish's model has no ragdoll, so its body is a stiff copy.</summary>
	protected override GameObject CreateRagdoll()
	{
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } ) return base.CreateRagdoll();
		var corpse = NpcCorpse.CreateStiff( Renderer, GameObject.Name, Renderer.WorldTransform, BodyBounds );
		corpse.Tags.Add( SourceGameMount.WorldCollisionOnlyTag );
		corpse.AddComponent<DeadFish>();
		var velocity = GetComponent<Rigidbody>( true ) is { MotionEnabled: true } body ? body.Velocity : Animation.MoveVelocity;
		corpse.Enabled = true;
		if ( corpse.GetComponent<Rigidbody>() is { } loose ) loose.Velocity = velocity;
		corpse.NetworkSpawn( true, null );
		return corpse;
	}
}
