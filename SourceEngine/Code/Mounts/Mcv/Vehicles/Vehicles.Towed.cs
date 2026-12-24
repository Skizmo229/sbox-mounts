using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>The trailers, which the game's vehicles can tow, and what makes something that has no engine.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// Something that is towed, or that only stands where it is put. It has no engine and no driver, so what only those need is zero or
	/// does nothing.
	/// </summary>
	/// <param name="shape">Its shape. That needs a steering wheel too, so it has a tiny one where no part of the model is.</param>
	/// <param name="load">What players see after its name, such as what it carries or fires, or null for nothing.</param>
	static VehicleDefinition Towed( string name, string title, VehicleShape shape, Vector3 massCenter, string load = null ) => new()
	{
		Name = name,
		Title = title,
		Shape = shape,
		MassCenter = massCenter,
		Load = load,

		Horsepower = 0,
		MaxRpm = 1,
		ShiftRpm = 1,
		Gears = [1],
		AxleRatio = 1,
		TyreRadius = shape.WheelRadius,

		TopSpeed = 1,
		ReverseSpeed = 1,
		TurningCircle = 1,
		Braking = 0,
		DragArea = 0,

		Driver = default,
		Headlight = default
	};

	/// <summary>The M149, the water buffalo: a water trailer with 400 gallons on two wheels.</summary>
	/// <remarks>
	/// No source for its figures could be read. The 400 gallons are what it was made for. What it weighs is an estimate: 1,300 kg empty,
	/// and half full here.
	/// </remarks>
	static VehicleDefinition WaterTrailer => Towed( "trailer_m149", "M149 Water Trailer", new()
	{
		Path = $"{VehicleModels}/drivable/military_water_tank_m149.mdl",
		Pieces = [new( $"{VehicleModels}/military_water_tank_m149_buffalo.mdl" )],
		Yaw = 180,
		Offset = new( 0, 0, 0.35f ),

		Mass = 2000,
		Health = 1200,
		Wreck = Charred( "military_water_tank_m149_buffalo" ),

		Clearance = 0,
		FrontWheel = new( 0.28f, 44.1f, 21.85f ),
		RearWheel = new( 0.28f, 44.1f, 21.85f ),
		WheelRadius = 21.82f,
		WheelWidth = 10.8f,

		SteeringWheel = new( 0, 0, -500 ),
		SteeringColumn = Vector3.Forward,
		SteeringWheelRadius = 0.1f,

		Trailer = new() { Eye = new( 155.3f, 0, 33.5f ) }
	}, new( 17, 0, 36 ), "400 gallons" );

	/// <summary>The airfield's cart for bombs, with a drawbar that steers its front wheels. What it weighs is an estimate.</summary>
	static VehicleDefinition BombCart => Towed( "trailer_bomb_cart", "Bomb Cart", new()
	{
		Path = "models/props_military/drivable/airbase_ammo_cart.mdl",
		Pieces = [new( "models/props_military/airbase_ammo_cart.mdl" )],
		Offset = new( 0, 0, 0.3f ),

		Mass = 1100,
		Health = 1200,
		Wreck = [new( "models/props_military/airbase_ammo_cart.mdl", Charred: true )],

		Clearance = 0,
		FrontWheel = new( 63.9f, 55.7f, 19.44f ),
		RearWheel = new( -63.9f, 55.7f, 19.44f ),
		WheelRadius = 19.3f,
		WheelWidth = 17,

		SteeringWheel = new( 0, 0, -500 ),
		SteeringColumn = Vector3.Forward,
		SteeringWheelRadius = 0.1f,

		Trailer = new()
		{
			Eye = new( 158.8f, 1.3f, 2.8f ),
			Path = "models/props_military/drivable/airbase_ammo_cart_drawbar.mdl",
			Drawbar = new( new Vector3( 81, -36.6f, -0.2f ), new Vector3( 163.8f, 36.8f, 40.2f ) ),
			Pivot = new( 83, 0, 37 )
		}
	}, new( 0, 0, 30 ) );

	/// <summary>The bomb cart with eight bombs on it, which are only there to be seen.</summary>
	static VehicleDefinition BombCartLoaded => BombCart with
	{
		Name = "trailer_bomb_cart_loaded",
		Title = "Bomb Cart with Bombs",
		Shape = BombCart.Shape with
		{
			Path = "models/props_military/drivable/airbase_ammo_cart_loaded.mdl",
			Pieces = [new( "models/props_military/airbase_ammo_cart_loaded.mdl" )],
			Mass = 2900,
			Health = 800,
			Trailer = BombCart.Shape.Trailer with { Path = "models/props_military/drivable/airbase_ammo_cart_loaded_drawbar.mdl" }
		},
		MassCenter = new( -6, 0, 48 )
	};

	/// <summary>The container trailer that goes with the tractor. What it weighs is an estimate.</summary>
	static VehicleDefinition SemiTrailer => Towed( "trailer_semi", "Semi-Trailer", new()
	{
		Path = $"{VehicleModels}/drivable/civil_truck_back_c.mdl",
		Pieces = [new( $"{VehicleModels}/civil_truck_back_c.mdl" )],
		// The model has the trailer where it lies on its tractor. The trailer's own middle is further back.
		Yaw = 90,
		Offset = new( 200, 0, 1.3f ),

		Mass = 3200,
		Health = 1800,
		Wreck = Charred( "civil_truck_back_c" ),

		Clearance = 0,
		FrontWheel = new( -116, 38.5f, 20.2f ),
		RearWheel = new( -116, 38.5f, 20.2f ),
		WheelRadius = 20.18f,
		WheelWidth = 17.4f,

		SteeringWheel = new( 0, 0, -500 ),
		SteeringColumn = Vector3.Forward,
		SteeringWheelRadius = 0.1f,

		Trailer = new() { Eye = new( 102, 0, 48 ), IsSemi = true }
	}, new( -10, 0, 38 ) );
}
