using System;

namespace Source1.Mcv;

// What the sky and cloud shaders are given: the Hosek-Wilkie sky model worked out for the settings, the sun's color, and the clouds'
// numbers.
partial class LiveSky
{
	public partial record struct Settings
	{
		/// <summary>How much red, green and blue each count toward brightness.</summary>
		static readonly float[] Luminance = [0.2126f, 0.7152f, 0.0722f];

		/// <summary>Sets the inputs of the sky's material.</summary>
		internal readonly void Bind( Material material )
		{
			var cosine = Math.Max( SunDirection.z, 0.0001f );
			BindHosekWilkie( material, cosine );
			var sun = SunTint * SunTable( cosine );
			var height = MathF.Pow( cosine, 1.125f );
			material.Set( "SunColor",
				sun * new Vector3( 903 * height + 597, 770.5882f * height + 729.4117f, 1480.5883f * height + 19.411764f ) );
			material.Set( "SunDirection", SunDirection );
			material.Set( "SkyTint", new Vector4( SkyTint, Brightness ) );
			material.Set( "SkyParams", new Vector4( MathF.Sin( MoonSize.DegreeToRadian() ), Turbidity,
				MathF.Cos( SunSize.DegreeToRadian() ), Pitch.DegreeToRadian() ) );
			material.Set( "StarsTint", StarsTint );
			material.Set( "StarsPosition", StarsPosition );
			material.Set( "Haze", Haze );
			material.Set( "CloudBrightness", LayerBrightness );
			material.Set( "CloudsOn", 0f );
		}

		/// <summary>Sets the inputs of the shader that draws the clouds.</summary>
		internal readonly void Bind( RenderAttributes attributes )
		{
			var cosine = Math.Max( SunDirection.z, 0.0001f );
			var height = MathF.Pow( cosine, 1.5f );
			attributes.Set( "LightDir", new Vector4( SunDirection, 0 ) );
			attributes.Set( "SunColor", new Vector4( SunTint * SunTable( Math.Max( cosine, 0.1f ) )
				* new Vector3( 0.602f * height + 0.398f, 0.5137255f * height + 0.4862745f, 0.9870588f * height + 0.01294118f ), 0 ) );
			attributes.Set( "Earth", new Vector4( EarthRadius, EarthRadius + StartHeight, EarthRadius + StartHeight + LayerHeight, 0 ) );
			attributes.Set( "Samples", new Vector4( MinSamples, MaxSamples, 0, 0 ) );
			attributes.Set( "TypePrecip", new Vector4( Coverage, CloudType, Precipitation, 0 ) );
			attributes.Set( "Lighting", new Vector4( Extinction, PhaseForward, PhaseBackward, 0 ) );
			attributes.Set( "TintAlpha", new Vector4( CloudsTint, CloudAlpha ) );
			var length = Direction.Length;
			var toward = length > 0 ? Direction / length : new Vector2( 0.7071068f, 0.7071068f );
			attributes.Set( "InitialOffset", new Vector4( toward.x, toward.y, 0, 0 ) );
			// The game's wind runs along both axes alike, whatever its direction. The direction only nudges where the clouds start
			var wind = length * Math.Min( Speed, 20 );
			attributes.Set( "MoveCutoff", new Vector4( wind, wind, Math.Min( Speed, 20 ), Cutoff ) );
			attributes.Set( "NoiseScale", new Vector4( NoiseScale, CurlScale ) );
			attributes.Set( "WeatherScale", new Vector4( WeatherScale.x, WeatherScale.y, 0, 0 ) );
			attributes.Set( "Ambient", new Vector4( AmbientColor, AmbientBrightness ) );
		}

		/// <summary>
		/// Sets the coefficients of the Hosek-Wilkie sky model: A to I for each color channel, and the radiance Z that scales the sky. The
		/// letters are the model's own.
		/// </summary>
		/// <param name="material">The sky's material.</param>
		/// <param name="cosine">Cosine of the sun's angle from straight up, above 0.</param>
		readonly void BindHosekWilkie( Material material, float cosine )
		{
			var zenith = MathF.Acos( Math.Clamp( SunDirection.z, -1, 1 ) );
			var config = new float[3, 9];
			var radiance = new float[3];
			var luminance = 0f;
			for ( var channel = 0; channel < 3; channel++ )
			{
				for ( var i = 0; i < 9; i++ )
					config[channel, i] = Cook( HosekWilkieData.Coefficients[channel], 9, i, Turbidity, Albedo, zenith );
				radiance[channel] = Cook( HosekWilkieData.Radiances[channel], 1, 0, Turbidity, Albedo, zenith );
				// The game scales the sky by how bright it is straight toward the sun, and takes C one higher than the model does
				float A = config[channel, 0], B = config[channel, 1], C = config[channel, 2], D = config[channel, 3];
				float F = config[channel, 5], G = config[channel, 6], H = config[channel, 7], I = config[channel, 8];
				var chi = 2 / MathF.Pow( 1 + I * I - 2 * I, 1.5f );
				var atSun = (1 + A * MathF.Exp( B / (cosine + 0.01f) )) * (1 + C + D + F + G * chi + H * MathF.Sqrt( cosine ));
				luminance += Luminance[channel] * atSun * radiance[channel];
			}
			var names = new[] { "HosekA", "HosekB", "HosekC", "HosekD", "HosekE", "HosekF", "HosekG", "HosekH", "HosekI" };
			for ( var i = 0; i < 9; i++ )
				material.Set( names[i], new Vector3( config[0, i], config[1, i], config[2, i] ) );
			material.Set( "HosekZ", new Vector3( radiance[0], radiance[1], radiance[2] ) / luminance );
		}

