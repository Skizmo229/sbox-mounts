using System;

namespace Source1.Mcv;

/// <summary>A piece of a hull's bottom that <see cref="VehicleHull"/> works out the forces of the water for, in meters.</summary>
/// <param name="Normal">Points out of the hull.</param>
/// <param name="ProjectedArea">Area seen from straight below.</param>
/// <param name="SlantFactor">Real area divided by the projected one.</param>
/// <param name="Height">From its lowest to its highest point.</param>
/// <param name="SectionIndex">The cross section that it lies around.</param>
internal readonly record struct HullPanel(
	Vector3 Center, Vector3 Normal, float ProjectedArea, float SlantFactor, float Height, int SectionIndex )
{
	/// <summary>Cuts the bottom into two panels on each side of the keel for every cross section.</summary>
	internal static IEnumerable<HullPanel> Cut( List<Vector4> sections )
	{
		// The first and the last section reach this far past where they were measured, in inches.
		const float EndExtension = 9;
		for ( var i = 0; i < sections.Count; i++ )
		{
			HullSection section = sections[i];
			HullSection aft = sections[Math.Max( i - 1, 0 )];
			HullSection ahead = sections[Math.Min( i + 1, sections.Count - 1 )];
			var front = i == sections.Count - 1 ? section.X + EndExtension : (section.X + ahead.X) / 2;
			var back = i == 0 ? section.X - EndExtension : (section.X + aft.X) / 2;
			var length = front - back;
			var deadriseSlope = (section.ChineHeight - section.KeelHeight) / section.HalfWidth;
			foreach ( var side in new[] { 1, -1 } )
				foreach ( var fraction in new[] { 0.25f, 0.75f } )
				{
					var foreAftSlope = MathX.Lerp( ahead.KeelHeight - aft.KeelHeight, ahead.ChineHeight - aft.ChineHeight, fraction )
						/ (ahead.X - aft.X);
					var outward = new Vector3( foreAftSlope, deadriseSlope * side, -1 );
					var center = new Vector3(
						section.X, section.HalfWidth * fraction * side, MathX.Lerp( section.KeelHeight, section.ChineHeight, fraction ) );
					var height = (section.ChineHeight - section.KeelHeight) / 2 + MathF.Abs( foreAftSlope ) * length / 2;
					yield return new(
						Center: center / Units.InchesPerMeter,
						Normal: outward.Normal,
						ProjectedArea: length * section.HalfWidth / 2 / (Units.InchesPerMeter * Units.InchesPerMeter),
						SlantFactor: outward.Length,
						Height: height / Units.InchesPerMeter,
						SectionIndex: i );
				}
		}
	}

	/// <summary>Mean depth of the wetted part, or 0 for a dry panel.</summary>
	/// <param name="centerDepth">Depth of the panel's center. Negative above the water.</param>
	internal float SubmergedDepth( float centerDepth )
	{
		var half = Height / 2;
		if ( centerDepth >= half ) return centerDepth;
		return centerDepth <= -half ? 0 : (centerDepth + half) * (centerDepth + half) / (2 * Height);
	}
}
