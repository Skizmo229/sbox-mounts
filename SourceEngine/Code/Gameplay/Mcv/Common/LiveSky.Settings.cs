using System;

namespace Source1.Mcv;

// What a map's env_sky says about its sky.
partial class LiveSky
{
	/// <summary>
	/// The values of an env_sky, as the game hands them to its sky and cloud passes. Heights and sizes of the clouds are in the clouds' own
	/// units, of which the camera moves through <see cref="WorldCameraScale"/> for each inch.
	/// </summary>
	public partial record struct Settings
	{
		/// <summary>Direction from the ground toward the sun.</summary>
		public Vector3 SunDirection { get; set; }
		/// <summary>How hazy the air is, from 1 for the clearest to 10.</summary>
		public float Turbidity { get; set; }
		/// <summary>How much light the ground gives back to the sky, from 0 to 1.</summary>
		public float Albedo { get; set; }
		/// <summary>What the sky's light is multiplied by.</summary>
		public float Brightness { get; set; }
		/// <summary>Radius of the sun's disc, in degrees.</summary>
		public float SunSize { get; set; }
		/// <summary>Radius of the moon's disc, in degrees.</summary>
		public float MoonSize { get; set; }
		/// <summary>How far the stars turn with the height of the sun: the tilt of the env_sky's angles, in degrees.</summary>
		public float Pitch { get; set; }
		/// <summary>The turns that bring the moon overhead, about X, Z and Y, in radians.</summary>
		public Vector3 MoonPosition { get; set; }
		/// <summary>How fast each of those turns changes, in radians a second.</summary>
		public Vector3 MoonDirection { get; set; }
		/// <summary>Path of the moon's picture, or null for a map that doesn't show the moon.</summary>
		public string MoonPath { get; set; }
		/// <summary>Color that the sky is multiplied by.</summary>
		public Vector3 SkyTint { get; set; }
		/// <summary>Color that the sun's light is multiplied by.</summary>
		public Vector3 SunTint { get; set; }
		/// <summary>Color that the stars are multiplied by.</summary>
		public Vector3 StarsTint { get; set; }
		/// <summary>The turns of the stars about X, Z and Y, in radians.</summary>
		public Vector3 StarsPosition { get; set; }
		/// <summary>Path of the picture of the stars.</summary>
		public string StarsPath { get; set; }
		/// <summary>
		/// Color of the haze toward the horizon, and in W the same number as <see cref="HazeExponent"/>. All 0 for a map without fog.
		/// </summary>
		public Vector4 Haze { get; set; }
		/// <summary>Whether the map has clouds, and the game has their weather map.</summary>
		public bool Clouds { get; set; }
		/// <summary>Scales the weather map's coverage: how much of the sky has clouds.</summary>
		public float Coverage { get; set; }
		/// <summary>Scales the weather map's cloud type, from 0 for flat stratus to 1 for tall cumulus.</summary>
		public float CloudType { get; set; }
		/// <summary>Scales the weather map's rain, which makes clouds shade themselves more.</summary>
		public float Precipitation { get; set; }
		/// <summary>How quickly light is lost on its way through a cloud to the viewer.</summary>
		public float Extinction { get; set; }
		/// <summary>Radius of the planet that the clouds curve around.</summary>
		public float EarthRadius { get; set; }
		/// <summary>Height of the bottom of the clouds above the ground.</summary>
		public float StartHeight { get; set; }
		/// <summary>How far the top of the clouds is above their bottom.</summary>
		public float LayerHeight { get; set; }
		/// <summary>How high above the horizon the clouds start: the upright part of the lowest direction that has them.</summary>
		public float Cutoff { get; set; }
		/// <summary>How strongly the clouds scatter light onward, away from the sun (a Henyey-Greenstein coefficient).</summary>
		public float PhaseForward { get; set; }
		/// <summary>How strongly the clouds scatter light back toward the sun, below 0 (a Henyey-Greenstein coefficient).</summary>
		public float PhaseBackward { get; set; }
		/// <summary>Scale of the detail noise that eats into the clouds' edges. The map's key for it is curlnoisescale.</summary>
		public float CurlScale { get; set; }
		/// <summary>How far the clouds shift for each inch that the camera moves.</summary>
		public float WorldCameraScale { get; set; }
		/// <summary>
		/// How fast the clouds change. The game multiplies its clock by this number, so the clouds of a map without the key stay still.
		/// </summary>
		public float SimulationScale { get; set; }
		/// <summary>How many steps a ray takes through the clouds toward the horizon.</summary>
		public float MinSamples { get; set; }
		/// <summary>How many steps a ray takes through the clouds straight up.</summary>
		public float MaxSamples { get; set; }
		/// <summary>How close to the horizon the clouds fade out and the haze begins. Higher numbers keep both closer to it.</summary>
		public float HazeExponent { get; set; }
		/// <summary>Brightness of the light on the clouds from all sides.</summary>
		public float AmbientBrightness { get; set; }
		/// <summary>Opacity of the clouds.</summary>
		public float CloudAlpha { get; set; }
		/// <summary>What the light of the clouds is multiplied by where they are drawn over the sky.</summary>
		public float LayerBrightness { get; set; }
		/// <summary>Speed of the wind that moves the clouds. The game stops at 20.</summary>
		public float Speed { get; set; }
		/// <summary>Scale of the weather map along X and Y.</summary>
		public Vector2 WeatherScale { get; set; }
		/// <summary>
		/// The wind. Its length scales the speed. Its direction only sets where the clouds start (<see cref="Bind(RenderAttributes)"/>).
		/// </summary>
		public Vector2 Direction { get; set; }
		/// <summary>
		/// Scale of the noise that gives the clouds their shape along X and Y, and in Z the scale of the curl noise that stirs their edges.
		/// </summary>
		public Vector3 NoiseScale { get; set; }
		/// <summary>Color of the light on the clouds from all sides.</summary>
		public Vector3 AmbientColor { get; set; }
		/// <summary>Color that is added to the clouds.</summary>
		public Vector3 CloudsTint { get; set; }
		/// <summary>Path of the weather map: a picture of where there are clouds, of which type, and with how much rain.</summary>
		public string WeatherPath { get; set; }

