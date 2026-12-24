using System;

namespace Source1.Mcv;

partial class LiveSky
{
	/// <summary>Puts a live sky on the map's sky when its env_sky draws one: the computed sky, with clouds unless they are turned off.</summary>
	internal static LiveSky Attach( SourceGameMount host, GameObject sky, SkyBox2D box, BspFile bsp, string contentRoot )
	{
		var entity = bsp.Entities.FirstOrDefault( e => e.Get( "classname" ) == "env_sky" );
		if ( entity is null || entity.Integer( "skytype" ) != 0 ) return null;
		var component = sky.AddComponent<LiveSky>();
		component.Sky = Settings.Read( entity, bsp, host, contentRoot );
		component.MountIdent = host.Ident;
		component.ContentRoot = contentRoot;
		return component;
	}

	Texture Load( SourceGameMount host, string path, bool linear )
	{
		var source = host.GetSourceTexture( VmtFile.NormalizePath( path, ".vtf" ), ContentRoot );
		return linear ? source.GetLinearSprite() : source.GetFrame( 0 );
	}

	/// <summary>One of the game's 3D noise textures, which the mount's texture loader leaves out, with all its mips.</summary>
	Texture LoadVolume( SourceGameMount host, string path )
	{
		var vtf = host.GetSourceTexture( VmtFile.NormalizePath( path, ".vtf" ), ContentRoot ).ReadTexture( 0 );
		var (width, height, depth) = (vtf.Header.Width, vtf.Header.Height, vtf.ZSliceCount);
		var mips = vtf.MipmapCount;
		var size = 0;
		for ( var mip = 0; mip < mips; mip++ )
			size += Math.Max( 1, width >> mip ) * Math.Max( 1, height >> mip ) * Math.Max( 1, depth >> mip ) * 4;
		var data = new byte[size];
		var at = 0;
		// Smallest mip first, as the texture builders take them
		for ( var mip = mips - 1; mip >= 0; mip-- )
			for ( var z = 0; z < Math.Max( 1, depth >> mip ); z++ )
			{
				var pixels = vtf.GetHiResPixelData( mip, 0, 0, z );
				var count = Math.Max( 1, width >> mip ) * Math.Max( 1, height >> mip ) * 4;
				var target = data.AsSpan( at, count );
				switch ( vtf.Header.HiResFormat )
				{
					case VtfFormat.RGBA8888:
						pixels.CopyTo( target );
						break;
					case VtfFormat.BGRA8888:
						for ( var i = 0; i < count; i += 4 )
						{
							target[i] = pixels[i + 2]; target[i + 1] = pixels[i + 1]; target[i + 2] = pixels[i]; target[i + 3] = pixels[i + 3];
						}
						break;
					default:
						VtfFile.ConvertPixels( pixels, target, vtf.Header.HiResFormat );
						break;
				}
				at += count;
			}
		return Texture.CreateVolume( width, height, depth, ImageFormat.RGBA8888_LINEAR ).WithName( $"{path}.volume" )
			.WithMips( mips ).WithData( data ).WithStaticUsage().Finish()
			?? throw new InvalidDataException( $"{path}: could not create the volume texture." );
	}

	/// <summary>An env_sky's values, as the game hands them to its sky and cloud passes.</summary>
	public record struct Settings
	{
		public Vector3 SunDirection { get; set; }
		public float Turbidity { get; set; }
		public float Albedo { get; set; }
		public float Brightness { get; set; }
		public float SunSize { get; set; }
		public float MoonSize { get; set; }
		public float Pitch { get; set; }
		/// <summary>The turns that bring the moon overhead, in radians, for a map that shows it.</summary>
		public Vector3 MoonPosition { get; set; }
		public Vector3 MoonDirection { get; set; }
		public string MoonPath { get; set; }
		public Vector3 SkyTint { get; set; }
		public Vector3 SunTint { get; set; }
		public Vector3 StarsTint { get; set; }
		public Vector3 StarsPosition { get; set; }
		public string StarsPath { get; set; }
		public Vector4 Haze { get; set; }
		public bool Clouds { get; set; }
		public float Coverage { get; set; }
		public float CloudType { get; set; }
		public float Precipitation { get; set; }
		public float Extinction { get; set; }
		public float EarthRadius { get; set; }
		public float StartHeight { get; set; }
		public float LayerHeight { get; set; }
		public float Cutoff { get; set; }
		public float PhaseForward { get; set; }
		public float PhaseBackward { get; set; }
		public float CurlScale { get; set; }
		public float WorldCameraScale { get; set; }
		/// <summary>How fast the clouds change: the game scales its clock by it, so a map without one keeps them still.</summary>
		public float SimulationScale { get; set; }
		public float MinSamples { get; set; }
		public float MaxSamples { get; set; }
		public float HazeExponent { get; set; }
		public float AmbientBrightness { get; set; }
		public float CloudAlpha { get; set; }
		public float LayerBrightness { get; set; }
		public float Speed { get; set; }
		public Vector2 WeatherScale { get; set; }
		public Vector2 Direction { get; set; }
		public Vector3 NoiseScale { get; set; }
		public Vector3 AmbientColor { get; set; }
		public Vector3 CloudsTint { get; set; }
		public string WeatherPath { get; set; }

