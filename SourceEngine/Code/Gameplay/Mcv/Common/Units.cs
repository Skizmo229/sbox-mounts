namespace Source1.Mcv;

/// <summary>Conversions from the engine's inches to the units that published numbers of vehicles and shells come in.</summary>
internal static class Units
{
	internal const float InchesPerMeter = 39.37f;
	internal const float MetersPerFoot = 0.3048f;
	internal const float MetersPerSecondPerMph = 0.44704f;
	internal const float InchesPerSecondPerMph = 17.6f;
	internal const float InchesPerSecondPerKnot = 20.254f;
	internal const float MphPerKnot = 1.1508f;
	internal const float KilometersPerMile = 1.609f;
	internal const float WattsPerHorsepower = 745.7f;
	/// <summary>In inches per second squared.</summary>
	internal const float Gravity = 386.1f;
	/// <summary>In kilograms per cubic meter.</summary>
	internal const float AirDensity = 1.2f;
	/// <summary>In kilograms per cubic meter.</summary>
	internal const float WaterDensity = 1000;
}
