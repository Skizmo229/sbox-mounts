namespace Source1.Mcv;

/// <summary>
/// A vehicle, trailer or gun to man: what the real one does, where people sit in it and what its guns do. <see cref="VehicleShape"/> says
/// where everything is on its model. The tables in Mounts/Mcv/Vehicles have one of these for each vehicle, and <see cref="VehicleBuilder"/>
/// makes the prefab from it. Speeds on land and water are in miles per hour, positions in inches on the vehicle.
/// </summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>Name of the vehicle's prefab.</summary>
	public required string Name { get; init; }
	/// <summary>Name that players see.</summary>
	public required string Title { get; init; }
	public required VehicleShape Shape { get; init; }
	/// <summary>
	/// Size of the vehicle in the spawn menu's picture, relative to filling it with the box around its model. That box has room for a gun
	/// or a drawbar to turn, so some vehicles are small in it.
	/// </summary>
	public float PictureZoom { get; init; } = ThumbnailView.VehicleZoom;
	/// <summary>Center of mass with nobody aboard.</summary>
	public required Vector3 MassCenter { get; init; }

	// Engine and gears.

	/// <summary>Power of all engines together.</summary>
	public required float Horsepower { get; init; }
	/// <summary>
	/// Share of the power that gets to the wheels. An engine's power is measured without what its fan, the gears and the axles take.
	/// </summary>
	public float DrivetrainEfficiency { get; init; } = 1;
	/// <summary>Engine speed of full power, which is also its limit.</summary>
	public required float MaxRpm { get; init; }
	/// <summary>Engine speed at the highest road speed that the manual allows in each gear.</summary>
	public required float ShiftRpm { get; init; }
	/// <summary>Engine speed while the driver leaves the engine alone. 0 for a share of <see cref="MaxRpm"/>.</summary>
	public float IdleRpm { get; init; }
	public bool IsDiesel { get; init; }
	public int Cylinders { get; init; } = 4;
	public bool IsTwoStroke { get; init; }
	/// <summary>Ratios of the forward gears, the lowest gear first.</summary>
	public List<float> Gears { get; init; } = [1];
	/// <summary>Ratio of the low range of a transfer case. 1 for a vehicle without one.</summary>
	public float LowRange { get; init; } = 1;
	/// <summary>How many times harder the vehicle pulls from a standstill with its torque converter. 1 for one without it.</summary>
	public float StallTorqueRatio { get; init; } = 1;
	/// <summary>Ratio of the gears between the gearbox and the wheels.</summary>
	public float AxleRatio { get; init; } = 1;
	/// <summary>Whether the "front" wheels pull too, which are the ones that steer.</summary>
	public bool HasFrontDrive { get; init; } = true;
	/// <summary>
	/// Radius of a tire of the real vehicle, or of the sprocket of its tracks. The model's wheels are often bigger, and would gear the
	/// vehicle higher. The default is the radius of those.
	/// </summary>
	public float DriveWheelRadius { get => _driveWheelRadius ?? Shape.WheelRadius; init => _driveWheelRadius = value; }
	readonly float? _driveWheelRadius;
	/// <summary>The end of the exhaust pipe, or null for a model that has none.</summary>
	public ExhaustPipe? Exhaust { get; init; }

	// Driving.

	/// <summary>On the road, or in the water for a boat.</summary>
	public required float TopSpeedMph { get; init; }
	public required float ReverseSpeedMph { get; init; }
	/// <summary>Top speed in the water of a vehicle that also runs on land. <see cref="Jets"/> push it there.</summary>
	public float WaterSpeedMph { get; init; }
	/// <summary>Diameter of the tightest circle of the outer front wheel.</summary>
	public required float TurningCircleFeet { get; init; }
	/// <summary>Deceleration by the brakes, as a share of gravity.</summary>
	public float Braking { get; init; }
	/// <summary>Drag of a tracked vehicle's running gear, as a share of its weight.</summary>
	public float RollingResistance { get; init; }
	/// <summary>Drag coefficient times frontal area, in square meters.</summary>
	public required float DragArea { get; init; }
	/// <summary>Mass of one wheel in kilograms.</summary>
	public float WheelMass { get; init; } = 40;
	/// <summary>Stiffness of the springs relative to those of a truck.</summary>
	public float SpringStiffnessScale { get; init; } = 1;
	/// <summary>The water jets, propeller or tracks that push the vehicle in the water.</summary>
	public JetDefinition Jets { get; init; }
	/// <summary>Whoever rows the boat.</summary>
	public RowingDefinition Oars { get; init; }
	/// <summary>For a vehicle with two wheels in a line.</summary>
	public BikeDefinition Bike { get; init; }
	/// <summary>For a tractor, the middle of the plate that a semi-trailer rests on.</summary>
	public Vector3? FifthWheel { get; init; }
	/// <summary>What a trailer or towed gun carries, as players read it after its title.</summary>
	public string Cargo { get; init; }

	// Crew. Gunners come before the passengers in the order of the seats.

	public required Seat Driver { get; init; }
	public Seat[] Passengers { get; init; } = [];
	/// <summary>Seats in a closed hold, for whoever presses use at <see cref="HoldHatch"/>.</summary>
	public Seat[] HoldSeats { get; init; } = [];
	/// <summary>Box of the hatch behind the hold.</summary>
	public BBox HoldHatch { get; init; }
	/// <summary>Whether the vehicle has no roof, so that whoever rides next to the driver can hold their gun up.</summary>
	public bool IsOpenTopped { get; init; }
	/// <summary>
	/// Height for the camera, for a vehicle with something thin that stands much higher than its roof. 0 for the top of the model.
	/// </summary>
	public float RoofHeight { get; init; }

	public TurretDefinition Turret { get; init; }
	/// <summary>The guns out in the open, in the order of the shape's.</summary>
	public MountDefinition[] Mounts { get; init; } = [];

	// Lights.

	/// <summary>The left headlight.</summary>
	public required Vector3 Headlight { get; init; }
	/// <summary>The right headlight. Null if it mirrors the left one.</summary>
	public Vector3? RightHeadlight { get; init; }
	public bool HasNoLights { get; init; }

	/// <summary>The end of an exhaust pipe.</summary>
	/// <param name="End">Center of the opening.</param>
	/// <param name="Direction">Direction that the pipe points in there.</param>
	public readonly record struct ExhaustPipe( Vector3 End, Vector3 Direction );

	/// <summary>Whether the vehicle only goes on water.</summary>
	internal bool IsBoat => Shape.Hull is not null && Shape.Tracks is null;
	/// <summary>Whether the vehicle runs on wheels that can be seen.</summary>
	internal bool HasTires => Shape.Tracks is null && Shape.Hull is null;
	internal bool HasEngine => Bike is not { IsPedalDriven: true } && Shape.Cyclo is null;

	/// <summary>The entity of the vehicle. A game without the Sandbox game's vehicle components only gets it parked.</summary>
	internal EntityDefinition CreateEntity( string mountName ) => new( mountName, EntityKind.Building, Name, Title, Shape.Whole.Path, null )
	{
		Build = p =>
		{
			var builder = new VehicleBuilder( this, p.Root, mountName );
			if ( VehicleBuilder.CanBuild ) builder.Build();
			else builder.BuildParked();
			(ThumbnailView.Vehicle with { Zoom = PictureZoom }).AddTo( p.Root );
		}
	};

	/// <summary>The entity of the vehicle's guns alone with their seats, to be put on something else. It isn't listed anywhere.</summary>
	internal EntityDefinition CreateGunEntity( string mountName ) => new( mountName, EntityKind.Building, Name, Title, Shape.Path, null )
	{
		Build = p => new VehicleBuilder( this, p.Root, mountName ).BuildGuns()
	};
}
