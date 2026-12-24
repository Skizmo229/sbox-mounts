using System;
using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>
/// What the mount has for whoever makes the game's aircraft fly, such as a workshop addon: the aircraft's models, the parts that they come
/// apart into, their sounds, and their guns as prefabs. None of these are in the spawn menu.
/// </summary>
/// <remarks>
/// An addon finds these by their paths, so those should stay as they are. The models are under models/props_vehicles/flyable, and the parts
/// in its parts folder. A gun to put in a door or a turret brings a gunner's seat with it.
/// </remarks>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The folder of the models of aircraft that can fly.</summary>
	const string Flyable = $"{VehicleModels}/flyable";

	/// <summary>Adds the sounds, the fixed guns, the aircraft with their parts, and the guns with a seat.</summary>
	partial void AddAircraft( MountContext context )
	{
		AddAircraftSounds( context );
		foreach ( var entity in AircraftArms ) context.Add( ResourceType.PrefabFile, entity.RelativePath, new PrefabLoader( entity ) );
		foreach ( var aircraft in new[] { Huey, Cobra, Cayuse, Chinook, Mi4, Skyraider, Phantom, Provider, Minigun, Bomb } )
			AddAircraftModels( context, aircraft );
		foreach ( var gun in new[] { DoorM60, ChinTurret, GondolaTurret } ) AddAircraftGun( context, gun );
	}

	/// <summary>Adds the game's recordings of engines and rotors that are long enough to play over and over.</summary>
	void AddAircraftSounds( MountContext context )
	{
		foreach ( var (name, wave, volume, distance) in new[]
		{
			("helicopter", "ambient/helicopter_rotor_engine_1.wav", 1f, 12000f),
			("piston", "ambient/ambient_airplane_skyraider_fly_warehouse.wav", 1f, 14000f),
			("piston_far", "ambient/ambient_airplane_skyraider_fly_distance_1.wav", 0.8f, 14000f)
		} )
		{
			if ( GetByPath( $"mount://{Ident}/sound/{wave}.vsnd" ) is null ) continue;
			context.Add( ResourceType.GameResource, $"sounds/aircraft/{name}.sound", new AircraftSoundLoader( wave, volume, distance ) );
		}
	}

	/// <summary>Adds the model of an aircraft and those of the parts that it comes apart into, if the game has all of its files.</summary>
	void AddAircraftModels( MountContext context, AircraftShape aircraft )
	{
		if ( !aircraft.Whole.Pieces.All( piece => HasModel( piece.Path ) ) ) return;
		AddDeveloperModel( context, aircraft.Whole.Path, new AircraftModelLoader( aircraft ) );
		if ( aircraft.Parts.Length == 0 ) return;
		foreach ( var part in aircraft.Parts.Select( part => part.Name ).Append( AircraftShape.Rest ) )
			AddDeveloperModel( context, aircraft.PathOf( part ), new AircraftPartLoader( aircraft, part ) );
	}

	/// <summary>Adds a gun with its gunner's seat: its model and its prefab.</summary>
	void AddAircraftGun( MountContext context, VehicleDefinition gun )
	{
		foreach ( var shape in gun.Shape.Mounts ) AddDeveloperModel( context, shape.Path, new VehicleMountModelLoader( gun.Shape, shape ) );
		var entity = gun.GunEntity( Ident );
		context.Add( ResourceType.PrefabFile, entity.RelativePath, new PrefabLoader( entity ) );
	}

	/// <summary>The guns, rockets and bombs that are fixed to an aircraft. Whoever sits in the pilot's seat fires them.</summary>
	EntityDefinition[] AircraftArms =>
	[
		// The Cobra: two pods of 19 rockets under each wing.
		VehicleDefinition.ArmamentEntity( Ident, "arms_ah1", null, default,
			new VehicleDefinition.Fixed( Rockets( 76 ), "attack1", OnBothSides( new( 42, 49.4f, 40 ), new( 42, 73.5f, 44 ) ) ) ),
		// The Cayuse: the Cobra's minigun, on its left side.
		VehicleDefinition.ArmamentEntity( Ident, "arms_oh6", $"{Flyable}/m134.mdl", new( 20, 42, 34 ),
			new VehicleDefinition.Fixed( M134( 2000 ), "attack1", new Vector3( 52, 42, 34 ) ) ),
		// The Skyraider: four 20 mm cannons with 200 rounds each, rockets and bombs.
		VehicleDefinition.ArmamentEntity( Ident, "arms_a1", null, default,
			new( Cannon( "20 mm cannons", 800, 20 ), "attack1", OnBothSides( new( 68, 117.4f, 67 ), new( 70, 100.7f, 65.3f ) ) ),
			new( Rockets( 12 ), "attack2", OnBothSides( new( 46, 124, 48 ), new( 46, 147, 50 ), new( 46, 169, 52 ) ) ),
			new( Bombs( 6 ), "Reload", OnBothSides( new Vector3( 20, 40, 14 ) ) ) ),
		// The Phantom: the gun pod on its middle, and bombs under its wings.
		VehicleDefinition.ArmamentEntity( Ident, "arms_f4", null, default,
			new( Cannon( "20 mm gun pod", 1200, 25 ), "attack1", new Vector3( 38, 0, 33.6f ) ),
			new( Bombs( 12 ), "attack2", OnBothSides( new Vector3( -28.8f, 76.5f, 24 ) ) ) )
	];

	/// <summary>Points on the left of an aircraft, each followed by its mirror image on the right.</summary>
	static Vector3[] OnBothSides( params Vector3[] left ) => [.. left.SelectMany( point => new[] { point, point.WithY( -point.y ) } )];

	/// <summary>
	/// The shape of an aircraft. It has no wheels to drive on and no steering wheel, as an aircraft has none of these, or they are up to
	/// whoever makes it fly.
	/// </summary>
	/// <param name="path">Where the finished model is in the mount.</param>
	/// <param name="yaw">How far the model files are turned to face ahead, in degrees.</param>
	/// <param name="height">How far they are raised to stand on the ground, in inches.</param>
	/// <param name="mass">The aircraft's weight, in kilograms.</param>
	/// <param name="pieces">The model files of the game that it is made of.</param>
	static VehicleShape Airframe( string path, float yaw, float height, float mass, params VehicleShape.Piece[] pieces ) => new()
	{
		Path = path,
		Pieces = pieces,
		Yaw = yaw,
		Offset = new( 0, 0, height ),

		Mass = mass,
		Health = 1000,

		Clearance = 0,
		FrontWheel = default,
		RearWheel = default,
		WheelRadius = 0.1f,
		WheelWidth = 0.1f,

		SteeringWheel = default,
		SteeringColumn = Vector3.Forward,
		SteeringWheelRadius = 0.1f
	};

	/// <summary>The glass of an aircraft, which shots go through.</summary>
	static VehicleShape.Piece Glass( string name ) => new( $"{VehicleModels}/{name}.mdl", Solid: false );

	/// <summary>A wheel, which turns with a bone of its own.</summary>
	/// <param name="radius">How big the wheel is.</param>
	/// <param name="halfWidth">How far it reaches to either side of its middle.</param>
	static AircraftShape.Rotor Wheel( string bone, float x, float y, float z, float radius, float halfWidth )
	{
		// How far the parts of the wheel reach past its radius at the most, in inches.
		const float Margin = 0.4f;
		return new( bone, new( x, y, z ), new BBox(
			new Vector3( x - radius - Margin, y - halfWidth, z - radius - Margin ),
			new Vector3( x + radius + Margin, y + halfWidth, z + radius + Margin ) ) );
	}

	// The parts that an aircraft comes apart into. A part of a rotor is what the rotor's bone turns within a box around it, seen from
	// above.

	/// <summary>A height that is above every rotor, in inches.</summary>
	const float AboveRotors = 300;

	/// <summary>The middle of a rotor: all within a distance ahead and back, and to either side, of a point.</summary>
	static AircraftShape.Part Hub( string bone, float x, float y, float along, float across ) =>
		new( bone == "rotor_front" ? "hub_front" : "hub", bone, Box( x - along, y - across, 0, x + along, y + across, AboveRotors ) );
	/// <summary>One blade of a rotor.</summary>
	static AircraftShape.Part Blade( int number, float x1, float y1, float x2, float y2, string bone = "rotor_main" ) =>
		new( $"blade_{number}", bone, Box( x1, y1, 0, x2, y2, AboveRotors ) );
	/// <summary>
	/// The left and the right skid, by where they start and end: along the aircraft, to either side of its middle, and at the top.
	/// </summary>
	static AircraftShape.Part[] Skids( float back, float inner, float front, float outer, float top ) =>
		[BodyPart( "skid_l", back, inner, -2, front, outer, top ), BodyPart( "skid_r", back, -outer, -2, front, -inner, top )];
	/// <summary>What of the body lies in a box.</summary>
	static AircraftShape.Part BodyPart( string name, float x1, float y1, float z1, float x2, float y2, float z2 ) =>
		new( name, null, Box( x1, y1, z1, x2, y2, z2 ) );

	/// <summary>A box, from its lowest corner to its highest.</summary>
	static BBox Box( float x1, float y1, float z1, float x2, float y2, float z2 ) =>
		new( new Vector3( x1, y1, z1 ), new Vector3( x2, y2, z2 ) );
}
