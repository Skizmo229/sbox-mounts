using System;

namespace Source1.Mcv;

/// <summary>
/// Draws the sky of a map live, as the game does when mat_sky_force_static is 0: a Hosek-Wilkie sky with sun, moon and stars, under
/// volumetric clouds (<see cref="CloudDome"/>) that move if the map gives them time. Sits on the object with the map's sky box and changes
/// the box's material.
/// </summary>
public sealed partial class LiveSky : Component, Component.ExecuteInEditor
{
	const string SkyShaderPath = "shaders/source1/mcv/live_sky.shader";

	[ConVar( "mcv_sky_live", ConVarFlags.Saved,
		Help = "Draw Military Conflict: Vietnam's skies live with their volumetric clouds, as the game does with mat_sky_force_static 0. "
			+ "Off shows the still picture the game shows by default." )]
	public static bool DrawsLive { get; set; } = true;

	// Properties, so that they are saved with the map's scene. The mount writes the scene out and play mode copies it, and plain fields
	// would come back empty.

	/// <summary>What the map's env_sky says about the sky.</summary>
	[Property, Hide] public SkySettings Settings { get; set; }
	/// <summary>The mount that has the sky's textures.</summary>
	[Property, Hide] public string MountIdent { get; set; }
	/// <summary>The content root of the map, whose textures come first.</summary>
	[Property, Hide] public string ContentRoot { get; set; }

	SkyBox2D _skyBox;
	/// <summary>The sky box's first material, with the game's still picture of the sky.</summary>
	Material _stillMaterial;
	Material _liveMaterial;
	// Held for as long as the material uses them.
	Texture _starsTexture, _moonTexture;
	CloudDome _clouds;
	bool _isBuilt;
	bool _hasFailed;
	/// <summary>For the names of the materials.</summary>
	static int _skyCount;

	/// <summary>Adds a live sky to a map whose env_sky draws one, or returns null.</summary>
	/// <param name="sky">The object that has the map's sky box.</param>
	internal static LiveSky Attach( SourceGameMount host, GameObject sky, BspFile bsp, string contentRoot )
	{
		var entity = bsp.Entities.FirstOrDefault( e => e.Get( "classname" ) == "env_sky" );
		if ( entity is null || entity.Integer( "skytype" ) != 0 ) return null;
		var component = sky.AddComponent<LiveSky>();
		component.Settings = SkySettings.Read( entity, bsp, host, contentRoot );
		component.MountIdent = host.Ident;
		component.ContentRoot = contentRoot;
		return component;
	}

	protected override void OnUpdate()
	{
		if ( !_skyBox.IsValid() ) _skyBox = GetComponent<SkyBox2D>();
		if ( !_skyBox.IsValid() ) return;
		// In a copy of a scene that was drawing live, the box may have the material of another live sky, which isn't the still one.
		if ( _stillMaterial is null && _skyBox.SkyMaterial is { } current && current != _liveMaterial
			&& current.ShaderName != SkyShaderPath ) _stillMaterial = current;
		_lastUpdateTime = RealTime.Now;
		if ( DrawsLive && FindMapSky() is { } map )
		{
			if ( map._liveMaterial is not null && _skyBox.SkyMaterial != map._liveMaterial ) _skyBox.SkyMaterial = map._liveMaterial;
			return;
		}
		var isLive = DrawsLive && !_hasFailed;
		if ( isLive && !_isBuilt ) isLive = Build();
		var material = isLive ? _liveMaterial : _stillMaterial;
		if ( material is not null && _skyBox.SkyMaterial != material ) _skyBox.SkyMaterial = material;
		if ( isLive && _moonTexture is not null ) UpdateMoon();
		if ( isLive && Settings.HasClouds ) _clouds.Refresh( Scene, Settings );
	}

	/// <summary>False if something that the sky needs is missing.</summary>
	bool Build()
	{
		_isBuilt = true;
		try
		{
			if ( Sandbox.Mounting.Directory.Get( MountIdent ?? McvMount.Ident ) is not SourceGameMount host )
				throw new InvalidOperationException( $"the {MountIdent} mount isn't loaded" );
			var name = $"source1/mcv/livesky{++_skyCount}";
			_liveMaterial = Material.Create( $"{name}.vmat", SkyShaderPath, false );
			Settings.Bind( _liveMaterial );
			if ( Settings.StarsPath is { } starsPath && SkyTextures.Load( host, starsPath, ContentRoot, linear: false ) is { } stars )
				_liveMaterial.Set( "g_tStars", _starsTexture = stars );
			if ( Settings.MoonPath is { } moonPath && SkyTextures.Load( host, moonPath, ContentRoot, linear: false ) is { } moon )
				_liveMaterial.Set( "g_tMoon", _moonTexture = moon );
			if ( Settings.HasClouds )
			{
				_clouds = new CloudDome();
				_clouds.Build( host, Settings, ContentRoot, name );
				_liveMaterial.Set( "g_tCloudDome", _clouds.Texture );
				_liveMaterial.Set( "CloudsOn", 1f );
			}
			return true;
		}
		catch ( Exception e ) when ( e is FileNotFoundException or InvalidDataException
			or NotSupportedException or InvalidOperationException )
		{
			Log.Warning( $"MCV live sky could not be built, showing the still sky: {e.Message}" );
			_hasFailed = true;
			_clouds?.Dispose();
			return false;
		}
	}

	/// <summary>
	/// The game lights the moon from a side that goes around it, so that it waxes and wanes over ten and a half minutes. A map can also
	/// have it wander across the sky.
	/// </summary>
	void UpdateMoon()
	{
		var now = RealTime.Now;
		_liveMaterial.Set( "MoonAngles", new Vector4( Settings.MoonRotation + Settings.MoonAngularVelocity * now, 1 ) );
		_liveMaterial.Set( "MoonLight",
			new Vector3( MathF.Sin( now * 0.01f ), MathF.Sin( now * 0.005f ), MathF.Cos( now * 0.01f ) ).Normal );
	}

	protected override void OnDestroy()
	{
		if ( _skyBox.IsValid() && _skyBox.SkyMaterial == _liveMaterial && _stillMaterial is not null ) _skyBox.SkyMaterial = _stillMaterial;
		_clouds?.Dispose();
	}
}
