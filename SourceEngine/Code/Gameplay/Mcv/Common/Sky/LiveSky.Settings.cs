using System;
using System.Globalization;

namespace Source1.Mcv;

// What a map's env_sky says about its sky.
partial class LiveSky
{
	/// <summary>
	/// The values of an env_sky, as the game hands them to its sky and cloud passes. Clouds have their own unit of length: the camera moves
	/// through <see cref="WorldCameraScale"/> of them for each inch. Colors are from 0 to 1.
	/// </summary>
	public partial record struct SkySettings
	{
		/// <summary>From the ground toward the sun.</summary>
		public Vector3 SunDirection { get; set; }
		/// <summary>How hazy the air is, from 1 for the clearest to 10.</summary>
		public float Turbidity { get; set; }
		/// <summary>How much light the ground gives back to the sky, from 0 to 1.</summary>
		public float Albedo { get; set; }
		public float Brightness { get; set; }
		/// <summary>Radius of the disc, in degrees.</summary>
		public float SunSize { get; set; }
		/// <summary>Radius of the disc, in degrees.</summary>
		public float MoonSize { get; set; }
		/// <summary>How far the stars turn with the height of the sun, in degrees: the pitch of the env_sky.</summary>
		public float StarsPitch { get; set; }
		/// <summary>The turns that bring the moon overhead, about X, Z and Y, in radians.</summary>
		public Vector3 MoonRotation { get; set; }
		/// <summary>How fast each of those turns changes, in radians per second.</summary>
		public Vector3 MoonAngularVelocity { get; set; }
		/// <summary>The moon's texture, or null for a map that doesn't show the moon.</summary>
		public string MoonPath { get; set; }
		public Vector3 SkyTint { get; set; }
		public Vector3 SunTint { get; set; }
		public Vector3 StarsTint { get; set; }
		/// <summary>The turns of the stars about X, Z and Y, in radians.</summary>
		public Vector3 StarsRotation { get; set; }
		public string StarsPath { get; set; }
		/// <summary>
		/// Color of the haze toward the horizon, with <see cref="HazeExponent"/> in W. All 0 for a map without fog.
		/// </summary>
		public Vector4 Haze { get; set; }
		/// <summary>Whether the map has clouds, and the game has their weather map.</summary>
		public bool HasClouds { get; set; }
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
		/// <summary>Height of the clouds' bottom above the ground.</summary>
		public float CloudBaseHeight { get; set; }
		public float CloudLayerThickness { get; set; }
		/// <summary>The lowest direction that has clouds, by its sine.</summary>
		public float CloudCutoff { get; set; }
		/// <summary>Henyey-Greenstein coefficient of the light that clouds scatter onward, away from the sun.</summary>
		public float PhaseForward { get; set; }
		/// <summary>Henyey-Greenstein coefficient of the light that clouds scatter back toward the sun, below 0.</summary>
		public float PhaseBackward { get; set; }
		/// <summary>Scale of the noise that eats into the clouds' edges. The map's key for it is curlnoisescale.</summary>
		public float DetailNoiseScale { get; set; }
		/// <summary>How far the clouds shift for each inch that the camera moves.</summary>
		public float WorldCameraScale { get; set; }
		/// <summary>
		/// Multiplies the game's clock for the clouds. Without the key it is 0, and the clouds stand still.
		/// </summary>
		public float SimulationScale { get; set; }
		/// <summary>How many steps a ray takes through the clouds toward the horizon.</summary>
		public float HorizonSamples { get; set; }
		/// <summary>How many steps a ray takes through the clouds straight up.</summary>
		public float ZenithSamples { get; set; }
		/// <summary>How close to the horizon the clouds fade into haze. Higher numbers keep the haze closer to it.</summary>
		public float HazeExponent { get; set; }
		/// <summary>Brightness of the light that reaches the clouds from all sides.</summary>
		public float AmbientBrightness { get; set; }
		/// <summary>Opacity of the clouds.</summary>
		public float CloudAlpha { get; set; }
		/// <summary>Multiplies the light of the clouds where they are drawn over the sky.</summary>
		public float CloudBrightness { get; set; }
		/// <summary>The game stops at 20.</summary>
		public float WindSpeed { get; set; }
		public Vector2 WeatherScale { get; set; }
		/// <summary>
		/// Its length scales the speed. Its direction only sets where the clouds start (<see cref="Bind(RenderAttributes)"/>).
		/// </summary>
		public Vector2 WindDirection { get; set; }
		/// <summary>
		/// In X and Y, the scale of the noise that shapes the clouds. In Z, that of the curl noise that stirs their edges.
		/// </summary>
		public Vector3 NoiseScale { get; set; }
		/// <summary>Color of the light that reaches the clouds from all sides.</summary>
		public Vector3 AmbientColor { get; set; }
		/// <summary>Added to the clouds.</summary>
		public Vector3 CloudsTint { get; set; }
		/// <summary>The weather map: where there are clouds, of which type, and with how much rain.</summary>
		public string WeatherPath { get; set; }

		// Spawnflags of env_sky.
		const int MoonFlag = 8;
		const int CloudsFlag = 16;