		/// <summary>Spawnflags of env_sky.</summary>
		const int ShowsMoon = 8, ShowsClouds = 16;

		/// <summary>Reads the settings of a map's env_sky. The defaults are the game's own.</summary>
		internal static Settings Read( MapEntity entity, BspFile bsp, SourceGameMount host, string contentRoot )
		{
			var settings = new Settings();
			// The game always aims the sun by the env_sky's own angles. It reads the uselightenvangles key but doesn't use it
			var angles = entity.Angles;
			settings.SunDirection = -angles.Forward;
			settings.Turbidity = entity.Number( "turbidity", 4 );
			settings.Albedo = entity.Number( "albedo", 0.1f );
			settings.Brightness = entity.Number( "brightness", 1 );
			settings.SkyTint = Rgb( Color( entity, "skytint", 255 ) );
			settings.SunTint = Scaled( Color( entity, "suntint", 255 ) );
			settings.SunSize = entity.Number( "sunsize", 0.53f );
			settings.MoonSize = entity.Number( "moonsize", 0.48f );
			settings.Pitch = MathF.Abs( angles.pitch );
			settings.MoonPosition = entity.Vector( "moonposition" ) * (MathF.PI / 180);
			settings.MoonDirection = entity.Vector( "moondirection" ) * (MathF.PI / 180);
			settings.MoonPath = (entity.Integer( "spawnflags" ) & ShowsMoon) != 0
				? entity.Get( "moontexturepath", "sky/moontexture" )
				: null;
			settings.StarsTint = Scaled( Color( entity, "starstint", 255 ) );
			settings.StarsPosition = entity.Vector( "starsposition" );
			settings.StarsPath = entity.Get( "starstexpath" );
			settings.HazeExponent = entity.Number( "cloudhazescale", 1 );
			settings.Coverage = entity.Number( "cloudcoverage", 0.5f );
			settings.CloudType = entity.Number( "cloudtype", 1 );
			settings.Precipitation = entity.Number( "cloudprecipitation", 1 );
			settings.Extinction = entity.Number( "cloudextinction", 1 );
			settings.EarthRadius = entity.Number( "earthradius", 128000 );
			settings.StartHeight = entity.Number( "cloudstartheight", 1500 );
			settings.LayerHeight = entity.Number( "cloudlayerheight", 1500 );
			settings.Cutoff = entity.Number( "cloudcutofffrac" );
			settings.PhaseForward = entity.Number( "cloudhenrygcoeffforward", 0.9f );
			settings.PhaseBackward = entity.Number( "cloudhenrygcoeffbackward", -0.5f );
			var weather = entity.Vector( "weathertexscale", new Vector3( 0.0001f, 0.0001f, 0 ) );
			settings.WeatherScale = new Vector2( weather.x, weather.y );
			settings.NoiseScale = entity.Vector( "noisetexscale", new Vector3( 0.001f, 0.001f, 0.015f ) );
			settings.CurlScale = entity.Number( "curlnoisescale", 0.1f );
			settings.WorldCameraScale = entity.Number( "worldcamscale", 0.01f );
			settings.SimulationScale = entity.Number( "cldsimulationscale" );
			settings.MinSamples = entity.Number( "cloudminsamples", 128 );
			settings.MaxSamples = entity.Number( "cloudmaxsamples", 256 );
			settings.AmbientColor = Rgb( Color( entity, "cloudambientcolor", 255 ) );
			settings.AmbientBrightness = entity.Number( "cloudambientbrightness", 0.1f );
			var tint = Color( entity, "cloudstint", 255 );
			settings.CloudsTint = Rgb( tint );
			settings.CloudAlpha = tint.w;
			settings.LayerBrightness = entity.Number( "cloudlayerbrightness", 1 );
			settings.Speed = entity.Number( "cloudspeed" );
			var wind = entity.Vector( "clouddir", new Vector3( 0.5f, 0.5f, 0 ) );
			settings.Direction = new Vector2( wind.x, wind.y );
			settings.WeatherPath = entity.Get( "weathermappath", "volumetric/clouds/weather_map" );
			settings.Clouds = (entity.Integer( "spawnflags" ) & ShowsClouds) != 0
				&& host.GetContentPath( VmtFile.NormalizePath( settings.WeatherPath, ".vtf" ), contentRoot ) is not null;

			// The game hazes the sky toward the fog's color when the map has fog
			if ( bsp.Entities.FirstOrDefault( e => e.Get( "classname" ) == "env_fog_controller" ) is { } fog
				&& fog.Integer( "fogenable" ) != 0 && settings.HazeExponent > 0 )
			{
				var color = fog.Color( "fogcolor" ) / 255;
				settings.Haze = new Vector4(
					SrgbToLinear( color.x ), SrgbToLinear( color.y ), SrgbToLinear( color.z ), settings.HazeExponent );
			}
			return settings;
		}

		/// <summary>
		/// A color of the entity as its four numbers over 255. The game keeps each number in a byte, so 750 is 238. The fourth number is 1
		/// when the map leaves it out.
		/// </summary>
		static Vector4 Color( MapEntity entity, string key, float fallback )
		{
			var parts = (entity.Get( key ) ?? "").Split( ' ', StringSplitOptions.RemoveEmptyEntries );
			float Part( int i, float other ) => i < parts.Length && int.TryParse( parts[i], System.Globalization.NumberStyles.Integer,
				System.Globalization.CultureInfo.InvariantCulture, out var number ) ? number & 255 : other;
			return new Vector4( Part( 0, fallback ), Part( 1, fallback ), Part( 2, fallback ), Part( 3, 255 ) ) / 255;
		}

		static Vector3 Rgb( Vector4 color ) => new( color.x, color.y, color.z );

		/// <summary>The tint of the sun or the stars: its color, which the game dims by the fourth number.</summary>
		static Vector3 Scaled( Vector4 color ) => Rgb( color ) * color.w;

		static float SrgbToLinear( float value ) => value <= 0.04045f ? value / 12.92f : MathF.Pow( (value + 0.055f) / 1.055f, 2.4f );
	}
}