		internal static Settings Read( MapEntity e, BspFile bsp, SourceGameMount host, string contentRoot )
		{
			var s = new Settings();
			// The game always aims the sun by the env_sky's own angles: its uselightenvangles key is read into nothing
			var angles = e.Angles;
			s.SunDirection = -angles.Forward;
			s.Turbidity = e.Number( "turbidity", 4 );
			s.Albedo = e.Number( "albedo", 0.1f );
			s.Brightness = e.Number( "brightness", 1 );
			s.SkyTint = Rgb( Color( e, "skytint", 255 ) );
			s.SunTint = Scaled( Color( e, "suntint", 255 ) );
			s.SunSize = e.Number( "sunsize", 0.53f );
			s.MoonSize = e.Number( "moonsize", 0.48f );
			s.Pitch = MathF.Abs( angles.pitch );
			s.MoonPosition = e.Vector( "moonposition" ) * (MathF.PI / 180);
			s.MoonDirection = e.Vector( "moondirection" ) * (MathF.PI / 180);
			s.MoonPath = (e.Integer( "spawnflags" ) & 8) != 0 ? e.Get( "moontexturepath", "sky/moontexture" ) : null;
			s.StarsTint = Scaled( Color( e, "starstint", 255 ) );
			s.StarsPosition = e.Vector( "starsposition" );
			s.StarsPath = e.Get( "starstexpath" );
			s.HazeExponent = e.Number( "cloudhazescale", 1 );
			s.Coverage = e.Number( "cloudcoverage", 0.5f );
			s.CloudType = e.Number( "cloudtype", 1 );
			s.Precipitation = e.Number( "cloudprecipitation", 1 );
			s.Extinction = e.Number( "cloudextinction", 1 );
			s.EarthRadius = e.Number( "earthradius", 128000 );
			s.StartHeight = e.Number( "cloudstartheight", 1500 );
			s.LayerHeight = e.Number( "cloudlayerheight", 1500 );
			s.Cutoff = e.Number( "cloudcutofffrac" );
			s.PhaseForward = e.Number( "cloudhenrygcoeffforward", 0.9f );
			s.PhaseBackward = e.Number( "cloudhenrygcoeffbackward", -0.5f );
			var weather = e.Vector( "weathertexscale", new Vector3( 0.0001f, 0.0001f, 0 ) );
			s.WeatherScale = new Vector2( weather.x, weather.y );
			s.NoiseScale = e.Vector( "noisetexscale", new Vector3( 0.001f, 0.001f, 0.015f ) );
			s.CurlScale = e.Number( "curlnoisescale", 0.1f );
			s.WorldCameraScale = e.Number( "worldcamscale", 0.01f );
			s.SimulationScale = e.Number( "cldsimulationscale" );
			s.MinSamples = e.Number( "cloudminsamples", 128 );
			s.MaxSamples = e.Number( "cloudmaxsamples", 256 );
			s.AmbientColor = Rgb( Color( e, "cloudambientcolor", 255 ) );
			s.AmbientBrightness = e.Number( "cloudambientbrightness", 0.1f );
			var tint = Color( e, "cloudstint", 255 );
			s.CloudsTint = Rgb( tint );
			s.CloudAlpha = tint.w;
			s.LayerBrightness = e.Number( "cloudlayerbrightness", 1 );
			s.Speed = e.Number( "cloudspeed" );
			var dir = e.Vector( "clouddir", new Vector3( 0.5f, 0.5f, 0 ) );
			s.Direction = new Vector2( dir.x, dir.y );
			s.WeatherPath = e.Get( "weathermappath", "volumetric/clouds/weather_map" );
			s.Clouds = (e.Integer( "spawnflags" ) & 16) != 0 && host.GetContentPath( VmtFile.NormalizePath( s.WeatherPath, ".vtf" ), contentRoot ) is not null;

			// The skylight pass hazes the sky toward the fog color when the map has fog
			if ( bsp.Entities.FirstOrDefault( f => f.Get( "classname" ) == "env_fog_controller" ) is { } fog && fog.Integer( "fogenable" ) != 0 && s.HazeExponent > 0 )
			{
				var c = fog.Color( "fogcolor" ) / 255;
				s.Haze = new Vector4( SrgbToLinear( c.x ), SrgbToLinear( c.y ), SrgbToLinear( c.z ), s.HazeExponent );
			}
			return s;
		}

