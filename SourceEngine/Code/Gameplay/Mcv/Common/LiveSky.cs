using System;

namespace Source1.Mcv;

/// <summary>
/// Military Conflict: Vietnam's sky drawn live, as the game draws it when mat_sky_force_static is 0: its Hosek-Wilkie sky, sun and stars
/// under volumetric clouds, which are drawn from the game's own noise and weather textures and move if the map gives them time. The game
/// draws the clouds after the world, in four passes at an eighth of the screen's size. This component draws them into a dome instead, a few
/// texels at a time. The dome is a texture with the clouds in every direction above the horizon, and the sky's shader reads it.
/// </summary>
public sealed partial class LiveSky : Component, Component.ExecuteInEditor
{
	internal const string SkyShader = "shaders/source1/mcv/live_sky.shader";
	internal const string CloudShader = "shaders/source1/mcv/live_clouds_cs.shader";

	/// <summary>Size of the dome in texels: all the way around by from the horizon to straight up.</summary>
	const int DomeWidth = 4096, DomeHeight = 1024;
	/// <summary>Side of the blocks of texels that the dome is refreshed by. Each refresh draws one texel of a block.</summary>
	const int DomeBlock = 4;
	/// <summary>The dome is divided into tiles, and the player sees some of them. This is how many there are around it and up it.</summary>
	const int TileColumns = 32, TileRows = 8;
	/// <summary>Side of a tile, in blocks.</summary>
	const int TileBlocks = DomeWidth / DomeBlock / TileColumns;
	/// <summary>Tiles that are out of view are refreshed this many times more rarely than the others.</summary>
	const int HiddenShare = 8;
	/// <summary>
	/// How many times all texels are refreshed if the map's clouds don't move. Each refresh takes away a part of the noise, and after this
	/// many there is nothing left to see of it.
	/// </summary>
	const int StillRounds = 12;
	/// <summary>The order in which the game's reconstruction draws the sixteen pixels of a 4x4 block.</summary>
	static readonly int[] BlockOrder = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];

	[ConVar( "mcv_sky_live", ConVarFlags.Saved,
		Help = "Draw Military Conflict: Vietnam's skies live with their volumetric clouds, as the game does with mat_sky_force_static 0. "
			+ "Off shows the still picture the game shows by default." )]
	public static bool Live { get; set; } = true;

	// These three are properties so that they are saved with the map's scene. The mount writes the scene out and play mode copies it, and
	// plain fields would come back empty.

	/// <summary>What the map's env_sky says about the sky.</summary>
	[Property, Hide] public Settings Sky { get; set; }
	/// <summary>The mount that has the sky's textures.</summary>
	[Property, Hide] public string MountIdent { get; set; }
	/// <summary>The content root that the map is from, whose textures come first.</summary>
	[Property, Hide] public string ContentRoot { get; set; }

	/// <summary>The sky box that shows the sky.</summary>
	internal SkyBox2D Box { get; private set; }
	/// <summary>The material with the game's still picture of the sky, which the sky box had first.</summary>
	internal Material Still { get; private set; }

	/// <summary>How many live skies were built, for their materials' names.</summary>
	static int count;
	/// <summary>The sky box's material while the sky is live.</summary>
	Material live;
	/// <summary>The shader that draws the clouds into the dome.</summary>
	ComputeShader march;
	Texture dome, noise, detail, curl, weather, stars, moon;
	/// <summary>How many times the dome was refreshed.</summary>
	int frame;
	bool built, failed;
	/// <summary>When the clouds were last drawn, and how long frames take on average, in seconds.</summary>
	float lastTime, frameTime = 1 / 60f;

	/// <summary>Adds a live sky to a map whose env_sky draws one. The sky has clouds unless the map turns them off.</summary>
	/// <param name="host">The game's mount.</param>
	/// <param name="sky">The object that has the map's sky box.</param>
	/// <param name="bsp">The map.</param>
	/// <param name="contentRoot">The content root that the map is from.</param>
	/// <returns>The component, or null for a map without a live sky.</returns>
	internal static LiveSky Attach( SourceGameMount host, GameObject sky, BspFile bsp, string contentRoot )
	{
		var entity = bsp.Entities.FirstOrDefault( e => e.Get( "classname" ) == "env_sky" );
		if ( entity is null || entity.Integer( "skytype" ) != 0 ) return null;
		var component = sky.AddComponent<LiveSky>();
		component.Sky = Settings.Read( entity, bsp, host, contentRoot );
		component.MountIdent = host.Ident;
		component.ContentRoot = contentRoot;
		return component;
	}

	protected override void OnUpdate()
	{
		if ( !Box.IsValid() ) Box = GetComponent<SkyBox2D>();
		if ( !Box.IsValid() ) return;
		// The still picture is what the sky box had before. In a copy of a scene that was drawing live, the box may have another live sky
		if ( Still is null && Box.SkyMaterial is { } current && current != live && current.ShaderName != SkyShader ) Still = current;
		updated = RealTime.Now;
		if ( Live && FindMapSky() is { } map )
		{
			if ( map.live is not null && Box.SkyMaterial != map.live ) Box.SkyMaterial = map.live;
			return;
		}
		var on = Live && !failed;
		if ( on && !built ) on = Build();
		var material = on ? live : Still;
		if ( material is not null && Box.SkyMaterial != material ) Box.SkyMaterial = material;
		if ( on && moon is not null ) TurnMoon();
		if ( on && Sky.Clouds ) DrawClouds();
	}

	/// <summary>
	/// Makes the material, loads the textures and prepares the clouds. Returns false if something the sky needs is missing.
	/// </summary>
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
			if ( Sky.Clouds ) BuildClouds( host, name );
			return true;
		}
		catch ( Exception e ) when ( e is FileNotFoundException or InvalidDataException
			or NotSupportedException or InvalidOperationException )
		{
			Log.Warning( $"MCV live sky could not be built, showing the still sky: {e.Message}" );
			failed = true;
			Dispose();
			return false;
		}
	}

	void BuildClouds( SourceGameMount host, string name )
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

	/// <summary>
	/// Moves the moon and its light. The game lights the moon from a side that goes around it, so that it waxes and wanes over ten and a
	/// half minutes. A map can also have the moon wander across the sky.
	/// </summary>
	void TurnMoon()
	{
		var now = RealTime.Now;
		live.Set( "MoonAngles", new Vector4( Sky.MoonPosition + Sky.MoonDirection * now, 1 ) );
		live.Set( "MoonLight", new Vector3( MathF.Sin( now * 0.01f ), MathF.Sin( now * 0.005f ), MathF.Cos( now * 0.01f ) ).Normal );
	}

	/// <summary>
	/// Draws the clouds into the dome: the whole dome on the first frame, and after that one texel of each block in view a frame. Without
	/// wind it only does every other row of tiles, since then no more than the edges of the clouds change, and slowly. If the map's clouds
	/// don't change at all, this stops once the dome has settled.
	/// </summary>
	void DrawClouds()
	{
		var attributes = march.Attributes;
		var camera = Scene.Camera.IsValid() ? Scene.Camera.WorldPosition : Vector3.Zero;
		attributes.Set( "CloudCamera", new Vector4( camera * Sky.WorldCameraScale, 0 ) );
		attributes.Set( "SkyParams", new Vector4( Sky.HazeExponent, RealTime.Now * Sky.SimulationScale, 0, 0 ) );
		attributes.Set( "DomeBlend", NewShare() );
		if ( frame == 0 )
		{
			attributes.Set( "DomeBlock", 1f );
			attributes.Set( "DomeStart", Vector2.Zero );
			attributes.Set( "DomeFrame", new Vector4( 0, 0, 0, 1 ) );
			march.Dispatch( DomeWidth, DomeHeight, 1 );
		}
		else if ( Sky.SimulationScale != 0 || frame <= DomeBlock * DomeBlock * StillRounds * HiddenShare * RowShare )
		{
			attributes.Set( "DomeBlock", (float)DomeBlock );
			var seen = FindSeenTiles();
			// The tiles in view, each row's in runs that are next to each other
			ChooseTexel( frame / RowShare );
			for ( var row = frame % RowShare; row < TileRows; row += RowShare )
				for ( int from = 0, to; from < TileColumns; from = to + 1 )
				{
					for ( to = from; to < TileColumns && seen[to, row]; ) to++;
					RefreshTiles( from, row, to - from, 1 );
				}
			// The tiles out of view, in a few of the columns
			var share = HiddenShare * RowShare;
			ChooseTexel( frame / share );
			for ( var column = frame % share; column < TileColumns; column += share )
				for ( int from = 0, to; from < TileRows; from = to + 1 )
				{
					for ( to = from; to < TileRows && !seen[column, to]; ) to++;
					RefreshTiles( column, from, 1, to - from );
				}
		}
		frame++;
	}

	/// <summary>True if the clouds stay where they are, because the map has no wind or gives them no time.</summary>
	bool IsWindless => Sky.Speed == 0 || Sky.SimulationScale == 0;

	/// <summary>One in this many rows of tiles is refreshed each frame.</summary>
	int RowShare => IsWindless ? 2 : 1;

	/// <summary>
	/// How much of a refreshed texel is new, the rest being what it was. As in the game, that is a quarter at 60 frames a second and above,
	/// and all of it at 30 and below, so that moving clouds don't smear when each texel waits longer for its turn. Without wind there is
	/// nothing to smear, and it is always a quarter, which hides the noise of single refreshes.
	/// </summary>
	float NewShare()
	{
		const float least = 0.25f;
		if ( IsWindless ) return least;
		var now = RealTime.Now;
		if ( lastTime > 0 ) frameTime = MathX.Lerp( frameTime, Math.Clamp( now - lastTime, 0.001f, 1 ), 0.1f );
		lastTime = now;
		var rate = Math.Clamp( (1 / frameTime - 30) / 30, 0, 1 );
		return least + (1 - least) * (1 - rate * rate * (3 - 2 * rate));
	}

	/// <summary>Chooses which texel of each block the next refreshes draw.</summary>
	/// <param name="turn">How many times the blocks were refreshed before.</param>
	void ChooseTexel( int turn )
	{
		var index = BlockOrder[turn % 16];
		march.Attributes.Set( "DomeFrame", new Vector4( index % DomeBlock, index / DomeBlock, turn / 16, 0 ) );
	}

	/// <summary>Draws one texel of every block in a rectangle of tiles.</summary>
	void RefreshTiles( int column, int row, int columns, int rows )
	{
		if ( columns == 0 || rows == 0 ) return;
		march.Attributes.Set( "DomeStart", new Vector2( column, row ) * TileBlocks );
		march.Dispatch( columns * TileBlocks, rows * TileBlocks, 1 );
	}

	/// <summary>The result of <see cref="FindSeenTiles"/>, kept so that it isn't allocated every frame.</summary>
	readonly bool[,] seenTiles = new bool[TileColumns, TileRows];

	/// <summary>
	/// Finds the tiles of the dome that are in the player's view. In the editor all of them count, because other cameras look too.
	/// </summary>
	bool[,] FindSeenTiles()
	{
		var camera = Game.IsPlaying ? Scene.Camera : null;
		var corner = camera.IsValid() ? camera.WorldRotation.Inverse * camera.ScreenNormalToRay( default ).Forward : default;
		// How far a tile reaches from its middle, in radians, with room to spare
		const float reach = MathF.PI * 1.5f / TileColumns;
		// Half of the view each way, and that reach
		var across = MathF.Atan2( MathF.Abs( corner.y ), corner.x ) + reach;
		var up = MathF.Atan2( MathF.Abs( corner.z ), corner.x ) + reach;
		for ( var row = 0; row < TileRows; row++ )
			for ( var column = 0; column < TileColumns; column++ )
			{
				var way = Rotation.From( -(row + 0.5f) * 90 / TileRows, (column + 0.5f) * 360 / TileColumns, 0 ).Forward;
				if ( camera.IsValid() ) way = camera.WorldRotation.Inverse * way;
				// Without a camera the corner is zero, and every tile counts
				seenTiles[column, row] = corner.x <= 0
					|| MathF.Abs( MathF.Atan2( way.y, way.x ) ) < across && MathF.Abs( MathF.Atan2( way.z, way.x ) ) < up;
			}
		return seenTiles;
	}

	protected override void OnDestroy()
	{
		if ( Box.IsValid() && Box.SkyMaterial == live && Still is not null ) Box.SkyMaterial = Still;
		Dispose();
	}

	/// <summary>
	/// Frees the textures that this sky made. The curl, weather, star and moon textures belong to the mount, which keeps them for other
	/// maps.
	/// </summary>
	void Dispose()
	{
		foreach ( var texture in new[] { dome, noise, detail } )
			texture?.Dispose();
		dome = noise = detail = null;
	}
}
