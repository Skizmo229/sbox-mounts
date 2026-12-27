namespace Source1.Mcv;

/// <summary>
/// The list of all vehicles, and their registration. Each vehicle is defined in the folder of its heading here, such as Tanks/M60.cs.
/// </summary>
/// <remarks>
/// <para>To add a vehicle, copy the definition that is the most like it into the folder of its kind. <see cref="Datsun510"/> in
/// Cars/Cars.cs is the simplest one. Give it a Name, for its prefab, and Paths, for its finished models, that no other vehicle has, and add
/// it under a heading below. <see cref="VehicleDefinition"/> and <see cref="VehicleShape"/> say what each value means.
/// Vehicles.Helpers.cs and SharedGuns.cs have what the definitions are written with.</para>
/// <para>Positions are in inches from the ground in the middle between the wheels, with x ahead, y to the left and z up.</para>
/// <para>All definitions are in the same order, with an empty line between the groups. What isn't there is as its default says.</para>
/// <list type="number">
/// <item>Name, title, and what a trailer carries.</item>
/// <item>The shape: model files; weight, health and wreck; wheels; tracks, hull or whatever else it runs on; guns; steering wheel.</item>
/// <item>Engine and gears, from the center of mass to the wheels.</item>
/// <item>Speeds, turning circle, brakes and what slows it down; jets or oars.</item>
/// <item>The crew: seats and hatches.</item>
/// <item>What the turret or the guns in the open do.</item>
/// <item>Lights and exhaust.</item>
/// </list>
/// <para>In the game, vehicles are only props, and the armored ones have no interior. The figures are the real vehicles', and the remarks
/// say where they are from: "Sources" are published. "Estimates" are what such a vehicle would have, where no source says. "Differs" is
/// what isn't as in the real one on purpose. "Model" is about the game's model. Handbooks and road tests say nothing about drag and center
/// of mass, and only how soon a full load stops, so those three are always estimates for the empty vehicle.</para>
/// </remarks>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>Vehicles of one kind.</summary>
	/// <param name="Heading">What they are under in the lists of the spawn menu.</param>
	/// <param name="TitlePrefix">What their titles start with in the menu's Entities tab, so that they stand together there.</param>
	sealed record VehicleKind( string Heading, string TitlePrefix, VehicleDefinition[] Vehicles );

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

	static VehicleKind[] Boats => [new( "Boats and Ships", "Boat", [Pbr, Lssc, Sampan, LongTailSampan, CargoShip] )];

	/// <summary>What only stands where it is put.</summary>
	static VehicleKind HeavyWeapons => new( "Heavy Weapons", "Heavy Weapon", [S125] );

	static VehicleKind[] Towables =>
	[
		new( "Weapons", "Towed Weapon", [Zis3, M114, Flak52K] ),
		new( "Trailers", "Towed Trailer", [WaterTrailer, BombCart, BombCartLoaded, SemiTrailer] )
	];

	partial void AddVehiclePages( List<SpawnPage> pages )
	{
		SpawnSection ToSection( VehicleKind kind ) =>
			CreateSection( kind.Heading, kind.Vehicles.Select( vehicle => vehicle.CreateEntity( Ident ) ) );
		pages.Add( new( "ground_vehicles", "Ground Vehicles", "Everything to drive on land", "directions_car",
			[.. GroundVehicles.Select( ToSection )] ) );
		pages.Add( new( "boats", "Boats", "Everything to drive or row on water", "directions_boat", [.. Boats.Select( ToSection )] ) );
		pages.Add( new( "emplaced_weapons", "Emplaced Weapons", "Guns on tripods, for one person to man", "gps_fixed",
			[CreateSection( "Emplaced Weapons", GetMountedGunKinds().Select( CreateMountedGunEntity ) )] ) );
		pages.Add( new( "heavy_weapons", HeavyWeapons.Heading, "Missile launchers", "rocket_launch", [ToSection( HeavyWeapons )] ) );
		pages.Add( new( "towed", "Towed", "Guns and trailers that vehicles can tow", "rv_hookup", [.. Towables.Select( ToSection )] ) );
	}

	/// <summary>
	/// Adds the models and the prefab of every vehicle that MCV has the files for. They are listed in any s&amp;box game: an installed
	/// mount loads before the game does, so whether that game has what the vehicles drive with isn't known yet.
	/// </summary>
	partial void AddVehicles( MountContext context )
	{
		foreach ( var kind in GroundVehicles.Concat( Boats ).Append( HeavyWeapons ).Concat( Towables ) )
			foreach ( var vehicle in kind.Vehicles )
				AddVehicle( context, vehicle, kind.TitlePrefix );
	}

	/// <summary>Adds the models and the prefab of a vehicle, if the game has all of its files.</summary>
	void AddVehicle( MountContext context, VehicleDefinition vehicle, string titlePrefix )
	{
		if ( !vehicle.Shape.Whole.Pieces.All( piece => HasModel( piece.Path ) ) ) return;
		AddBodyModels( context, vehicle.Shape );
		AddPartModels( context, vehicle.Shape );
		// Some titles already have the prefix in them: "T-55 Tank" becomes "Tank: T-55".
		var entity = vehicle.CreateEntity( Ident ) with { Title = $"{titlePrefix}: {vehicle.Title.Replace( $" {titlePrefix}", "" )}" };
		var loader = new PrefabLoader( entity );
		loader.Tags.Add( entity.Tag );
		context.Add( ResourceType.PrefabFile, entity.RelativePath, loader );
	}

	bool HasModel( string path ) => GetByPath( $"mount://{Ident}/{path}.vmdl" ) is not null;

	/// <summary>Adds a model that the asset browser only shows to developers, as nobody needs it by itself.</summary>
	static void AddDeveloperModel( MountContext context, string path, ResourceLoader loader )
	{
		loader.Flags = ResourceFlags.DeveloperOnly;
		context.Add( ResourceType.Model, path, loader );
	}

	/// <summary>Adds the body that drives, and for a vehicle with moving parts also a model with all of them on, for its picture.</summary>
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
		if ( shape.Cyclo is { } cycle ) AddDeveloperModel( context, cycle.Path, new VehicleCycloModelLoader( shape ) );
		foreach ( var gun in shape.Mounts.Where( gun => gun.Missiles is not null ) )
			AddDeveloperModel( context, gun.Missiles.Path, new VehicleMissileModelLoader( shape, gun ) );
		if ( shape.Trailer is { LegsPath: { } folds } ) AddDeveloperModel( context, folds, new VehicleLegsModelLoader( shape ) );
		if ( shape.Trailer is { DrawbarPath: { } drawbar } ) AddDeveloperModel( context, drawbar, new VehicleDrawbarModelLoader( shape ) );
		if ( shape.Lift is { } lift ) AddDeveloperModel( context, lift.Path, new VehicleLiftModelLoader( shape ) );
		if ( shape.Oars is { } oars ) AddDeveloperModel( context, oars.Path, new VehicleOarModelLoader( shape ) );
		if ( shape.LongTailMotor is not { } motor ) return;
		AddDeveloperModel( context, motor.Path, new VehicleLongTailMotorModelLoader( shape, false ) );
		AddDeveloperModel( context, motor.PropellerPath, new VehicleLongTailMotorModelLoader( shape, true ) );
	}
}
