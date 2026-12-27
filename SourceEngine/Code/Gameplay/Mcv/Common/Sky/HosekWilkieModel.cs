using System;

namespace Source1.Mcv;

/// <summary>Evaluates the Hosek-Wilkie sky model from its published tables (<see cref="HosekWilkieData"/>), as the game does.</summary>
internal static class HosekWilkieModel
{
	/// <summary>
	/// One number of the model, interpolated along a quintic Bezier curve by the sun's height, and linearly between the two albedos of the
	/// table and the two nearest whole turbidities.
	/// </summary>
	/// <param name="stride">How many numbers the table has for each control point.</param>
	/// <param name="index">Which of those numbers to compute.</param>
	/// <param name="turbidity">From 1 to 10.</param>
	/// <param name="albedo">From 0 to 1.</param>
	/// <param name="zenith">The sun's angle from straight up, in radians.</param>
	internal static float Evaluate( double[] data, int stride, int index, float turbidity, float albedo, float zenith )
	{
		// The model's parameter for the sun's height: the cube root of its share of a right angle.
		var t = Math.Pow( Math.Max( 1 - zenith * (2 / Math.PI), 0 ), 1.0 / 3 );
		int low = (int)turbidity, high;
		if ( low < 1 ) (low, high) = (1, 2);
		else if ( low > 10 ) (low, high) = (10, 10);
		else high = Math.Min( low + 1, 10 );
		var fraction = Math.Clamp( turbidity - low, 0, 1 );
		return (float)(((1 - albedo) * Bezier( 0, low ) + albedo * Bezier( 1, low )) * (1 - fraction)
			+ ((1 - albedo) * Bezier( 0, high ) + albedo * Bezier( 1, high )) * fraction);

		// The curve for an albedo of 0 or 1 and a turbidity from 1 to 10.
		double Bezier( int wholeAlbedo, int wholeTurbidity )
		{
			var at = wholeAlbedo * stride * 6 * 10 + stride * 6 * (wholeTurbidity - 1) + index;
			var r = 1 - t;
			return r * r * r * r * r * data[at]
				+ 5 * r * r * r * r * t * data[at + stride]
				+ 10 * r * r * r * t * t * data[at + 2 * stride]
				+ 10 * r * r * t * t * t * data[at + 3 * stride]
				+ 5 * r * t * t * t * t * data[at + 4 * stride]
				+ t * t * t * t * t * data[at + 5 * stride];
		}
	}
}
