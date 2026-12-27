using System;

namespace Source1.Mcv;

// What the sky and cloud shaders are given: the coefficients of the sky model, the sun's color, and the clouds' numbers.
partial class LiveSky
{
	public partial record struct SkySettings
	{
		static readonly float[] LuminanceWeights = [0.2126f, 0.7152f, 0.0722f];

		/// <summary>For the sky's material. The formulas of the sun's color are the game's own.</summary>
		internal readonly void Bind( Material material )
		{
			var sunCosine = Math.Max( SunDirection.z, 0.0001f );
			BindHosekWilkie( material, sunCosine );
			var sun = SunTint * GetSunColor( sunCosine );
			var height = MathF.Pow( sunCosine, 1.125f );
			material.Set( "SunColor",
				sun * new Vector3( 903 * height + 597, 770.5882f * height + 729.4117f, 1480.5883f * height + 19.411764f ) );
			material.Set( "SunDirection", SunDirection );
			material.Set( "SkyTint", new Vector4( SkyTint, Brightness ) );
			material.Set( "SkyParams", new Vector4( MathF.Sin( MoonSize.DegreeToRadian() ), Turbidity,
				MathF.Cos( SunSize.DegreeToRadian() ), StarsPitch.DegreeToRadian() ) );
			material.Set( "StarsTint", StarsTint );
			material.Set( "StarsPosition", StarsRotation );
			material.Set( "Haze", Haze );
			material.Set( "CloudBrightness", CloudBrightness );
			material.Set( "CloudsOn", 0f );
		}

		/// <summary>For the shader that draws the clouds.</summary>
		internal readonly void Bind( RenderAttributes attributes )
		{
			var sunCosine = Math.Max( SunDirection.z, 0.0001f );
			var height = MathF.Pow( sunCosine, 1.5f );
			attributes.Set( "LightDir", new Vector4( SunDirection, 0 ) );
			attributes.Set( "SunColor", new Vector4( SunTint * GetSunColor( Math.Max( sunCosine, 0.1f ) )
				* new Vector3( 0.602f * height + 0.398f, 0.5137255f * height + 0.4862745f, 0.9870588f * height + 0.01294118f ), 0 ) );
			attributes.Set( "Earth", new Vector4( EarthRadius, EarthRadius + CloudBaseHeight,
				EarthRadius + CloudBaseHeight + CloudLayerThickness, 0 ) );
			attributes.Set( "Samples", new Vector4( HorizonSamples, ZenithSamples, 0, 0 ) );
			attributes.Set( "TypePrecip", new Vector4( Coverage, CloudType, Precipitation, 0 ) );
			attributes.Set( "Lighting", new Vector4( Extinction, PhaseForward, PhaseBackward, 0 ) );
			attributes.Set( "TintAlpha", new Vector4( CloudsTint, CloudAlpha ) );
			var length = WindDirection.Length;
			var windHeading = length > 0 ? WindDirection / length : new Vector2( 0.7071068f, 0.7071068f );
			attributes.Set( "InitialOffset", new Vector4( windHeading.x, windHeading.y, 0, 0 ) );
			// The game's wind runs along both axes alike, whatever its direction. The direction only nudges where the clouds start.
			var wind = length * Math.Min( WindSpeed, 20 );
			attributes.Set( "MoveCutoff", new Vector4( wind, wind, Math.Min( WindSpeed, 20 ), CloudCutoff ) );
			attributes.Set( "NoiseScale", new Vector4( NoiseScale, DetailNoiseScale ) );
			attributes.Set( "WeatherScale", new Vector4( WeatherScale.x, WeatherScale.y, 0, 0 ) );
			attributes.Set( "Ambient", new Vector4( AmbientColor, AmbientBrightness ) );
		}

