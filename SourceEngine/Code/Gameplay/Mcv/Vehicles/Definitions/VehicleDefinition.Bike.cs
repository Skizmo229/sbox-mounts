namespace Source1.Mcv;

/// <summary>What a vehicle with two wheels in a line does that one with four doesn't.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>How a bike rides and what the facts say about it. <see cref="BikeShape"/> says where its parts are.</summary>
	public sealed record BikeDefinition
	{
		/// <summary>The facts' text about the power.</summary>
		public required string PowerFact { get; init; }
		/// <summary>The facts' text about the gears.</summary>
		public required string GearsFact { get; init; }
		/// <summary>The facts' text about what turns the rear wheel.</summary>
		public required string DriveFact { get; init; }
		/// <summary>Whether the rider pedals it, without an engine.</summary>
		public bool IsPedalDriven { get; init; }
		/// <summary>Turns of the cranks for each turn of the rear wheel.</summary>
		public float CrankRatio { get; init; } = 1;
		/// <summary>Watts that the rider adds to the engine with the pedals, up to the speed that their legs keep up with.</summary>
		public float PedalPower { get; init; }
		/// <summary>Where the rider's left ankle is on a bike without pedals. The right one mirrors it.</summary>
		public Vector3? LeftFootRest { get; init; }
		/// <summary>Where the rider's left ankle is when they put that foot on the ground.</summary>
		public required Vector3 FootDown { get; init; }
		/// <summary>Degrees that the rider leans forward from the hips.</summary>
		public float RiderTilt { get; init; } = 10;
		/// <summary>How much smoke the exhaust gives. A jeep's gives 1.</summary>
		public float SmokeScale { get; init; } = 0.5f;
		/// <summary>The furthest that the bike leans in a turn, in degrees.</summary>
		public float MaxLean { get; init; } = 40;
	}
}
