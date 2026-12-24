namespace Source1.Mcv;

/// <summary>
/// A vehicle to drive: what the real one does, where people sit in it, and what its guns do. The Sandbox game's own vehicles do the
/// driving: they find the ground under each wheel, and have the engine, gears, brakes, steering, lights, sounds and the driver's hands and
/// feet. Other games load this mount without having any of that, so those parts are only ever asked for by name. This file holds the values
/// that a vehicle is defined by. The other files of this class put it together from them.
/// </summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>Name of the vehicle's prefab.</summary>
	public required string Name { get; init; }
	/// <summary>Name that players see.</summary>
	public required string Title { get; init; }
	/// <summary>How the vehicle's models are put together, and where everything is on them.</summary>
	public required VehicleShape Shape { get; init; }
	/// <summary>
	/// How much larger the vehicle is in the spawn menu's picture than when the box around its model fills the picture. That box has room
	/// for a gun or a drawbar to turn, so some vehicles are small in it.
	/// </summary>
	public float PictureZoom { get; init; } = MenuPicture.VehicleZoom;
	/// <summary>Center of mass with nobody aboard, in inches on the vehicle.</summary>
	public required Vector3 MassCenter { get; init; }

	// What the real vehicle does. Speeds are in miles per hour.

	/// <summary>Power of the engine, or of all of them together, in horsepower.</summary>
	public required float Horsepower { get; init; }
	/// <summary>
	/// The share of the power that gets to the wheels. An engine's power is measured without what its fan, the gears and the axles take.
	/// </summary>
	public float WheelPower { get; init; } = 1;
	/// <summary>Engine speed at which the engine has all its power, in turns per minute. It doesn't turn any faster.</summary>
	public required float MaxRpm { get; init; }
	/// <summary>Engine speed at the highest road speed that the manual allows in each gear, in turns per minute.</summary>
	public required float ShiftRpm { get; init; }
	/// <summary>Ratios of the forward gears, the lowest gear first.</summary>
	public required List<float> Gears { get; init; }
	/// <summary>How many times slower and stronger the gears for steep ground are. 1 for a vehicle without them.</summary>
	public float LowRange { get; init; } = 1;
	/// <summary>How many times harder the vehicle pulls from a standstill with its torque converter. 1 for one without it.</summary>
	public float Stall { get; init; } = 1;
	/// <summary>The share of the vehicle's weight that it takes to keep its tracks turning.</summary>
	public float RollingResistance { get; init; }
	/// <summary>Ratio of the gears between the gearbox and the wheels.</summary>
	public required float AxleRatio { get; init; }
	/// <summary>Whether the front wheels pull too.</summary>
	public bool FrontDrive { get; init; } = true;
	/// <summary>
	/// Radius of a tire of the real vehicle, or of the wheel that pulls its track, in inches. A model's are often bigger, and would gear
	/// the vehicle higher.
	/// </summary>
	public required float TyreRadius { get; init; }
	/// <summary>Top speed on the road, or in the water for a boat.</summary>
	public required float TopSpeed { get; init; }
	/// <summary>Top speed in reverse.</summary>
	public required float ReverseSpeed { get; init; }
	/// <summary>Width of the tightest circle that the outer front wheel goes around, in feet.</summary>
	public required float TurningCircle { get; init; }
	/// <summary>How hard the vehicle brakes, as a share of gravity.</summary>
	public required float Braking { get; init; }
	/// <summary>Size of the vehicle seen from ahead, times how badly the air flows around it, in square meters.</summary>
	public required float DragArea { get; init; }

	/// <summary>The water jets, the propeller or the tracks that push the vehicle in the water.</summary>
	public JetDrive Jets { get; init; }
	/// <summary>Whoever rows the boat.</summary>
	public Rowing Oars { get; init; }
	/// <summary>
	/// Top speed in the water of a vehicle that also runs on land, in miles per hour. <see cref="Jets"/> are what push it there.
	/// </summary>
	public float WaterSpeed { get; init; }
	/// <summary>Whether the vehicle only goes on water.</summary>
	bool IsBoat => Shape.Hull is not null && Shape.Tracks is null;

	/// <summary>
	/// Height of the roof in inches, for a vehicle with something thin that stands much higher. The camera's height goes by it.
	/// </summary>
	public float Roof { get; init; }
	/// <summary>Whether the vehicle has no roof, so that whoever rides next to the driver can hold their gun up.</summary>
	public bool IsOpen { get; init; }
	/// <summary>Where the driver sits.</summary>
	public required Seat Driver { get; init; }
	/// <summary>Where those who ride along sit.</summary>
	public Seat[] Passengers { get; init; } = [];
	/// <summary>
	/// What the turret does. Whoever sits at the vehicle's guns comes before the passengers, as the second and the third one to get in.
	/// </summary>
	public TurretDrive Turret { get; init; }
	/// <summary>What the guns out in the open do, one for each gun that the shape has.</summary>
	public MountDrive[] Mounts { get; init; } = [];
	/// <summary>Seats in a closed hold, for whoever presses use at <see cref="Hatch"/>.</summary>
	public Seat[] Inside { get; init; } = [];
	/// <summary>Box of the hatch behind the hold.</summary>
	public BBox Hatch { get; init; }
	/// <summary>Place of the left headlight. The right one mirrors it unless <see cref="OtherHeadlight"/> says otherwise.</summary>
	public required Vector3 Headlight { get; init; }
	/// <summary>Place of the right headlight.</summary>
	public Vector3? OtherHeadlight { get; init; }
	/// <summary>The end of the exhaust, or null for a model that has none.</summary>
	public Pipe? Exhaust { get; init; }
	/// <summary>Whether the vehicle has no lamps at all.</summary>
	public bool IsDark { get; init; }
	/// <summary>Whether the engine is a diesel, which sounds and smokes differently.</summary>
	public bool IsDiesel { get; init; }
	/// <summary>How many cylinders the engine has. It can be heard.</summary>
	public int Cylinders { get; init; } = 4;
	/// <summary>Whether each cylinder fires every time the engine goes around, instead of every other time. It can be heard.</summary>
	public bool IsTwoStroke { get; init; }
	/// <summary>
	/// Engine speed while the driver leaves the engine alone, in turns per minute. If this is 0, it is a share of <see cref="MaxRpm"/>.
	/// </summary>
	public float IdleRpm { get; init; }
	/// <summary>For a tractor, the middle of the plate that a semi-trailer lies on.</summary>
	public Vector3? FifthWheel { get; init; }
	/// <summary>What something that is towed carries, as players read it after its title.</summary>
	public string Load { get; init; }
	/// <summary>Mass of one wheel in kilograms.</summary>
	public float WheelMass { get; init; } = 40;
	/// <summary>How many times stiffer the springs are than those of a truck.</summary>
	public float Stiffness { get; init; } = 1;

	/// <summary>Whether the vehicle runs on wheels that can be seen.</summary>
	bool HasTyres => Shape.Tracks is null && Shape.Hull is null;

	/// <summary>Names of the Sandbox game's components that a vehicle is made of.</summary>
	const string Vehicle = "FourWheelVehicle", Camera = "VehicleCamera", Sounds = "VehicleSounds", Lights = "VehicleLights";
	/// <summary>
	/// The vehicle that the Sandbox game comes with. Its camera, its lamps and all its sounds but the engine's are used: the horn, the
	/// tires, and what it bumps into.
	/// </summary>
	const string Stock = "vehicles/buggy/buggy.prefab";

	/// <summary>Whether the game that is running has the components that a vehicle is driven with. Only the Sandbox game does.</summary>
	static bool CanDrive => Game.TypeLibrary.GetType<Component>( Vehicle ) is not null;
}
