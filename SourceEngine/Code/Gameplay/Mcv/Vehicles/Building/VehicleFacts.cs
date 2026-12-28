using System;

namespace Source1.Mcv;

/// <summary>The facts about the real vehicle that <see cref="VehicleDisplay"/> shows, as headings and texts.</summary>
internal static class VehicleFacts
{
	/// <summary>For a weight in pounds that is rounded to ten of them.</summary>
	const float KilogramsPerTenPounds = 4.5359f;

	/// <summary>The facts about a vehicle, in the order that they are shown.</summary>
	internal static Dictionary<string, string> For( VehicleDefinition vehicle )
	{
		if ( vehicle.Bike is { } bike ) return ForBike( vehicle, bike );
		var facts = vehicle.Oars is { } oars ? ForRowingBoat( vehicle, oars )
			: vehicle.Jets is { } jets && vehicle.IsBoat ? ForMotorBoat( vehicle, jets )
			: ForLandVehicle( vehicle );
		if ( vehicle.Shape.Cyclo is not null )
		{
			facts["Power"] = "What its rider's legs have";
			facts["Gears"] = "One, with a freewheel";
			facts["Drive"] = "Rear wheel, by a chain";
		}
		if ( vehicle.WaterSpeedMph > 0 && vehicle.Jets is { } swimming )
		{
			var speed = vehicle.WaterSpeedMph;
			facts["In water"] = $"{speed:0.#} mph ({speed * Units.KilometersPerMile:0.#} km/h), {swimming.DriveFact ?? "water jets"}";
		}
		foreach ( var mount in vehicle.Mounts )
		{
			var gun = mount.MainGun;
			facts[mount.Name] = $"{gun.Title}, {gun.Capacity:N0} {(gun.BlastRadius > 0 ? "shells" : "rounds")}";
			if ( gun.RoundsPerLoad == 1 ) AddReloadTime( facts, mount.Name, $"{gun.ReloadTime:0.#} s" );
		}
		if ( vehicle.Turret is { } turret ) AddTurret( facts, turret, vehicle.Shape.Turret );
		return facts;
	}

	static Dictionary<string, string> ForLandVehicle( VehicleDefinition vehicle ) => new()
	{
		["Power"] = $"{vehicle.Horsepower:0} hp at {vehicle.MaxRpm:N0} rpm",
		["Weight"] = GetWeight( vehicle ),
		["Top speed"] = GetSpeed( vehicle.TopSpeedMph ),
		["In reverse"] = GetSpeed( vehicle.ReverseSpeedMph ),
		["Gears"] = $"{vehicle.Gears.Count} forward, 1 reverse{(vehicle.LowRange > 1 ? ", low range" : "")}",
		["Drive"] = vehicle.Shape.Tracks is not null ? "Tracks"
			: !vehicle.HasFrontDrive ? "Rear wheels"
			: vehicle.Shape.TandemSpacing > 0 ? "All six wheels" : "All four wheels",
		["Turning circle"] = GetTurningCircle( vehicle )
	};

	static Dictionary<string, string> ForBike( VehicleDefinition vehicle, VehicleDefinition.BikeDefinition bike ) => new()
	{
		["Power"] = bike.PowerFact,
		["Weight"] = GetWeight( vehicle ),
		["Top speed"] = GetSpeed( vehicle.TopSpeedMph ),
		["Gears"] = bike.GearsFact,
		["Drive"] = bike.DriveFact,
		["Turning circle"] = GetTurningCircle( vehicle )
	};

	static Dictionary<string, string> ForMotorBoat( VehicleDefinition vehicle, VehicleDefinition.JetDefinition jets ) => new()
	{
		["Power"] = $"{jets.EngineCount} x {vehicle.Horsepower / jets.EngineCount:0} hp at {vehicle.MaxRpm:N0} rpm",
		["Weight"] = GetWeight( vehicle ),
		["Top speed"] = $"{vehicle.TopSpeedMph / Units.MphPerKnot:0.#} knots ({vehicle.TopSpeedMph:0} mph)",
		["Drive"] = jets.DriveFact ?? $"{jets.EngineCount} water jets",
		["Stopping"] = jets.StoppingFact,
		["Turning"] = jets.TurningFact,
		["Draft"] = GetDraft( jets.DraftFeet )
	};

	static Dictionary<string, string> ForRowingBoat( VehicleDefinition vehicle, VehicleDefinition.RowingDefinition oars ) => new()
	{
		["Rowed by"] = "One standing at the stern, with two crossed oars",
		["Power"] = $"About {oars.PowerWatts:0} W ({oars.PowerWatts / Units.WattsPerHorsepower:0.0#} hp), "
			+ $"{oars.StrokeRate:0} strokes a minute",
		["Weight"] = GetWeight( vehicle ),
		["Top speed"] = $"{vehicle.TopSpeedMph / Units.MphPerKnot:0.#} knots ({vehicle.TopSpeedMph:0.#} mph)",
		["Stopping"] = "Within its length, holding water",
		["Turning"] = "Where it is, one oar backwards",
		["Draft"] = GetDraft( oars.DraftFeet )
	};

	/// <summary>Adds the facts about a turret and its main gun.</summary>
	static void AddTurret( Dictionary<string, string> facts, VehicleDefinition.TurretDefinition turret, TurretShape shape )
	{
		var gun = turret.MainGun;
		facts["Main gun"] = $"{gun.Title}, {gun.Capacity} {(gun.FlameReach > 0 ? "gallons" : "shells")}";
		if ( gun.FlameReach > 0 ) facts["Burns for"] = $"{gun.Capacity / gun.FireRate:0} s";
		else if ( shape.Muzzles.Length > 0 )
			AddReloadTime( facts, "Main gun", $"{gun.ReloadTime:0.#} s for all {gun.RoundsPerLoad}" );
		else if ( gun.RoundsPerLoad == 1 ) AddReloadTime( facts, "Main gun", $"{gun.ReloadTime:0.#} s" );
		else facts["Rate of fire"] = $"{gun.FireRate * 60:0} a minute";
		var traverseArc = turret.YawRange.y - turret.YawRange.x;
		facts["Turret"] = traverseArc >= 360
			? $"{360 / turret.TraverseSpeed:0} s to go round"
			: $"{traverseArc / turret.TraverseSpeed:0} s across its {traverseArc:0} degrees";
	}

	/// <summary>
	/// Adds how long a gun takes to load, below the gun itself. The heading only says which gun it is if another one has the plain heading.
	/// </summary>
	static void AddReloadTime( Dictionary<string, string> facts, string gunName, string time )
	{
		const string heading = "Reloading";
		facts[facts.ContainsKey( heading ) ? $"{heading} ({gunName})" : heading] = time;
	}

	static string GetWeight( VehicleDefinition vehicle ) =>
		$"{MathF.Round( vehicle.Shape.Mass / KilogramsPerTenPounds ) * 10:N0} lb ({vehicle.Shape.Mass:N0} kg)";

	static string GetSpeed( float mph ) => $"{mph:0} mph ({mph * Units.KilometersPerMile:0} km/h)";

	static string GetTurningCircle( VehicleDefinition vehicle ) =>
		$"{vehicle.TurningCircleFeet:0} ft ({vehicle.TurningCircleFeet * Units.MetersPerFoot:0.0} m)";

	static string GetDraft( float feet ) => $"{feet:0.#} ft ({feet * Units.MetersPerFoot:0.0} m)";
}
