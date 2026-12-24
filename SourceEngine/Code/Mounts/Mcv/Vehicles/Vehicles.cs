using System;
using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	const string VehicleModels = "models/props_vehicles", Jeep = $"{VehicleModels}/military_jeep_m38";

	/// <summary>The parts of a vehicle, whose names all start the same, and its windows. Shots should go through those, and through canvas.</summary>
	static VehicleShape.Piece[] Parts( string name, string[] solid, int windows = 0, string window = "_glass_", string canvas = null )
	{
		var soft = Enumerable.Range( 1, windows ).Select( i => $"{window}{i}" );
		if ( canvas is not null ) soft = soft.Append( canvas );
		return [.. solid.Select( part => new VehicleShape.Piece( $"{VehicleModels}/{name}{part}.mdl" ) ), .. soft.Select( part => new VehicleShape.Piece( $"{VehicleModels}/{name}{part}.mdl", Solid: false ) )];
	}

	/// <summary>The burnt parts that the game has for some. They share the origin of the whole one.</summary>
	static VehicleShape.Fragment[] Burnt( string name, int count ) =>
		[.. Enumerable.Range( 1, count ).Select( i => new VehicleShape.Fragment( $"{VehicleModels}/{name}{i}.mdl" ) )];

	/// <summary>For the rest, the body without its tyres and windows.</summary>
	static VehicleShape.Fragment[] Charred( string name ) => [new( $"{VehicleModels}/{name}.mdl", Charred: true )];

	/// <summary>
	/// The M38, which has a wheel for its driver to hold and a seat next to them. Its weight, engine, gears, speeds and turning circle are from the
	/// army's manual for it, TM 9-8012. How it brakes, its drag and where its weight is aren't in there, and are what such a jeep would have.
	/// </summary>
	static VehicleDefinition M38 => new()
	{
		Name = "jeep_m38",
		Title = "M38 Jeep",
		Shape = new()
		{
			Path = "models/props_vehicles/drivable/military_jeep_m38.mdl",
			// Shots should go through the glass.
			Pieces = [new( $"{Jeep}_default.mdl" ), new( $"{Jeep}_rubber.mdl" ), new( $"{Jeep}_glass.mdl", Solid: false )],
			Offset = new( 0, -2.06f, 0 ),
			Mass = 1247,
			// The game's jeeps can't be blown up. Of its cars that can, the one of this size takes this much, and the bigger ones 1800.
			Health = 1300,
			// Its burnt body, windshield, hood, spare wheel, a seat's back and a lamp. The game only ever has them lying about, so their places are
			// where the same parts of the whole jeep are.
			Wreck = [new( $"{Jeep}_gib1.mdl" ), new( $"{Jeep}_gib2.mdl", new( 7.4f, 2.1f, 58.6f ) ), new( $"{Jeep}_gib3.mdl", new( 37.7f, 2.1f, 46.1f ) ),
				new( $"{Jeep}_gib4.mdl", new( -79.1f, -11.1f, 42.1f ) ), new( $"{Jeep}_gib5.mdl", new( -29.8f, -14.5f, 45.2f ) ), new( $"{Jeep}_gib6.mdl", new( 43.8f, 27.7f, 43.4f ) )],
			Clearance = 12,
			FrontWheel = new( 43.64f, 30.39f, 16.31f ),
			RearWheel = new( -48.5f, 30.39f, 16.44f ),
			WheelRadius = 16.3f,
			WheelWidth = 7.2f,
			SteeringWheel = new( -7.12f, 12.65f, 52.33f ),
			SteeringColumn = new( 0.766f, 0, -0.643f ),
			SteeringWheelRadius = 10.1f
		},
		MassCenter = new( 0, 0, 26 ),
		Horsepower = 60,
		MaxRpm = 4000,
		ShiftRpm = 3600,
		Gears = [2.798f, 1.551f, 1],
		LowRange = 2.43f,
		AxleRatio = 5.38f,
		TyreRadius = 15,
		TopSpeed = 60,
		ReverseSpeed = 16,
		// Its manual says 19 feet across, which is half of what the next jeep's manual says, and of what its wheels could do.
		TurningCircle = 38,
		Braking = 0.6f,
		DragArea = 1.9f,
		IsOpen = true,
		Driver = new( new( -21.6f, 12.65f, 39.9f ), new( 4.8f, 12.65f, 28 ) ),
		Passengers = [new( new( -21.6f, -13.4f, 39.9f ), new( 2, -13.4f, 28 ) )],
		Headlight = new( 57.5f, 16.85f, 41.5f ),
		Exhaust = new( new( -76.3f, -9.5f, 17.4f ), new( -0.87f, 0, -0.5f ) )
	};

	/// <summary>The .50 caliber machine gun, with the damage, rate of fire and spread that the game has for it. How long a belt takes is an estimate.</summary>
	static VehicleDefinition.Gun Browning( int rounds ) => new( ".50 cal machine gun", "Weapon_Turrets_M2Browning.Single", "vietnam_turrets_muzzleflash_dshk" )
	{
		Casings = "vietnam_weaponeffect_shelleject_side_mg_m2b", Capacity = rounds, Load = 100, LoadTime = 6, FireRate = 8, Damage = 55, Spread = 0.0025f, Kick = 55
	};

	/// <summary>In its fork on the jeep's post.</summary>
	static PlacedGun JeepGun => Browning50.On( -28.8f, -1.65f, 71.6f );

	/// <summary>On the mounting that the jeep has for its own.</summary>
	static PlacedGun JeepRifle => Recoilless106.On( -64.25f, -0.55f, 65.04f );

	/// <summary>
	/// The body that the game has for the jeep with the recoilless rifle. Its windshield lies on the hood, as a gun behind it needs. Over one that stands
	/// up, nothing on level ground ahead could be hit.
	/// </summary>
	static VehicleShape GunJeep => M38.Shape with { Pieces = [new( $"{Jeep}_m40.mdl" ), new( $"{Jeep}_rubber.mdl" )] };

	/// <summary>
	/// The M38 with a .50 caliber machine gun on a post behind the seats. The real mount, the M31, goes from 25 degrees down to 85 up.
	/// Here it stops where its gunner, who stands in the back, can't hold it any more. What the gun and its post weigh, and how many rounds
	/// go along, are estimates.
	/// </summary>
	static VehicleDefinition M38Browning => M38 with
	{
		Name = "jeep_m38_m2",
		Title = "M38 Jeep with .50 Cal",
		Shape = GunJeep with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_m2.mdl",
			Mass = 1335,
			// The rifle, its mounting and what holds its barrel on the road.
			Omitted = [new( new Vector3( -100, -8, 56 ), new Vector3( 42, 11, 80.5f ) ), new( new Vector3( -66, -5, 49.5f ), new Vector3( -57, 4, 66 ) ),
				new( new Vector3( -60, -6, 41 ), new Vector3( -26.9f, 5, 56.5f ) ), new( new Vector3( -36, -3, 29 ), new Vector3( -22.9f, 2, 43 ) ),
				new( new Vector3( -73, -29, 29 ), new Vector3( -54, 28, 46.5f ) )],
			Mounts =
			[
				new()
				{
					Path = $"{VehicleModels}/drivable/military_jeep_m38_m2_gun.mdl",
					Piece = new( $"{Jeep}_machinegun.mdl" ) { Without = OldBrowning },
					Added = [JeepGun.Tilting()],
					AddedTurning = [JeepGun.Turning()],
					Axis = new( -28.8f, -1.65f, 74 ),
					Trunnion = JeepGun.Place,
					Muzzle = JeepGun.Muzzle,
					Tilting = [new( new Vector3( -52, -8, 72.9f ), new Vector3( 15, 2, 81 ) ), new( new Vector3( -43, -3, 71 ), new Vector3( -39, 0, 73.5f ) )],
					Turning = [new( new Vector3( -34, -3.2f, 59 ), new Vector3( -30, 0, 62 ) )],
					Strut = new( new Vector3( -42.2f, -2.3f, 60.7f ), new Vector3( -32.5f, -0.9f, 73.2f ) ),
					LeftHand = JeepGun.LeftHand,
					RightHand = JeepGun.RightHand,
					Ejector = JeepGun.Ejector
				}
			]
		},
		MassCenter = new( -2, 0, 28 ),
		Mounts =
		[
			new()
			{
				Pitch = new( -25, 60 ),
				Yaw = new( -90, 90 ),
				Gunner = Seat.InHatch( -65, -1.65f, 29.3f ),
				ArmLength = 15,
				Floor = new( new Vector3( -66, -15, 29 ), new Vector3( -46, 15, 29.5f ) ),
				Main = Browning( 500 )
			}
		]
	};

	/// <summary>
	/// The M38 with the 106 mm recoilless rifle, as the game has it. The real ones that carried it were the M38A1C and, with room for six shells, the
	/// M151A1C. On its own mounting it goes from 17 degrees down to 27 up over a leg and all the way round. Its shells leave it at 503 meters per second
	/// and it fires five a minute at most. The rifle and mounting weigh 203 kg. How fast it turns, its spotting rifle's magazines and what a shell does
	/// to a tank, which is as much as the T-55's, are estimates.
	/// </summary>
	static VehicleDefinition M38Recoilless => M38 with
	{
		Name = "jeep_m38_m40",
		Title = "M38 Jeep with M40",
		Shape = GunJeep with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_m40.mdl",
			Mass = 1450,
			// The rifle and the wheel that points it up and down. Its mounting stays.
			Omitted = [new( new Vector3( -101, -8.2f, 64.1f ), new Vector3( 42.5f, 11, 81 ) ), new( new Vector3( -70, 1.4f, 58.9f ), new Vector3( -58.9f, 6.7f, 69.5f ) )],
			Mounts =
			[
				new()
				{
					Path = $"{VehicleModels}/drivable/military_jeep_m38_m40_gun.mdl",
					Added = [JeepRifle.Tilting()],
					Axis = new( -55, -0.55f, 56 ),
					Trunnion = JeepRifle.Place,
					Muzzle = JeepRifle.Muzzle,
					BesideMuzzle = new( -31, -0.55f, 73.6f ),
					Tilting = [new( new Vector3( -100, -8, 64.2f ), new Vector3( 42, 11, 80.5f ) )],
					// The wheels that turn it and the arm that it is on. The drum under those stands still.
					Turning = [new( new Vector3( -70, -7, 56 ), new Vector3( -49, 8, 70 ) ), new( new Vector3( -66, -5, 49.7f ), new Vector3( -57.5f, 3, 66 ) )],
					LeftHand = JeepRifle.LeftHand,
					RightHand = JeepRifle.RightHand
				}
			]
		},
		MassCenter = new( -8, 0, 31 ),
		Mounts =
		[
			new()
			{
				TurnSpeed = 30,
				TiltSpeed = 12,
				Pitch = new( -17, 27 ),
				// The hood and the steering wheel.
				FrontYaw = 40,
				FrontPitch = -6.5f,
				Gunner = Seat.InHatch( -60, 16, 29.3f ),
				Sight = new( -54, 5.2f, 77.3f ),
				Zoom = 3,
				Main = new( "106 mm recoilless rifle", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
				{
					LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle", Capacity = 6, LoadTime = 12, Damage = 250, BlastRadius = 384, ShellSpeed = 503, ShellsFall = false,
					Piercing = 1400, ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "rpgrocket"
				},
				Beside = new( ".50 cal spotting rifle", "Weapon_Turrets_M2Browning.Single", "vietnam_turrets_muzzleflash_dshk" )
				{
					Capacity = 60, Load = 10, LoadTime = 3, FireRate = 3, Damage = 55, Spread = 0.0005f
				}
			}
		]
	};

	/// <summary>They are listed for every game: an installed mount loads before the game does, so whether that has what they drive with isn't known yet.</summary>
	partial void AddVehicles( MountContext context )
	{
		bool HasModel( string path ) => GetByPath( $"mount://{Ident}/{path}.vmdl" ) is not null;
		static void AddModel( MountContext context, string path, ResourceLoader loader )
		{
			loader.Flags = ResourceFlags.DeveloperOnly;
			context.Add( ResourceType.Model, path, loader );
		}
		foreach ( var vehicle in new[] { M38, M38Browning, M38Recoilless, Uaz469, Gaz69, Gaz69A, Wc54, Renault4Cv, Transit, Datsun510, Gaz63, Tanker, Bus, M35A2, Ural375, Zil157, Btr152, M38Radio, M38Top, M38Litter, Gaz69ATop, M35A2Covered, BoxTruck, Ural375Missile, Zil157Missile, Zil157Camouflaged, Btr152Covered, Btr152Camouflaged, M113, M113Recoilless, M132, T55, Zsu57, Pt76, Pbr, Lssc, Sampan, LongTailSampan, M42, M551, M107, M56, Ontos, Type63, M60Tank, M60Searchlight, M60Flame, Forklift, Lambro, Cyclo, WaterTrailer, BombCart, BombCartLoaded, Tractor, SemiTrailer, Zis3, M114, Flak52K, S125, CargoShip, Moped, Scooter, Bicycle } )
		{
			if ( !vehicle.Shape.Whole.Pieces.All( piece => HasModel( piece.Path ) ) ) continue;
			AddModel( context, vehicle.Shape.Path, new VehicleModelLoader( vehicle.Shape ) );
			if ( vehicle.Shape.Whole is var whole && !ReferenceEquals( whole, vehicle.Shape ) ) AddModel( context, whole.Path, new VehicleModelLoader( whole ) );
			if ( vehicle.Shape.Tracks is { } tracks ) AddModel( context, tracks.Path, new VehicleTrackModelLoader( vehicle.Shape ) );
			foreach ( var gun in vehicle.Shape.Mounts ) AddModel( context, gun.Path, new VehicleMountModelLoader( vehicle.Shape, gun ) );
			if ( vehicle.Shape.Turret is { } turret ) AddModel( context, turret.Path, new VehicleTurretModelLoader( vehicle.Shape ) );
			if ( vehicle.Shape.Spade is { } spade ) AddModel( context, spade.Path, new VehicleSpadeModelLoader( vehicle.Shape ) );
			if ( vehicle.Shape.Cycle is { } cycle ) AddModel( context, cycle.Path, new VehicleCycleModelLoader( vehicle.Shape ) );
			foreach ( var gun in vehicle.Shape.Mounts.Where( gun => gun.Missiles is not null ) ) AddModel( context, gun.Missiles.Path, new VehicleMissileModelLoader( vehicle.Shape, gun ) );
			if ( vehicle.Shape.Trailer is { FoldsPath: { } folds } ) AddModel( context, folds, new VehicleFoldsModelLoader( vehicle.Shape ) );
			if ( vehicle.Shape.Trailer is { Path: { } drawbar } ) AddModel( context, drawbar, new VehicleDrawbarModelLoader( vehicle.Shape ) );
			if ( vehicle.Shape.Lift is { } lift ) AddModel( context, lift.Path, new VehicleLiftModelLoader( vehicle.Shape ) );
			if ( vehicle.Shape.Oars is { } oars ) AddModel( context, oars.Path, new VehicleOarModelLoader( vehicle.Shape ) );
			if ( vehicle.Shape.Motor is { } motor )
			{
				AddModel( context, motor.Path, new VehicleMotorModelLoader( vehicle.Shape, false ) );
				AddModel( context, motor.PropellerPath, new VehicleMotorModelLoader( vehicle.Shape, true ) );
			}
			var entity = vehicle.Entity( Ident );
			var loader = new PrefabLoader( entity );
			loader.Tags.Add( entity.Tag );
			context.Add( ResourceType.PrefabFile, entity.RelativePath, loader );
		}
	}
}
