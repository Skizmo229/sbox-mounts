namespace Source1.Mcv;

/// <summary>What pushes a boat or a swimming vehicle through the water.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>Water jets, or a propeller or tracks that push like them. <see cref="HullShape"/> says where they are.</summary>
	public sealed record JetDefinition
	{
		public required int EngineCount { get; init; }
		/// <summary>Water that all jets move together at full power, in cubic meters per second.</summary>
		public required float PumpFlow { get; init; }
		/// <summary>Share of the engines' power that ends up in that water.</summary>
		public required float PumpEfficiency { get; init; }
		/// <summary>Degrees that the jets turn to steer.</summary>
		public required float MaxDeflection { get; init; }
		/// <summary>Share of the thrust that is left going astern.</summary>
		public float AsternThrustFraction { get; init; } = 0.45f;
		/// <summary>Whether a steering key by itself turns the boat where it is.</summary>
		public bool CanTurnInPlace { get; init; } = true;
		/// <summary>Draft of the real boat with all its load.</summary>
		public required float DraftFeet { get; init; }
		/// <summary>The facts' text about what drives the boat. Null for water jets.</summary>
		public string DriveFact { get; init; }
		/// <summary>The facts' text about how the boat stops.</summary>
		public string StoppingFact { get; init; } = "A few boat lengths";
		/// <summary>The facts' text about how the boat turns.</summary>
		public string TurningFact { get; init; } = "In its own length";
	}

	/// <summary>The oars of a boat, and whoever rows them. <see cref="OarShape"/> says where they are.</summary>
	public sealed record RowingDefinition
	{
		/// <summary>Power that the rower can keep up.</summary>
		public required float PowerWatts { get; init; }
		/// <summary>Strokes per minute that this power takes.</summary>
		public required float StrokeRate { get; init; }
		/// <summary>Degrees that the oars swing back and forth in a stroke.</summary>
		public float Sweep { get; init; } = 15;
		/// <summary>Degrees that the oars tip to lift the blades out of the water.</summary>
		public float Lift { get; init; } = 11;
		/// <summary>Draft of the real boat with all its load.</summary>
		public required float DraftFeet { get; init; }
	}
}
