using System;

namespace Source1.Mcv;

/// <summary>
/// Military Conflict: Vietnam's sky drawn live, as the game draws it when mat_sky_force_static is 0: its Hosek-Wilkie sky, sun and
/// stars under volumetric clouds marched through the game's own noise and weather textures, moving where the map gives them time.
/// The game draws it after the world in four passes at an eighth of the screen's size; here the clouds are marched into a dome of
/// directions a few texels at a time, and the sky reads them from there.
/// </summary>
public sealed partial class LiveSky : Component, Component.ExecuteInEditor
{
	internal const string SkyShader = "shaders/source1/mcv/live_sky.shader";
	internal const string CloudShader = "shaders/source1/mcv/live_clouds_cs.shader";
	const int DomeWidth = 4096, DomeHeight = 1024, DomeBlock = 4;
	// The dome is refreshed by tiles, those out of view less often
	const int TileColumns = 32, TileRows = 8, TileBlocks = DomeWidth / DomeBlock / TileColumns, HiddenShare = 8;
	// The order the game's reconstruction takes the sixteen pixels of a 4x4 block in
	static readonly int[] BlockOrder = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];

	[ConVar( "mcv_sky_live", ConVarFlags.Saved, Help = "Draw Military Conflict: Vietnam's skies live with their volumetric clouds, as the game does with mat_sky_force_static 0. Off shows the still picture the game shows by default." )]
	public static bool Live { get; set; } = true;

	// Saved with the map's scene, which the mount writes out and play mode copies: plain fields would come back empty
	[Property, Hide] public Settings Sky { get; set; }
	[Property, Hide] public string MountIdent { get; set; }
	[Property, Hide] public string ContentRoot { get; set; }

	internal SkyBox2D Box { get; private set; }
	internal Material Still { get; private set; }

	static int count;
	Material live;
	ComputeShader march;
	Texture dome, noise, detail, curl, weather, stars, moon;
	int frame;
	bool built, failed;
	float lastTime, frameTime = 1 / 60f;

	protected override void OnUpdate()
	{
		if ( !Box.IsValid() ) Box = GetComponent<SkyBox2D>();
		if ( !Box.IsValid() ) return;
		// The still picture is whatever the sky box had before this; a copy of a scene drawing live may bring another live sky along
		if ( Still is null && Box.SkyMaterial is { } current && current != live && current.ShaderName != SkyShader ) Still = current;
		var on = Live && !failed;
		if ( on && !built ) on = Build();
		var material = on ? live : Still;
		if ( material is not null && Box.SkyMaterial != material ) Box.SkyMaterial = material;
		if ( on && moon is not null ) TurnMoon();
		if ( on && Sky.Clouds ) March();
	}

	bool Build()
	{
		built = true;
		try
		{
			if ( Sandbox.Mounting.Directory.Get( MountIdent ?? "mcv" ) is not SourceGameMount host )
				throw new InvalidOperationException( $"the {MountIdent} mount isn't loaded" );
			var name = $"source1/mcv/livesky{++count}";
			live = Material.Create( $"{name}.vmat", SkyShader, false );
			Sky.Bind( live );
			if ( Sky.StarsPath is { } starsPath && Load( host, starsPath, false ) is { } starsTexture )
				live.Set( "g_tStars", stars = starsTexture );
			if ( Sky.MoonPath is { } moonPath && Load( host, moonPath, false ) is { } moonTexture )
				live.Set( "g_tMoon", moon = moonTexture );
			if ( Sky.Clouds )
			{
				noise = LoadVolume( host, "volumetric/clouds/3d_perlin_worley2" );
				detail = LoadVolume( host, "volumetric/clouds/3d_pw_hfreq1" );
				curl = Load( host, "volumetric/clouds/curl_noise", true );
				weather = Load( host, Sky.WeatherPath, true );
				dome = Texture.Create( DomeWidth, DomeHeight, ImageFormat.RGBA16161616F ).WithUAVBinding().WithName( $"{name}.clouds" ).Finish();
				march = new ComputeShader( CloudShader );
				Sky.Bind( march.Attributes );
				march.Attributes.Set( "CloudDome", dome );
				march.Attributes.Set( "CloudNoise", noise );
				march.Attributes.Set( "CloudDetail", detail );
				march.Attributes.Set( "CloudCurl", curl );
				march.Attributes.Set( "CloudWeather", weather );
				live.Set( "g_tCloudDome", dome );
				live.Set( "CloudsOn", 1f );
			}
			return true;
		}
		catch ( Exception e ) when ( e is FileNotFoundException or InvalidDataException or NotSupportedException or InvalidOperationException )
		{
			Log.Warning( $"MCV live sky could not be built, showing the still sky: {e.Message}" );
			failed = true;
			Dispose();
			return false;
		}
	}

	/// <summary>The game lights its moon from a side that goes round it, so that it waxes and wanes over ten and a half minutes, and can have it wander.</summary>
	void TurnMoon()
	{
		var now = RealTime.Now;
		live.Set( "MoonAngles", new Vector4( Sky.MoonPosition + Sky.MoonDirection * now, 1 ) );
		live.Set( "MoonLight", new Vector3( MathF.Sin( now * 0.01f ), MathF.Sin( now * 0.005f ), MathF.Cos( now * 0.01f ) ).Normal );
	}

	void March()
	{
		var attributes = march.Attributes;
		var camera = Scene.Camera.IsValid() ? Scene.Camera.WorldPosition : Vector3.Zero;
		attributes.Set( "CloudCamera", new Vector4( camera * Sky.WorldCameraScale, 0 ) );
		attributes.Set( "SkyParams", new Vector4( Sky.HazeExponent, RealTime.Now * Sky.SimulationScale, 0, 0 ) );
		// The game keeps less of a refreshed texel's history the slower it runs: a quarter new at 60 frames a second and above,
		// all new at 30 and below, so moving clouds don't smear when each texel waits longer for its turn
		var now = RealTime.Now;
		if ( lastTime > 0 ) frameTime = MathX.Lerp( frameTime, Math.Clamp( now - lastTime, 0.001f, 1 ), 0.1f );
		lastTime = now;
		var rate = Math.Clamp( (1 / frameTime - 30) / 30, 0, 1 );
		attributes.Set( "DomeBlend", 0.25f + 0.75f * (1 - rate * rate * (3 - 2 * rate)) );
		// The whole dome on the first frame, then one texel of every block in view a frame. A sky that doesn't move stops once it has settled.
		if ( frame == 0 )
		{
			attributes.Set( "DomeBlock", 1f );
			attributes.Set( "DomeStart", Vector2.Zero );
			attributes.Set( "DomeFrame", new Vector4( 0, 0, 0, 1 ) );
			march.Dispatch( DomeWidth, DomeHeight, 1 );
		}
		else if ( Sky.SimulationScale != 0 || frame <= 16 * 32 * HiddenShare )
		{
			attributes.Set( "DomeBlock", (float)DomeBlock );
			var seen = FindSeenTiles();
			SetRefresh( frame );
			for ( var row = 0; row < TileRows; row++ )
				for ( int from = 0, to; from < TileColumns; from = to + 1 )
				{
					for ( to = from; to < TileColumns && seen[to, row]; ) to++;
					Refresh( from, row, to - from, 1 );
				}
			SetRefresh( frame / HiddenShare );
			for ( var column = frame % HiddenShare; column < TileColumns; column += HiddenShare )
				for ( int from = 0, to; from < TileRows; from = to + 1 )
				{
					for ( to = from; to < TileRows && !seen[column, to]; ) to++;
					Refresh( column, from, 1, to - from );
				}
		}
		frame++;

		void SetRefresh( int turn )
		{
			var index = BlockOrder[turn % 16];
			attributes.Set( "DomeFrame", new Vector4( index % DomeBlock, index / DomeBlock, turn / 16, 0 ) );
		}

		void Refresh( int column, int row, int columns, int rows )
		{
			if ( columns == 0 || rows == 0 ) return;
			attributes.Set( "DomeStart", new Vector2( column, row ) * TileBlocks );
			march.Dispatch( columns * TileBlocks, rows * TileBlocks, 1 );
		}
	}

	readonly bool[,] seenTiles = new bool[TileColumns, TileRows];

	/// <summary>The tiles of the dome in the player's view. In the editor, where others look too, that is all of them.</summary>
	bool[,] FindSeenTiles()
	{
		var camera = Game.IsPlaying ? Scene.Camera : null;
		var corner = camera.IsValid() ? camera.WorldRotation.Inverse * camera.ScreenNormalToRay( default ).Forward : default;
		// Half of the view each way, and as far as a tile reaches from its middle
		const float reach = MathF.PI * 1.5f / TileColumns;
		var (across, up) = (MathF.Atan2( MathF.Abs( corner.y ), corner.x ) + reach, MathF.Atan2( MathF.Abs( corner.z ), corner.x ) + reach);
		for ( var row = 0; row < TileRows; row++ )
			for ( var column = 0; column < TileColumns; column++ )
			{
				var way = Rotation.From( -(row + 0.5f) * 90 / TileRows, (column + 0.5f) * 360 / TileColumns, 0 ).Forward;
				if ( camera.IsValid() ) way = camera.WorldRotation.Inverse * way;
				seenTiles[column, row] = corner.x <= 0 || MathF.Abs( MathF.Atan2( way.y, way.x ) ) < across && MathF.Abs( MathF.Atan2( way.z, way.x ) ) < up;
			}
		return seenTiles;
	}

	protected override void OnDestroy()
	{
		if ( Box.IsValid() && Box.SkyMaterial == live && Still is not null ) Box.SkyMaterial = Still;
		Dispose();
	}

	// The curl, weather, star and moon textures are the mount's own, kept for other maps
	void Dispose()
	{
		foreach ( var texture in new[] { dome, noise, detail } )
			texture?.Dispose();
		dome = noise = detail = null;
	}
}