		/// <summary>
		/// Works out one number of the Hosek-Wilkie model from its published tables, as the game does. It goes along a quintic Bezier curve
		/// by the sun's height (as a share of a right angle, to the power of a third), and in a straight line between the two albedos and
		/// the two nearest whole turbidities.
		/// </summary>
		/// <param name="data">One of the tables of <see cref="HosekWilkieData"/>.</param>
		/// <param name="stride">How many numbers the table has for each point of a curve.</param>
		/// <param name="index">Which of those numbers to work out.</param>
		/// <param name="turbidity">How hazy the air is, from 1 to 10.</param>
		/// <param name="albedo">How much light the ground gives back, from 0 to 1.</param>
		/// <param name="zenith">The sun's angle from straight up, in radians.</param>
		static float Cook( double[] data, int stride, int index, float turbidity, float albedo, float zenith )
		{
			var s = Math.Pow( Math.Max( 1 - zenith * (2 / Math.PI), 0 ), 1.0 / 3 );
			int low = (int)turbidity, high;
			if ( low < 1 ) (low, high) = (1, 2);
			else if ( low > 10 ) (low, high) = (10, 10);
			else high = Math.Min( low + 1, 10 );
			var fraction = Math.Clamp( turbidity - low, 0, 1 );

			// The curve for one of the two albedos in the table, 0 and 1, at a whole turbidity from 1 to 10
			double Bezier( int block, int whole )
			{
				var at = block * stride * 6 * 10 + stride * 6 * (whole - 1) + index;
				var r = 1 - s;
				return r * r * r * r * r * data[at]
					+ 5 * r * r * r * r * s * data[at + stride]
					+ 10 * r * r * r * s * s * data[at + 2 * stride]
					+ 10 * r * r * s * s * s * data[at + 3 * stride]
					+ 5 * r * s * s * s * s * data[at + 4 * stride]
					+ s * s * s * s * s * data[at + 5 * stride];
			}
			return (float)(((1 - albedo) * Bezier( 0, low ) + albedo * Bezier( 1, low )) * (1 - fraction)
				+ ((1 - albedo) * Bezier( 0, high ) + albedo * Bezier( 1, high )) * fraction);
		}

		/// <summary>
		/// The colors of the game's sun at 16 heights from the horizon to straight up. This is the last row of the game's turbidity table,
		/// which every turbidity above one reads.
		/// </summary>
		static readonly Vector3[] SunRow =
		[
			new( 0f, 0f, 0f ), new( 1.43779f, 0f, 0.00738072f ), new( 36.6245f, 5.93644f, 0f ), new( 4568.17f, 1248.02f, 9.13028f ),
			new( 15473.4f, 5761.51f, 745.266f ), new( 32674.7f, 14616.6f, 3291.16f ), new( 54045.1f, 27313.1f, 8284.85f ),
			new( 77563.8f, 42764.4f, 15747.9f ), new( 101783f, 59900.8f, 25332.8f ), new( 125782f, 77874.7f, 36561.6f ),
			new( 149022f, 96078.4f, 48962f ), new( 171213f, 114101f, 62125.3f ), new( 192218f, 131678f, 75721.7f ),
			new( 211998f, 148648f, 89495.8f ), new( 230564f, 164920f, 103255f ), new( 247950f, 180437f, 116847f ),
		];

		/// <summary>The game's sun color by the sun's height: the hue from the table, at a brightness of 15 - 5 sqrt( height ).</summary>
		/// <param name="height">Cosine of the sun's angle from straight up.</param>
		static Vector3 SunTable( float height )
		{
			if ( height < 0 ) return Vector3.One;
			var position = Math.Clamp( height, 0, 0.999999f ) * 15;
			var column = (int)position;
			var color = Vector3.Lerp( SunRow[column], SunRow[Math.Min( column + 1, 15 )], position - column );
			var brightness = color.x * Luminance[0] + color.y * Luminance[1] + color.z * Luminance[2];
			return brightness > 0 ? color / brightness * (15 - 5 * MathF.Sqrt( height )) : Vector3.Zero;
		}
	}
}