		// A color keyvalue as its four numbers over 255, each kept in a byte as the game stores it (so 750 is 238); the fourth
		// is 1 when the map leaves it out
		static Vector4 Color( MapEntity e, string key, float fallback )
		{
			var parts = (e.Get( key ) ?? "").Split( ' ', StringSplitOptions.RemoveEmptyEntries );
			float Part( int i, float other ) => i < parts.Length && int.TryParse( parts[i], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v ) ? v & 255 : other;
			return new Vector4( Part( 0, fallback ), Part( 1, fallback ), Part( 2, fallback ), Part( 3, 255 ) ) / 255;
		}

		static Vector3 Rgb( Vector4 v ) => new( v.x, v.y, v.z );

		// The sun and star tints: their color dimmed by their fourth number, as the game folds it in
		static Vector3 Scaled( Vector4 v ) => Rgb( v ) * v.w;

		static float SrgbToLinear( float c ) => c <= 0.04045f ? c / 12.92f : MathF.Pow( (c + 0.055f) / 1.055f, 2.4f );

		internal readonly void Bind( Material m )
		{
			var cosine = Math.Max( SunDirection.z, 0.0001f );
			var zenith = MathF.Acos( Math.Clamp( SunDirection.z, -1, 1 ) );
			var config = new float[3, 9];
			var radiance = new float[3];
			var luminance = 0f;
			for ( var c = 0; c < 3; c++ )
			{
				for ( var i = 0; i < 9; i++ )
					config[c, i] = Cook( HosekWilkieData.Coefficients[c], 9, i, Turbidity, Albedo, zenith );
				radiance[c] = Cook( HosekWilkieData.Radiances[c], 1, 0, Turbidity, Albedo, zenith );
				// The game scales the sky so that it is as bright as one looking straight at the sun, with C taken one higher
				var A = config[c, 0]; var B = config[c, 1]; var C = config[c, 2]; var D = config[c, 3];
				var F = config[c, 5]; var G = config[c, 6]; var H = config[c, 7]; var I = config[c, 8];
				var chi = 2 / MathF.Pow( 1 + I * I - 2 * I, 1.5f );
				var atSun = (1 + A * MathF.Exp( B / (cosine + 0.01f) )) * (1 + C + D + F + G * chi + H * MathF.Sqrt( cosine ));
				luminance += Luminance[c] * atSun * radiance[c];
			}
			var names = new[] { "HosekA", "HosekB", "HosekC", "HosekD", "HosekE", "HosekF", "HosekG", "HosekH", "HosekI" };
			for ( var i = 0; i < 9; i++ )
				m.Set( names[i], new Vector3( config[0, i], config[1, i], config[2, i] ) );
			m.Set( "HosekZ", new Vector3( radiance[0], radiance[1], radiance[2] ) / luminance );

			var sun = SunTint * SunTable( cosine );
			var x = MathF.Pow( cosine, 1.125f );
			m.Set( "SunColor", sun * new Vector3( 903 * x + 597, 770.5882f * x + 729.4117f, 1480.5883f * x + 19.411764f ) );
			m.Set( "SunDirection", SunDirection );
			m.Set( "SkyTint", new Vector4( SkyTint, Brightness ) );
			m.Set( "SkyParams", new Vector4( MathF.Sin( MoonSize.DegreeToRadian() ), Turbidity, MathF.Cos( SunSize.DegreeToRadian() ), Pitch.DegreeToRadian() ) );
			m.Set( "StarsTint", StarsTint );
			m.Set( "StarsPosition", StarsPosition );
			m.Set( "Haze", Haze );
			m.Set( "CloudBrightness", LayerBrightness );
			m.Set( "CloudsOn", 0f );
		}

