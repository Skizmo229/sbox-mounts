using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// One of the game's living animals: a chicken, a rooster, a water buffalo or a rat. It grazes and wanders around the place where it was
/// put, and runs from gunfire and from whoever hurts it (<see cref="AnimalInstinct"/>). Some kinds also keep away from people, or attack
/// whoever hurts them. The walk, run and idle are the model's own clips. The chicken and the rat are MCV's own class CChicken, which has a
/// rat mode. The rooster and the buffalo are only props in the game, so how they behave here is our choice. An animal that is
/// <see cref="CreatureNpc.Friendly"/> follows the player who uses it, as MCV's chickens do.
/// </summary>
[Title( "MCV Animal" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class Animal : CreatureNpc, Component.INetworkSpawn, IPassesWires
{
	/// <summary>The prefix of the animal's sounds, such as Vietnam_Creature_Chicken.</summary>
	[Property] public string Calls { get; set; }
	/// <summary>The clip to run with if the model marks none as ACT_RUN. The one to walk with is <see cref="CreatureNpc.Move"/>.</summary>
	[Property] public string Run { get; set; }
	/// <summary>Walking speed in inches a second. 0 takes the speed of the walk clip, so that the feet don't slide.</summary>
	[Property] public float WalkSpeed { get; set; }
	/// <summary>Running speed in inches a second. 0 takes the speed of the run clip, so that the feet don't slide.</summary>
	[Property] public float RunSpeed { get; set; }
	/// <summary>How near people may come before the animal moves off, in inches. 0 lets them walk right up to it.</summary>
	[Property] public float ShyDistance { get; set; } = 120;
	/// <summary>How far away a shot still scares the animal, in inches.</summary>
	[Property] public float HearingRange { get; set; } = 1500;
	/// <summary>Seconds that the animal goes on fleeing after the last shot it heard.</summary>
	[Property] public float PanicTime { get; set; } = 6;
	/// <summary>How far the animal wanders from the place where it was put, in inches.</summary>
	[Property] public float WanderRadius { get; set; } = 256;
	/// <summary>Whether the animal runs at whoever hurts it and rams them, instead of running away.</summary>
	[Property] public bool Charges { get; set; }
	/// <summary>Damage of a ram, if the animal charges.</summary>
	[Property] public float RamDamage { get; set; } = 30;
	/// <summary>Whether an explosion tears the animal apart, so that no body is left.</summary>
	[Property] public bool Bursts { get; set; }
	/// <summary>Whether the animal is small enough to run under a mine's tripwire without setting it off.</summary>
	[Property] public bool PassesWires { get; set; }

	/// <summary>
	/// A random number from 0 to 99 that picks one of the model's skins, chosen by the host when the animal spawns. -1 before that.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public int Coat { get; private set; } = -1;

	bool _burst;
	/// <summary>The models that the skin and the ragdoll were last set for.</summary>
	Model _coated, _fitted;

	public override string Faction => "Animal";
	// Animals are nobody's enemy and nobody's friend: soldiers and zombies ignore them, and they ignore everyone too.
	protected override void SetupRelationships() { }
	protected override GameObject SelectCombatTarget() => null;

	private protected override (string Idle, string Walk, string Run) LocomotionClips( ModelSequences sequences )
	{
		var walk = sequences.FindActivity( "ACT_WALK", Move );
		return (sequences.FindActivity( "ACT_IDLE", Idle ), walk, sequences.FindActivity( "ACT_RUN", Run ?? walk ));
	}

	void INetworkSpawn.OnNetworkSpawn( Connection owner ) => ChooseCoat();

	protected override void OnStart()
	{
		ChooseCoat();
		base.OnStart();
	}

	void ChooseCoat()
	{
		if ( !Networking.IsHost || Coat >= 0 ) return;
		Coat = Game.Random.Int( 0, 99 );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsValid || Health <= 0 || !Renderer.IsValid() || Renderer.Model is not { IsError: false } body ) return;
		// The animal's ragdoll component was made before the body's model had loaded. Without the model it
		// would leave a standing body on death.
		if ( _fitted != body && Renderer.GetComponent<ModelPhysics>( true ) is { } ragdoll )
		{
			_fitted = body;
			if ( ragdoll.Model != body && body.Physics?.Parts.Count > 0 ) ragdoll.Model = body;
		}
		if ( _coated == body || Coat < 0 ) return;
		_coated = body;
		if ( body.MaterialGroupCount > 1 ) Renderer.MaterialGroup = body.GetMaterialGroupName( Coat % body.MaterialGroupCount );
	}

	/// <summary>Plays one of the animal's calls on every machine, such as Idle or Panic, if the game has that sound for it.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal void Call( string line )
	{
		if ( Application.IsHeadless || string.IsNullOrEmpty( Calls )
			|| Sounds.Sound( $"{Calls}.{line}", MountContent.Of( GameObject ) ) is not { } sound ) return;
		// The animal's object is gone soon after its death, so that sound doesn't follow it.
		if ( line == "Death" ) Sound.Play( sound, WorldPosition + Vector3.Up * 16 );
		else GameObject.PlaySound( sound );
	}

	protected override void PlayAlertSound( GameObject target ) { }

	TimeUntil _nextPain;

	protected override void PlayPainSound( IDamageable.DamageEvent damage )
	{
		if ( _nextPain > 0 ) return;
		_nextPain = Game.Random.Float( 0.6f, 1.4f );
		Call( "Pain" );
	}

	protected override void OnDeath( IDamageable.DeathEvent death )
	{
		var tags = death.DamageInfo?.Tags;
		// MCV tears a chicken apart when it is hit by an explosion.
		_burst = Bursts && tags is not null && (tags.Contains( DamageTags.Explosion ) || tags.Contains( "blast" ));
		if ( _burst )
			ZombieEffects.Burst( MountContent.Of( GameObject ), "vietnam_impact_blood_gib_small",
				WorldPosition + Vector3.Up * 8, Rotation.Identity, "BaseCombatCharacter.CorpseGib" );
		Call( "Death" );
		base.OnDeath( death );
	}

	/// <summary>
	/// Leaves the animal's body behind, or nothing if an explosion tore it apart. The models of the rooster, the buffalo and the rat have
	/// no real ragdoll, so those fall over on their side in the pose they died in, rather than staying on their feet like a statue.
	/// </summary>
	protected override GameObject CreateRagdoll()
	{
		if ( _burst )
		{
			if ( Renderer.IsValid() ) Renderer.Enabled = false;
			return null;
		}
		// A real ragdoll has a physics body for each limb. The rooster's model has only one, and the buffalo's and the rat's have none.
		if ( !Renderer.IsValid() || Renderer.Model is not { } model || model.Physics?.Parts.Count > 1 ) return base.CreateRagdoll();
		return Fall( Renderer, GameObject.Name );
	}

	/// <summary>
	/// Leaves a body for a creature whose model has no real ragdoll: a stiff copy of the creature as it
	/// stands, laid on one of its sides at random.
	/// </summary>
	internal static GameObject Fall( SkinnedModelRenderer renderer, string name )
	{
		var model = renderer.Model;
		var bounds = BodyBox( renderer, model );
		var side = Game.Random.Int( 0, 1 ) == 0 ? 1 : -1;
		var standing = renderer.WorldRotation;
		var lying = standing * Rotation.FromRoll( 90 * side );
		// Height of the lowest corner of the box, from the creature's origin, when it is turned this way.
		float LowestCorner( Rotation rotation ) => Enumerable.Range( 0, 8 ).Min( i => (rotation * new Vector3(
			(i & 1) == 0 ? bounds.Mins.x : bounds.Maxs.x,
			(i & 2) == 0 ? bounds.Mins.y : bounds.Maxs.y,
			(i & 4) == 0 ? bounds.Mins.z : bounds.Maxs.z )).z );

		// The lowest corner of the box ends up an inch above where the creature's feet were.
		var position = renderer.WorldPosition + Vector3.Up * (LowestCorner( standing ) - LowestCorner( lying ) + 1);
		var corpse = Corpse( renderer, name, new Transform( position, lying, renderer.WorldScale ), bounds );
		corpse.Enabled = true;
		corpse.NetworkSpawn( true, null );
		return corpse;
	}

	/// <summary>
	/// Makes a loose body, one stiff box, that looks as the creature does at this moment. The caller has to
	/// enable it and spawn it for everyone.
	/// </summary>
	internal static GameObject Corpse( SkinnedModelRenderer renderer, string name, Transform at, BBox bounds )
	{
		var corpse = new GameObject( false, name );
		corpse.Tags.Add( "ragdoll" );
		corpse.Tags.Add( "removable" );
		corpse.WorldTransform = at;
		var shown = corpse.AddComponent<SkinnedModelRenderer>();
		shown.CopyFrom( renderer );
		shown.UseAnimGraph = false;
		var box = corpse.AddComponent<BoxCollider>();
		box.Center = bounds.Center;
		box.Scale = bounds.Size;
		var body = corpse.AddComponent<Rigidbody>();
		body.AngularDamping = 4;
		return corpse;
	}

	/// <summary>
	/// The box around the creature's body as it stands now: around its bones, plus some room for the flesh. The model's own bounds would do
	/// for an upright box, but they reach out to the tips of the buffalo's horns, which would hold the fallen body up off the ground.
	/// </summary>
	static BBox BodyBox( SkinnedModelRenderer renderer, Model model )
	{
		// Our estimate of how far the flesh reaches past the bones.
		var flesh = MathF.Min( model.Bounds.Size.y, model.Bounds.Size.z ) * 0.22f;
		BBox? frame = null;
		foreach ( var bone in model.Bones.AllBones )
		{
			if ( !renderer.TryGetBoneTransform( bone.Name, out var at ) ) continue;
			var point = renderer.WorldTransform.PointToLocal( at.Position );
			frame = frame is { } known ? known.AddPoint( point ) : new BBox( point, point );
		}
		if ( frame is not { } found ) return model.Bounds;
		// Growing the box must not take it below the feet.
		var grown = found.Grow( flesh );
		return new BBox( grown.Mins.WithZ( MathF.Max( grown.Mins.z, model.Bounds.Mins.z ) ), grown.Maxs );
	}
}
