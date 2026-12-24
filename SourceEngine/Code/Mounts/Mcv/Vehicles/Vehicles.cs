using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>
/// Adds the vehicles. This file has the list of them all, and what their definitions share. Each vehicle is defined in the file of its
/// kind, such as Vehicles.Utility.cs.
/// </summary>
/// <remarks>
/// <para>The definitions are laid out in the same order. First comes the name. Then the shape: the model's files, weight and health,
/// wheels, tracks or hull, turret and guns, steering wheel. Then what the vehicle does: engine and gears, speeds and brakes, seats, guns,
/// lights and exhaust.</para>
/// <para>Places are in inches from the ground in the middle between the wheels, with x ahead and y to the left.
/// <see cref="VehicleDefinition"/> and <see cref="VehicleShape"/> say what each value means.</para>
/// </remarks>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The folder of the game's vehicle models.</summary>
	const string VehicleModels = "models/props_vehicles";

	/// <summary>Vehicles of one kind.</summary>
	/// <param name="Heading">What they are under in the lists of the spawn menu.</param>
	/// <param name="Label">What their titles start with in the menu's Entities tab, so that they stand together there.</param>
	sealed record VehicleKind( string Heading, string Label, VehicleDefinition[] Vehicles );

	/// <summary>Everything to drive on land.</summary>
	static VehicleKind[] GroundVehicles =>
	[
		new( "Utility Vehicles", "Utility Vehicle",
			[M38, M38Browning, M38Recoilless, M38Radio, M38Top, M38Litter, Uaz469, Gaz69, Gaz69A, Gaz69ATop] ),
		new( "Cars and Buses", "Car", [Renault4Cv, Datsun510, Transit, Lambro, Bus] ),
		new( "Trucks", "Truck",
		[
			Wc54, Gaz63, M35A2, M35A2Covered, Ural375, Ural375Missile, Zil157, Zil157Camouflaged, Zil157Missile, Tanker, BoxTruck, Tractor,
			Forklift
		] ),
		new( "Armored Carriers", "Carrier", [Btr152, Btr152Covered, Btr152Camouflaged, M113, M113Recoilless, M132, Type63] ),
		new( "Tanks", "Tank", [T55, Pt76, M551, M60Tank, M60Searchlight, M60Flame] ),
		new( "Self-Propelled Guns", "Self-Propelled Gun", [Zsu57, M42, M107, M56, Ontos] ),
		new( "Bikes", "Bike", [Moped, Scooter, Bicycle, Cyclo] )
	];

	/// <summary>Everything to drive or row on water.</summary>
	static VehicleKind[] Boats => [new( "Boats and Ships", "Boat", [Pbr, Lssc, Sampan, LongTailSampan, CargoShip] )];

	/// <summary>A missile launcher, which only stands where it is put.</summary>
	static VehicleKind HeavyWeapons => new( "Heavy Weapons", "Heavy Weapon", [S125] );

	/// <summary>Everything that vehicles can tow.</summary>
	static VehicleKind[] Towables =>
	[
		new( "Weapons", "Towed Weapon", [Zis3, M114, Flak52K] ),
		new( "Trailers", "Towed Trailer", [WaterTrailer, BombCart, BombCartLoaded, SemiTrailer] )
	];

	partial void ListVehicles( List<SpawnPage> pages )
	{
		SpawnSection Of( VehicleKind kind ) => Section( kind.Heading, kind.Vehicles.Select( vehicle => vehicle.Entity( Ident ) ) );
		pages.Add( new( "ground_vehicles", "Ground Vehicles", "Everything to drive on land", "directions_car",
			[.. GroundVehicles.Select( Of )] ) );
		pages.Add( new( "boats", "Boats", "Everything to drive or row on water", "directions_boat", [.. Boats.Select( Of )] ) );
		pages.Add( new( "emplaced_weapons", "Emplaced Weapons", "Guns on tripods, for one person to man", "gps_fixed",
			[Section( "Emplaced Weapons", Guns().Select( MountedGunDefinition ) )] ) );
		pages.Add( new( "heavy_weapons", HeavyWeapons.Heading, "Missile launchers", "rocket_launch", [Of( HeavyWeapons )] ) );
		pages.Add( new( "towed", "Towed", "Guns and trailers that vehicles can tow", "rv_hookup", [.. Towables.Select( Of )] ) );
	}

	/// <summary>
	/// The pieces of a vehicle whose model files all start with the same name. Shots go through its windows and its canvas.
	/// </summary>
	/// <param name="name">What the names of the model files start with.</param>
	/// <param name="solid">The endings of the solid parts.</param>
	/// <param name="windows">How many windows there are. They are numbered from 1.</param>
	/// <param name="window">The ending of a window, before its number.</param>
	/// <param name="canvas">The ending of the canvas, or null for a vehicle without any.</param>
	static VehicleShape.Piece[] Parts( string name, string[] solid, int windows = 0, string window = "_glass_", string canvas = null )
	{
		var soft = Enumerable.Range( 1, windows ).Select( i => $"{window}{i}" );
		if ( canvas is not null ) soft = soft.Append( canvas );
		return
		[
			.. solid.Select( part => new VehicleShape.Piece( $"{VehicleModels}/{name}{part}.mdl" ) ),
			.. soft.Select( part => new VehicleShape.Piece( $"{VehicleModels}/{name}{part}.mdl", Solid: false ) )
		];
	}

	/// <summary>
	/// The wreck of a vehicle that the game has burnt parts for. The parts are numbered from 1 and share the origin of the whole vehicle.
	/// </summary>
	static VehicleShape.Fragment[] Burnt( string name, int count ) =>
		[.. Enumerable.Range( 1, count ).Select( i => new VehicleShape.Fragment( $"{VehicleModels}/{name}{i}.mdl" ) )];

	/// <summary>
	/// The wreck of a vehicle that the game has no burnt parts for: its own body, blackened, without its tires and windows.
	/// </summary>
	static VehicleShape.Fragment[] Charred( string name ) => [new( $"{VehicleModels}/{name}.mdl", Charred: true )];

	/// <summary>
	/// Adds the models and the prefab of every vehicle that MCV has the files for. They are listed in any s&amp;box game: an installed
	/// mount loads before the s&amp;box game does, so whether that game has what the vehicles drive with isn't known yet.
	/// </summary>
	partial void AddVehicles( MountContext context )
	{
		foreach ( var kind in GroundVehicles.Concat( Boats ).Append( HeavyWeapons ).Concat( Towables ) )
			foreach ( var vehicle in kind.Vehicles )
				AddVehicle( context, vehicle, kind.Label );
	}

	/// <summary>Adds the models and the prefab of a vehicle, if the game has all of its files.</summary>
	/// <param name="label">What its title starts with in the Entities tab.</param>
	void AddVehicle( MountContext context, VehicleDefinition vehicle, string label )
	{
		if ( !vehicle.Shape.Whole.Pieces.All( piece => HasModel( piece.Path ) ) ) return;
		AddBodyModels( context, vehicle.Shape );
		AddPartModels( context, vehicle.Shape );
		// The label is already part of some names: a T-55 Tank becomes Tank: T-55.
		var entity = vehicle.Entity( Ident ) with { Title = $"{label}: {vehicle.Title.Replace( $" {label}", "" )}" };
		var loader = new PrefabLoader( entity );
		loader.Tags.Add( entity.Tag );
		context.Add( ResourceType.PrefabFile, entity.RelativePath, loader );
	}

	/// <summary>Whether MCV has a model.</summary>
	bool HasModel( string path ) => GetByPath( $"mount://{Ident}/{path}.vmdl" ) is not null;

	/// <summary>Adds a model that is marked as only for developers, as nobody needs it by itself.</summary>
	static void AddDeveloperModel( MountContext context, string path, ResourceLoader loader )
	{
		loader.Flags = ResourceFlags.DeveloperOnly;
		context.Add( ResourceType.Model, path, loader );
	}

	/// <summary>
	/// Adds the body that drives. A vehicle with parts that move by themselves also gets a model with all of them on, as a picture of it.
	/// </summary>
	static void AddBodyModels( MountContext context, VehicleShape shape )
	{
		AddDeveloperModel( context, shape.Path, new VehicleModelLoader( shape ) );
		var whole = shape.Whole;
		if ( !ReferenceEquals( whole, shape ) ) AddDeveloperModel( context, whole.Path, new VehicleModelLoader( whole ) );
	}

	/// <summary>Adds the parts of a vehicle that move by themselves, each of which has a model of its own.</summary>
	static void AddPartModels( MountContext context, VehicleShape shape )
	{
		if ( shape.Tracks is { } tracks ) AddDeveloperModel( context, tracks.Path, new VehicleTrackModelLoader( shape ) );
		foreach ( var gun in shape.Mounts ) AddDeveloperModel( context, gun.Path, new VehicleMountModelLoader( shape, gun ) );
		if ( shape.Turret is { } turret ) AddDeveloperModel( context, turret.Path, new VehicleTurretModelLoader( shape ) );
		if ( shape.Spade is { } spade ) AddDeveloperModel( context, spade.Path, new VehicleSpadeModelLoader( shape ) );
		if ( shape.Cycle is { } cycle ) AddDeveloperModel( context, cycle.Path, new VehicleCycleModelLoader( shape ) );
		foreach ( var gun in shape.Mounts.Where( gun => gun.Missiles is not null ) )
			AddDeveloperModel( context, gun.Missiles.Path, new VehicleMissileModelLoader( shape, gun ) );
		if ( shape.Trailer is { FoldsPath: { } folds } ) AddDeveloperModel( context, folds, new VehicleFoldsModelLoader( shape ) );
		if ( shape.Trailer is { Path: { } drawbar } ) AddDeveloperModel( context, drawbar, new VehicleDrawbarModelLoader( shape ) );
		if ( shape.Lift is { } lift ) AddDeveloperModel( context, lift.Path, new VehicleLiftModelLoader( shape ) );
		if ( shape.Oars is { } oars ) AddDeveloperModel( context, oars.Path, new VehicleOarModelLoader( shape ) );
		if ( shape.Motor is not { } motor ) return;
		AddDeveloperModel( context, motor.Path, new VehicleMotorModelLoader( shape, false ) );
		AddDeveloperModel( context, motor.PropellerPath, new VehicleMotorModelLoader( shape, true ) );
	}
}
