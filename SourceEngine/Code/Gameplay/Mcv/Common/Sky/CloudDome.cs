using System;

namespace Source1.Mcv;

/// <summary>
/// The volumetric clouds of a <see cref="LiveSky"/>, from the game's own noise and weather textures. The game draws them after the world,
/// in four passes at an eighth of the screen's size. This draws them into a dome instead: a texture with the clouds in every direction
/// above the horizon, which the sky's shader reads. A compute shader refreshes a few of its texels every frame.
/// </summary>
internal sealed class CloudDome
{
	const string ShaderPath = "shaders/source1/mcv/live_clouds_cs.shader";

	/// <summary>In texels, all the way around.</summary>
	const int Width = 4096;
	/// <summary>In texels, from the horizon to straight up.</summary>
	const int Height = 1024;
	/// <summary>In texels. Each refresh draws one texel of a block.</summary>
	const int BlockSize = 4;
	/// <summary>The order in which the game's reconstruction draws the sixteen pixels of a 4x4 block.</summary>
	static readonly int[] TexelOrder = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];

	// The dome is divided into tiles, of which the player sees some.
	const int TileColumns = 32;
	const int TileRows = 8;
	const int BlocksPerTile = Width / BlockSize / TileColumns;
	/// <summary>Tiles that are out of view are refreshed this many times more rarely.</summary>
	const int HiddenTileInterval = 8;
	/// <summary>How many times all texels are refreshed if the clouds don't move. No noise can be seen after that.</summary>
	const int WindlessPasses = 12;

	internal Texture Texture { get; private set; }

	ComputeShader _shader;
	Texture _shapeNoise, _detailNoise;
	// The mount's own, held for as long as the shader uses them.
	Texture _curlNoise, _weatherMap;
	int _refreshCount;
	float _lastDrawTime;
	/// <summary>In seconds.</summary>
	float _averageFrameTime = 1 / 60f;
	/// <summary>By column and row. Kept so that it isn't allocated every frame.</summary>
	readonly bool[,] _visibleTiles = new bool[TileColumns, TileRows];

	/// <summary>Loads the textures and makes the dome. If this throws, <see cref="Dispose"/> frees what was made until then.</summary>
	/// <param name="name">What the dome's texture is named after.</param>
	internal void Build( SourceGameMount host, LiveSky.SkySettings settings, string contentRoot, string name )
	{
		_shapeNoise = SkyTextures.LoadVolume( host, "volumetric/clouds/3d_perlin_worley2", contentRoot );
		_detailNoise = SkyTextures.LoadVolume( host, "volumetric/clouds/3d_pw_hfreq1", contentRoot );
		_curlNoise = SkyTextures.Load( host, "volumetric/clouds/curl_noise", contentRoot, linear: true );
		_weatherMap = SkyTextures.Load( host, settings.WeatherPath, contentRoot, linear: true );
		Texture = Texture.Create( Width, Height, ImageFormat.RGBA16161616F ).WithUAVBinding().WithName( $"{name}.clouds" ).Finish();
		_shader = new ComputeShader( ShaderPath );
		settings.Bind( _shader.Attributes );
		_shader.Attributes.Set( "CloudDome", Texture );
		_shader.Attributes.Set( "CloudNoise", _shapeNoise );
		_shader.Attributes.Set( "CloudDetail", _detailNoise );
		_shader.Attributes.Set( "CloudCurl", _curlNoise );
		_shader.Attributes.Set( "CloudWeather", _weatherMap );
	}

	/// <summary>
	/// Draws the clouds into the dome: all of it on the first frame, and after that one texel of each block in view. Without wind it only
	/// does every other row of tiles, because then only the clouds' edges change, and slowly. If nothing changes, it stops once the dome
	/// has settled. Runs every frame.
	/// </summary>
	internal void Refresh( Scene scene, LiveSky.SkySettings settings )
	{
		var isWindless = settings.WindSpeed == 0 || settings.SimulationScale == 0;
		var rowInterval = isWindless ? 2 : 1;
		var attributes = _shader.Attributes;
		var camera = scene.Camera.IsValid() ? scene.Camera.WorldPosition : Vector3.Zero;
		attributes.Set( "CloudCamera", new Vector4( camera * settings.WorldCameraScale, 0 ) );
		attributes.Set( "SkyParams", new Vector4( settings.HazeExponent, RealTime.Now * settings.SimulationScale, 0, 0 ) );
		attributes.Set( "DomeBlend", ComputeBlendFactor( isWindless ) );
		if ( _refreshCount == 0 )
		{
			attributes.Set( "DomeBlock", 1f );
			attributes.Set( "DomeStart", Vector2.Zero );
			attributes.Set( "DomeFrame", new Vector4( 0, 0, 0, 1 ) );
			_shader.Dispatch( Width, Height, 1 );
		}
		else if ( settings.SimulationScale != 0
			|| _refreshCount <= BlockSize * BlockSize * WindlessPasses * HiddenTileInterval * rowInterval )
		{
			attributes.Set( "DomeBlock", (float)BlockSize );
			FindVisibleTiles( scene );
			RefreshVisibleTiles( rowInterval );
			RefreshHiddenTiles( HiddenTileInterval * rowInterval );
		}
		_refreshCount++;
	}

	/// <summary>
	/// The share of a refreshed texel that is new. As in the game, that is a quarter at 60 frames per second and above, and all of it at 30
	/// and below, so that moving clouds don't smear when each texel waits longer for its turn. Without wind nothing can smear, and a
	/// quarter hides the noise of single refreshes.
	/// </summary>
	float ComputeBlendFactor( bool isWindless )
	{
		const float MinBlend = 0.25f;
		if ( isWindless ) return MinBlend;
		var now = RealTime.Now;
		if ( _lastDrawTime > 0 ) _averageFrameTime = MathX.Lerp( _averageFrameTime, Math.Clamp( now - _lastDrawTime, 0.001f, 1 ), 0.1f );
		_lastDrawTime = now;
		var rate = Math.Clamp( (1 / _averageFrameTime - 30) / 30, 0, 1 );
		return MinBlend + (1 - MinBlend) * (1 - rate * rate * (3 - 2 * rate));
	}

	/// <summary>Finds the tiles in the player's view. In the editor all of them count, because other cameras look too.</summary>
	void FindVisibleTiles( Scene scene )
	{
		var camera = Game.IsPlaying ? scene.Camera : null;
		// Without a camera the corner is zero, and every tile counts.
		var corner = camera.IsValid() ? camera.WorldRotation.Inverse * camera.ScreenNormalToRay( default ).Forward : default;
		// How far a tile reaches from its center, in radians, with room to spare.
		const float Margin = MathF.PI * 1.5f / TileColumns;
		var maxYaw = MathF.Atan2( MathF.Abs( corner.y ), corner.x ) + Margin;
		var maxPitch = MathF.Atan2( MathF.Abs( corner.z ), corner.x ) + Margin;
		for ( var row = 0; row < TileRows; row++ )
			for ( var column = 0; column < TileColumns; column++ )
			{
				var direction = Rotation.From( -(row + 0.5f) * 90 / TileRows, (column + 0.5f) * 360 / TileColumns, 0 ).Forward;
				if ( camera.IsValid() ) direction = camera.WorldRotation.Inverse * direction;
				_visibleTiles[column, row] = corner.x <= 0
					|| MathF.Abs( MathF.Atan2( direction.y, direction.x ) ) < maxYaw
						&& MathF.Abs( MathF.Atan2( direction.z, direction.x ) ) < maxPitch;
			}
	}

	/// <summary>Refreshes one in so many rows, by runs of tiles that are next to each other.</summary>
	void RefreshVisibleTiles( int rowInterval )
	{
		SelectTexel( _refreshCount / rowInterval );
		for ( var row = _refreshCount % rowInterval; row < TileRows; row += rowInterval )
			for ( int from = 0, to; from < TileColumns; from = to + 1 )
			{
				for ( to = from; to < TileColumns && _visibleTiles[to, row]; ) to++;
				RefreshTiles( from, row, to - from, 1 );
			}
	}

	/// <summary>Refreshes one in so many columns.</summary>
	void RefreshHiddenTiles( int columnInterval )
	{
		SelectTexel( _refreshCount / columnInterval );
		for ( var column = _refreshCount % columnInterval; column < TileColumns; column += columnInterval )
			for ( int from = 0, to; from < TileRows; from = to + 1 )
			{
				for ( to = from; to < TileRows && !_visibleTiles[column, to]; ) to++;
				RefreshTiles( column, from, 1, to - from );
			}
	}

	/// <summary>Chooses which texel of each block the next refreshes draw, by how many times the blocks were refreshed before.</summary>
	void SelectTexel( int refreshCount )
	{
		var index = TexelOrder[refreshCount % 16];
		_shader.Attributes.Set( "DomeFrame", new Vector4( index % BlockSize, index / BlockSize, refreshCount / 16, 0 ) );
	}

	void RefreshTiles( int column, int row, int columns, int rows )
	{
		if ( columns == 0 || rows == 0 ) return;
		_shader.Attributes.Set( "DomeStart", new Vector2( column, row ) * BlocksPerTile );
		_shader.Dispatch( columns * BlocksPerTile, rows * BlocksPerTile, 1 );
	}

	/// <summary>Frees the textures that were made here. The others belong to the mount, which keeps them for other maps.</summary>
	internal void Dispose()
	{
		foreach ( var texture in new[] { Texture, _shapeNoise, _detailNoise } )
			texture?.Dispose();
		Texture = _shapeNoise = _detailNoise = null;
	}
}
