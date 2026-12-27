namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The M149, the water buffalo: a water trailer with 400 gallons on two wheels.</summary>
	/// <remarks>
	/// <para>Sources: none that could be read. The 400 gallons are what it was made for.</para>
	/// <para>Estimates: the weight, 1,300 kg empty, and half full here.</para>
	/// </remarks>
	static VehicleDefinition WaterTrailer => Unpowered with
	{
		Name = "trailer_m149",
		Title = "M149 Water Trailer",
		Cargo = "400 gallons",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_water_tank_m149.mdl",
			Pieces = [new( $"{VehicleModels}/military_water_tank_m149_buffalo.mdl" )],
			Yaw = 180,
			Offset = new( 0, 0, 0.35f ),

			Mass = 2000,
			Health = 1200,
			Wreck = CharredWreck( "military_water_tank_m149_buffalo" ),

			GroundClearance = 0,
			FrontWheel = new( 0.28f, 44.1f, 21.85f ),
			RearWheel = new( 0.28f, 44.1f, 21.85f ),
			WheelRadius = 21.82f,
			WheelWidth = 10.8f,

			Trailer = new() { TowEye = new( 155.3f, 0, 33.5f ) }
		},

		MassCenter = new( 17, 0, 36 )
	};

	/// <summary>The airfield's cart for bombs, with a drawbar that steers its front wheels.</summary>
	/// <remarks>Estimates: the weight.</remarks>
	static VehicleDefinition BombCart => Unpowered with
	{
		Name = "trailer_bomb_cart",
		Title = "Bomb Cart",

		Shape = new()
		{
			Path = "models/props_military/drivable/airbase_ammo_cart.mdl",
			Pieces = [new( "models/props_military/airbase_ammo_cart.mdl" )],
			Offset = new( 0, 0, 0.3f ),

			Mass = 1100,
			Health = 1200,
			Wreck = [new( "models/props_military/airbase_ammo_cart.mdl", NeedsCharring: true )],

			GroundClearance = 0,
			FrontWheel = new( 63.9f, 55.7f, 19.44f ),
			RearWheel = new( -63.9f, 55.7f, 19.44f ),
			WheelRadius = 19.3f,
			WheelWidth = 17,

			Trailer = new()
			{
				TowEye = new( 158.8f, 1.3f, 2.8f ),
				DrawbarPath = "models/props_military/drivable/airbase_ammo_cart_drawbar.mdl",
				DrawbarBox = Box( new( 81, -36.6f, -0.2f ), new( 163.8f, 36.8f, 40.2f ) ),
				DrawbarPivot = new( 83, 0, 37 )
			}
		},

		MassCenter = new( 0, 0, 30 )
	};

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
			Trailer = BombCart.Shape.Trailer with { DrawbarPath = "models/props_military/drivable/airbase_ammo_cart_loaded_drawbar.mdl" }
		},

		MassCenter = new( -6, 0, 48 )
	};

	/// <summary>The container trailer that goes with <see cref="Tractor"/>.</summary>
	/// <remarks>Estimates: the weight.</remarks>
	static VehicleDefinition SemiTrailer => Unpowered with
	{
		Name = "trailer_semi",
		Title = "Semi-Trailer",

		Shape = new()
		{
			Path = $"{DrivableModels}/civil_truck_back_c.mdl",
			Pieces = [new( $"{VehicleModels}/civil_truck_back_c.mdl" )],
			// The model has the trailer where it lies on its tractor. The trailer's own middle is further back.
			Yaw = 90,
			Offset = new( 200, 0, 1.3f ),

			Mass = 3200,
			Health = 1800,
			Wreck = CharredWreck( "civil_truck_back_c" ),

			GroundClearance = 0,
			FrontWheel = new( -116, 38.5f, 20.2f ),
			RearWheel = new( -116, 38.5f, 20.2f ),
			WheelRadius = 20.18f,
			WheelWidth = 17.4f,

			Trailer = new() { TowEye = new( 102, 0, 48 ), IsSemi = true }
		},

		MassCenter = new( -10, 0, 38 )
	};
}
