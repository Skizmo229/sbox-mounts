namespace Source1.Mcv;

/// <summary>Constants that the whole mount shares. Conversions of units are in <see cref="Units"/>.</summary>
static class McvMount
{
	/// <summary>What the mount's paths start with, as in mount://mcv/.</summary>
	internal const string Ident = "mcv";

	/// <summary>What rounds fall by, in inches per second squared. A little more than <see cref="Units.Gravity"/>.</summary>
	internal const float RoundGravity = 9.81f * Units.InchesPerMeter;
}
