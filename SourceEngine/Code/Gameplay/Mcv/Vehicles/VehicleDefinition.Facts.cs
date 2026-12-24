using System;

namespace Source1.Mcv;

/// <summary>What <see cref="VehicleDisplay"/> tells the crew about the real vehicle.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>One knot in miles per hour.</summary>
	const float Knot = 1.1508f;

	/// <summary>The facts, in the order that they are shown in.</summary>
	Dictionary<string, string> Facts
	{
		get
		{
			var facts = Oars is not null ? RowingFacts( Oars ) : Jets is not null && IsBoat ? BoatFacts( Jets ) : RoadFacts();
			if ( WaterSpeed > 0 && Jets is { } swimming )
				facts["In water"] = $"{WaterSpeed:0.#} mph ({WaterSpeed * 1.609f:0.#} km/h), {swimming.Kind ?? "water jets"}";
			foreach ( var (name, gun) in Mounts.Select( mount => (mount.Name, mount.Main) ) )
			{
				facts[name] = $"{gun.Title}, {gun.Capacity:N0} {(gun.BlastRadius > 0 ? "shells" : "rounds")}";
				if ( gun.Load == 1 ) facts["Reloading"] = $"{gun.LoadTime:0.#} s";
			}
			if ( Turret is not null ) AddTurretFacts( facts );
			return facts;
		}
	}

	/// <summary>The weight in pounds, rounded to ten of them, and in kilograms.</summary>
	string WeightFact => $"{MathF.Round( Shape.Mass / 4.5359f ) * 10:N0} lb ({Shape.Mass:N0} kg)";

	/// <summary>The top speed in miles and kilometers per hour.</summary>
	string TopSpeedFact => $"{TopSpeed:0} mph ({TopSpeed * 1.609f:0} km/h)";

	/// <summary>The turning circle in feet and meters.</summary>
	string TurningCircleFact => $"{TurningCircle:0} ft ({TurningCircle * 0.3048f:0.0} m)";

	/// <summary>The facts about a vehicle that runs on land.</summary>
	Dictionary<string, string> RoadFacts() => new()
	{
		["Power"] = $"{Horsepower:0} hp at {MaxRpm:N0} rpm",
		["Weight"] = WeightFact,
		["Top speed"] = TopSpeedFact,
		["In reverse"] = $"{ReverseSpeed:0} mph ({ReverseSpeed * 1.609f:0} km/h)",
		["Gears"] = $"{Gears.Count} forward, 1 reverse{(LowRange > 1 ? ", low range" : "")}",
		["Drive"] = Shape.Tracks is not null ? "Tracks"
			: !FrontDrive ? "Rear wheels"
			: Shape.Tandem > 0 ? "All six wheels" : "All four wheels",
		["Turning circle"] = TurningCircleFact
	};

	/// <summary>The facts about a boat with engines.</summary>
	Dictionary<string, string> BoatFacts( JetDrive jets ) => new()
	{
		["Power"] = $"{jets.Engines} x {Horsepower / jets.Engines:0} hp at {MaxRpm:N0} rpm",
		["Weight"] = WeightFact,
		["Top speed"] = $"{TopSpeed / Knot:0.#} knots ({TopSpeed:0} mph)",
		["Drive"] = jets.Kind ?? $"{jets.Engines} water jets",
		["Stopping"] = jets.Stopping,
		["Turning"] = jets.Turning,
		["Draft"] = $"{jets.Draft:0.#} ft ({jets.Draft * 0.3048f:0.0} m)"
	};

	/// <summary>The facts about a boat that is rowed.</summary>
	Dictionary<string, string> RowingFacts( Rowing oars ) => new()
	{
		["Rowed by"] = "One standing at the stern, with two crossed oars",
		["Power"] = $"About {oars.Watts:0} W ({oars.Watts / 745.7f:0.0#} hp), {oars.StrokeRate:0} strokes a minute",
		["Weight"] = WeightFact,
		["Top speed"] = $"{TopSpeed / Knot:0.#} knots ({TopSpeed:0.#} mph)",
		["Stopping"] = "Within its length, holding water",
		["Turning"] = "Where it is, one oar backwards",
		["Draft"] = $"{oars.Draft:0.#} ft ({oars.Draft * 0.3048f:0.0} m)"
	};

	/// <summary>Adds the facts about the turret and its main gun.</summary>
	void AddTurretFacts( Dictionary<string, string> facts )
	{
		var (turret, gun) = (Turret, Turret.Main);
		facts["Main gun"] = $"{gun.Title}, {gun.Capacity} {(gun.FlameReach > 0 ? "gallons" : "shells")}";
		if ( gun.FlameReach > 0 ) facts["Burns for"] = $"{gun.Capacity / gun.FireRate:0} s";
		else if ( Shape.Turret.Muzzles.Length > 0 ) facts["Reloading"] = $"{gun.LoadTime:0.#} s for all {gun.Load}";
		else if ( gun.Load == 1 ) facts["Reloading"] = $"{gun.LoadTime:0.#} s";
		else facts["Rate of fire"] = $"{gun.FireRate * 60:0} a minute";
		var across = turret.Yaw.y - turret.Yaw.x;
		facts["Turret"] = across >= 360
			? $"{360 / turret.TurnSpeed:0} s to go round"
			: $"{across / turret.TurnSpeed:0} s across its {across:0} degrees";
	}
}