		internal readonly void Bind( RenderAttributes a )
		{
			var cosine = Math.Max( SunDirection.z, 0.0001f );
			var x = MathF.Pow( cosine, 1.5f );
			a.Set( "LightDir", new Vector4( SunDirection, 0 ) );
			a.Set( "SunColor", new Vector4( SunTint * SunTable( Math.Max( cosine, 0.1f ) )
				* new Vector3( 0.602f * x + 0.398f, 0.5137255f * x + 0.4862745f, 0.9870588f * x + 0.01294118f ), 0 ) );
			a.Set( "Earth", new Vector4( EarthRadius, EarthRadius + StartHeight, EarthRadius + StartHeight + LayerHeight, 0 ) );
			a.Set( "Samples", new Vector4( MinSamples, MaxSamples, 0, 0 ) );
			a.Set( "TypePrecip", new Vector4( Coverage, CloudType, Precipitation, 0 ) );
			a.Set( "Lighting", new Vector4( Extinction, PhaseForward, PhaseBackward, 0 ) );
			a.Set( "TintAlpha", new Vector4( CloudsTint, CloudAlpha ) );
			var length = Direction.Length;
			var toward = length > 0 ? Direction / length : new Vector2( 0.7071068f, 0.7071068f );
			a.Set( "InitialOffset", new Vector4( toward.x, toward.y, 0, 0 ) );
			// The game's wind runs along both axes alike, whatever the direction; the direction only nudges where the clouds start
			var wind = length * Math.Min( Speed, 20 );
			a.Set( "MoveCutoff", new Vector4( wind, wind, Math.Min( Speed, 20 ), Cutoff ) );
			a.Set( "NoiseScale", new Vector4( NoiseScale, CurlScale ) );
			a.Set( "WeatherScale", new Vector4( WeatherScale.x, WeatherScale.y, 0, 0 ) );
			a.Set( "Ambient", new Vector4( AmbientColor, AmbientBrightness ) );
		}

		static readonly float[] Luminance = [0.2126f, 0.7152f, 0.0722f];

		// The game's Hosek-Wilkie cooking: the sun's height as a fraction of a right angle, to a third power, through each
		// turbidity's quintic Bezier, between the two albedos and the two nearest whole turbidities
		static float Cook( double[] data, int stride, int index, float turbidity, float albedo, float zenith )
		{
			var s = Math.Pow( Math.Max( 1 - zenith * (2 / Math.PI), 0 ), 1.0 / 3 );
			int low = (int)turbidity, high;
			if ( low < 1 ) (low, high) = (1, 2);
			else if ( low > 10 ) (low, high) = (10, 10);
			else high = Math.Min( low + 1, 10 );
			var fraction = Math.Clamp( turbidity - low, 0, 1 );
			double Bezier( int block, int t )
			{
				var at = block * stride * 6 * 10 + stride * 6 * (t - 1) + index;
				var r = 1 - s;
				return r * r * r * r * r * data[at] + 5 * r * r * r * r * s * data[at + stride] + 10 * r * r * r * s * s * data[at + 2 * stride]
					+ 10 * r * r * s * s * s * data[at + 3 * stride] + 5 * r * s * s * s * s * data[at + 4 * stride] + s * s * s * s * s * data[at + 5 * stride];
			}
			return (float)(((1 - albedo) * Bezier( 0, low ) + albedo * Bezier( 1, low )) * (1 - fraction)
				+ ((1 - albedo) * Bezier( 0, high ) + albedo * Bezier( 1, high )) * fraction);
		}

		// The game's sun color by the sun's height (u, the cosine of its angle from the zenith), from the last row of its turbidity
		// table, which every turbidity above one reads: the color's hue, at a brightness of 15 - 5 sqrt(u)
		static readonly Vector3[] SunRow =
		[
			new( 0f, 0f, 0f ), new( 1.43779f, 0f, 0.00738072f ), new( 36.6245f, 5.93644f, 0f ), new( 4568.17f, 1248.02f, 9.13028f ),
			new( 15473.4f, 5761.51f, 745.266f ), new( 32674.7f, 14616.6f, 3291.16f ), new( 54045.1f, 27313.1f, 8284.85f ),
			new( 77563.8f, 42764.4f, 15747.9f ), new( 101783f, 59900.8f, 25332.8f ), new( 125782f, 77874.7f, 36561.6f ),
			new( 149022f, 96078.4f, 48962f ), new( 171213f, 114101f, 62125.3f ), new( 192218f, 131678f, 75721.7f ),
			new( 211998f, 148648f, 89495.8f ), new( 230564f, 164920f, 103255f ), new( 247950f, 180437f, 116847f ),
		];

		static Vector3 SunTable( float u )
		{
			if ( u < 0 ) return Vector3.One;
			var position = Math.Clamp( u, 0, 0.999999f ) * 15;
			var column = (int)position;
			var color = Vector3.Lerp( SunRow[column], SunRow[Math.Min( column + 1, 15 )], position - column );
			var lum = color.x * Luminance[0] + color.y * Luminance[1] + color.z * Luminance[2];
			return lum > 0 ? color / lum * (15 - 5 * MathF.Sqrt( u )) : Vector3.Zero;
		}
	}
}
