using System;
using Source1.Mcv;

namespace Source1.Valve;

public sealed partial class MilitaryConflictVietnam
{
	const string Jeep = "models/props_vehicles/military_jeep_m38";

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
			// Its glass is the one piece that is a physics prop, turned the way those are. Shots should go through it.
			Pieces = [new( $"{Jeep}_default.mdl" ), new( $"{Jeep}_rubber.mdl" ), new( $"{Jeep}_glass.mdl", Yaw: 90, Solid: false )],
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
		Driver = new( new( -21.6f, 12.65f, 39.9f ), new( 4.8f, 12.65f, 28 ) ),
		Passengers = [new( new( -21.6f, -13.4f, 39.9f ), new( 2, -13.4f, 28 ) )],
		Gas = new( 4.8f, 5, 28.5f ),
		Brake = new( 4.8f, 10.5f, 29.7f ),
		Clutch = new( 4.8f, 16.5f, 29.7f ),
		Headlight = new( 57.5f, 16.85f, 41.5f ),
		Exhaust = new( -77, -9.45f, 17.4f )
	};

	/// <summary>
	/// Vehicles go last, because their prefabs are built from models that are put together here. They drive with parts of the Sandbox game, so
	/// another game that loads this mount doesn't list them.
	/// </summary>
	protected override Task Mount( MountContext context )
	{
		var mounted = base.Mount( context );
		bool HasModel( string path ) => GetByPath( $"mount://{Ident}/{path}.vmdl" ) is not null;
		foreach ( var vehicle in new[] { M38 } )
		{
			if ( !VehicleDefinition.IsSupported || !vehicle.Shape.Pieces.All( piece => HasModel( piece.Path ) ) ) continue;
			context.Add( ResourceType.Model, vehicle.Shape.Path, new VehicleModelLoader( vehicle.Shape ) { Flags = ResourceFlags.DeveloperOnly } );
			var entity = vehicle.Entity( Ident );
			var loader = new PrefabLoader( entity );
			loader.Tags.Add( entity.Tag );
			context.Add( ResourceType.PrefabFile, entity.RelativePath, loader );
		}
		return mounted;
	}
}