		/// <summary>By the model's own letters: A to I for each color channel, and the radiance Z that scales the sky.</summary>
		/// <param name="sunCosine">Cosine of the sun's angle from straight up, above 0.</param>
		readonly void BindHosekWilkie( Material material, float sunCosine )
		{
			var zenith = MathF.Acos( Math.Clamp( SunDirection.z, -1, 1 ) );
			var coefficients = new float[3, 9];
			var radiances = new float[3];
			var luminance = 0f;
			for ( var channel = 0; channel < 3; channel++ )
			{
				for ( var i = 0; i < 9; i++ )
					coefficients[channel, i] = HosekWilkieModel.Evaluate(
						HosekWilkieData.Coefficients[channel], 9, i, Turbidity, Albedo, zenith );
				radiances[channel] = HosekWilkieModel.Evaluate( HosekWilkieData.Radiances[channel], 1, 0, Turbidity, Albedo, zenith );
				// The game scales the sky by how bright it is straight toward the sun, and takes C one higher than the model does.
				float A = coefficients[channel, 0], B = coefficients[channel, 1], C = coefficients[channel, 2];
				float D = coefficients[channel, 3], F = coefficients[channel, 5], G = coefficients[channel, 6];
				float H = coefficients[channel, 7], I = coefficients[channel, 8];
				var chi = 2 / MathF.Pow( 1 + I * I - 2 * I, 1.5f );
				var atSun = (1 + A * MathF.Exp( B / (sunCosine + 0.01f) )) * (1 + C + D + F + G * chi + H * MathF.Sqrt( sunCosine ));
				luminance += LuminanceWeights[channel] * atSun * radiances[channel];
			}
			var names = new[] { "HosekA", "HosekB", "HosekC", "HosekD", "HosekE", "HosekF", "HosekG", "HosekH", "HosekI" };
			for ( var i = 0; i < 9; i++ )
				material.Set( names[i], new Vector3( coefficients[0, i], coefficients[1, i], coefficients[2, i] ) );
			material.Set( "HosekZ", new Vector3( radiances[0], radiances[1], radiances[2] ) / luminance );
		}

		/// <summary>
		/// At 16 heights from the horizon to straight up. The last row of the game's turbidity table, which every turbidity above one
		/// reads.
		/// </summary>
		static readonly Vector3[] SunColorTable =
		[
			new( 0f, 0f, 0f ), new( 1.43779f, 0f, 0.00738072f ), new( 36.6245f, 5.93644f, 0f ), new( 4568.17f, 1248.02f, 9.13028f ),
			new( 15473.4f, 5761.51f, 745.266f ), new( 32674.7f, 14616.6f, 3291.16f ), new( 54045.1f, 27313.1f, 8284.85f ),
			new( 77563.8f, 42764.4f, 15747.9f ), new( 101783f, 59900.8f, 25332.8f ), new( 125782f, 77874.7f, 36561.6f ),
			new( 149022f, 96078.4f, 48962f ), new( 171213f, 114101f, 62125.3f ), new( 192218f, 131678f, 75721.7f ),
			new( 211998f, 148648f, 89495.8f ), new( 230564f, 164920f, 103255f ), new( 247950f, 180437f, 116847f ),
		];

		/// <summary>The game's own: the hue from the table, at a brightness of 15 - 5 sqrt( height ).</summary>
		/// <param name="height">Cosine of the sun's angle from straight up.</param>
		static Vector3 GetSunColor( float height )
		{
			if ( height < 0 ) return Vector3.One;
			var position = Math.Clamp( height, 0, 0.999999f ) * 15;
			var column = (int)position;
			var color = Vector3.Lerp( SunColorTable[column], SunColorTable[Math.Min( column + 1, 15 )], position - column );
			var brightness = color.x * LuminanceWeights[0] + color.y * LuminanceWeights[1] + color.z * LuminanceWeights[2];
			return brightness > 0 ? color / brightness * (15 - 5 * MathF.Sqrt( height )) : Vector3.Zero;
		}
	}
}