		/// <summary>Reads the settings of a map's env_sky. The defaults are the game's own.</summary>
		internal static SkySettings Read( MapEntity entity, BspFile bsp, SourceGameMount host, string contentRoot )
		{
			var settings = new SkySettings();
			// The game always aims the sun by the env_sky's own angles. It reads the uselightenvangles key but doesn't use it.
			var angles = entity.Angles;
			settings.SunDirection = -angles.Forward;
			settings.Turbidity = entity.Number( "turbidity", 4 );
			settings.Albedo = entity.Number( "albedo", 0.1f );
			settings.Brightness = entity.Number( "brightness", 1 );
			settings.SkyTint = ToRgb( ReadColor( entity, "skytint", 255 ) );
			settings.SunTint = ScaleByAlpha( ReadColor( entity, "suntint", 255 ) );
			settings.SunSize = entity.Number( "sunsize", 0.53f );
			settings.MoonSize = entity.Number( "moonsize", 0.48f );
			settings.StarsPitch = MathF.Abs( angles.pitch );
			settings.MoonRotation = entity.Vector( "moonposition" ) * (MathF.PI / 180);
			settings.MoonAngularVelocity = entity.Vector( "moondirection" ) * (MathF.PI / 180);
			settings.MoonPath = (entity.Integer( "spawnflags" ) & MoonFlag) != 0
				? entity.Get( "moontexturepath", "sky/moontexture" )
				: null;
			settings.StarsTint = ScaleByAlpha( ReadColor( entity, "starstint", 255 ) );
			settings.StarsRotation = entity.Vector( "starsposition" );
			settings.StarsPath = entity.Get( "starstexpath" );
			settings.HazeExponent = entity.Number( "cloudhazescale", 1 );
			settings.Coverage = entity.Number( "cloudcoverage", 0.5f );
			settings.CloudType = entity.Number( "cloudtype", 1 );
			settings.Precipitation = entity.Number( "cloudprecipitation", 1 );
			settings.Extinction = entity.Number( "cloudextinction", 1 );
			settings.EarthRadius = entity.Number( "earthradius", 128000 );
			settings.CloudBaseHeight = entity.Number( "cloudstartheight", 1500 );
			settings.CloudLayerThickness = entity.Number( "cloudlayerheight", 1500 );
			settings.CloudCutoff = entity.Number( "cloudcutofffrac" );
			settings.PhaseForward = entity.Number( "cloudhenrygcoeffforward", 0.9f );
			settings.PhaseBackward = entity.Number( "cloudhenrygcoeffbackward", -0.5f );
			var weather = entity.Vector( "weathertexscale", new Vector3( 0.0001f, 0.0001f, 0 ) );
			settings.WeatherScale = new Vector2( weather.x, weather.y );
			settings.NoiseScale = entity.Vector( "noisetexscale", new Vector3( 0.001f, 0.001f, 0.015f ) );
			settings.DetailNoiseScale = entity.Number( "curlnoisescale", 0.1f );
			settings.WorldCameraScale = entity.Number( "worldcamscale", 0.01f );
			settings.SimulationScale = entity.Number( "cldsimulationscale" );
			settings.HorizonSamples = entity.Number( "cloudminsamples", 128 );
			settings.ZenithSamples = entity.Number( "cloudmaxsamples", 256 );
			settings.AmbientColor = ToRgb( ReadColor( entity, "cloudambientcolor", 255 ) );
			settings.AmbientBrightness = entity.Number( "cloudambientbrightness", 0.1f );
			var tint = ReadColor( entity, "cloudstint", 255 );
			settings.CloudsTint = ToRgb( tint );
			settings.CloudAlpha = tint.w;
			settings.CloudBrightness = entity.Number( "cloudlayerbrightness", 1 );
			settings.WindSpeed = entity.Number( "cloudspeed" );
			var wind = entity.Vector( "clouddir", new Vector3( 0.5f, 0.5f, 0 ) );
			settings.WindDirection = new Vector2( wind.x, wind.y );
			settings.WeatherPath = entity.Get( "weathermappath", "volumetric/clouds/weather_map" );
			settings.HasClouds = (entity.Integer( "spawnflags" ) & CloudsFlag) != 0
				&& host.GetContentPath( VmtFile.NormalizePath( settings.WeatherPath, ".vtf" ), contentRoot ) is not null;

			// The game hazes the sky toward the fog's color when the map has fog.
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
		/// A color with alpha in W, 1 if the map leaves it out. The game keeps each number in a byte, so 750 is 238.
		/// </summary>
		static Vector4 ReadColor( MapEntity entity, string key, float fallback )
		{
			var parts = (entity.Get( key ) ?? "").Split( ' ', StringSplitOptions.RemoveEmptyEntries );
			return new Vector4( ReadChannel( 0, fallback ), ReadChannel( 1, fallback ), ReadChannel( 2, fallback ),
				ReadChannel( 3, 255 ) ) / 255;

			float ReadChannel( int i, float other ) => i < parts.Length
				&& int.TryParse( parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var number ) ? number & 255 : other;
		}

		static Vector3 ToRgb( Vector4 color ) => new( color.x, color.y, color.z );

		/// <summary>A tint that the game dims by its alpha, as those of the sun and the stars.</summary>
		static Vector3 ScaleByAlpha( Vector4 color ) => ToRgb( color ) * color.w;

		static float SrgbToLinear( float value ) => value <= 0.04045f ? value / 12.92f : MathF.Pow( (value + 0.055f) / 1.055f, 2.4f );
	}
}
