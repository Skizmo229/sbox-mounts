using System;
using Source1.Valve;

namespace Source1.Mcv;

/// <summary>
/// The mount for Military Conflict: Vietnam, whose engine is a 2018 branch of CS:GO's. This file says where the game's content is and which
/// switches of <see cref="SourceGameMount"/> are on. Mount.Parts.cs brings in the gameplay.
/// </summary>
public sealed partial class MilitaryConflictVietnam : ValveGameMount
{
	/// <summary>The mount while the player has it on, or null.</summary>
	internal static MilitaryConflictVietnam Mounted =>
		Sandbox.Mounting.Directory.Get( McvMount.Ident ) is MilitaryConflictVietnam { IsMounted: true } mount ? mount : null;

	public override string Ident => McvMount.Ident;
	public override string Title => "Military Conflict: Vietnam";
	public override long AppId => 1012110;
	protected override string ContentDirectory => "vietnam";
	/// <summary>The engine's own folder. Saigon, Notre Dam and three more maps use its plain black material, vgui/black.</summary>
	protected override string[] SharedDirectories => [EngineDirectory];
	const string EngineDirectory = "platform";

	/// <summary>
	/// Leaves out add-ons and files downloaded from servers, which are content roots of their own, and everything but the materials of the
	/// engine's folder.
	/// </summary>
	private protected override IEnumerable<ContentSource> FindContent( InitializeContext context )
	{
		_isIndexStarted = false;
		return base.FindContent( context )?.Select( source => source with
		{
			Include = source.Path.StartsWith( EngineDirectory, StringComparison.OrdinalIgnoreCase ) ? IsMaterial : IsGameFile
		} ).Concat( FindAddOnContent() );
	}

	static bool IsGameFile( string path ) => !path.StartsWith( "custom/", StringComparison.OrdinalIgnoreCase )
		&& !path.StartsWith( "download/", StringComparison.OrdinalIgnoreCase );

	static bool IsMaterial( string path ) => path.StartsWith( "materials/", StringComparison.OrdinalIgnoreCase );

	// Particles

	internal override bool SupportsCsgoParticles => true;
	/// <summary>For the sparks and flames of guns, which would otherwise swing around with the view.</summary>
	internal override bool LocksParticlesWithoutTurning => true;
	internal override bool SupportsFractionalEmissionRates => true;
	/// <summary>For the falling embers on Depot, whose flames would otherwise burn as one ball of fire that follows the view.</summary>
	internal override bool EndsOrphanedParticles => true;
	/// <summary>
	/// For the smoke of Depot's fires, of helicopters' dust and of burning people, which shares its sheet with pictures of fire and would
	/// otherwise glow orange in places.
	/// </summary>
	internal override bool SupportsDualSequenceSprites => true;
	/// <summary>For the fireballs of rockets and shells.</summary>
	internal override bool SortsAdditiveSprites => true;
	/// <summary>For smoke, fire and splashes right in front of the eye.</summary>
	internal override bool FadesScreenFillingSprites => true;
	/// <summary>
	/// For falling leaves above all. Each is a model that moves, and s&amp;box searches the map's thousands of light probe volumes for each
	/// one in view in every frame.
	/// </summary>
	internal override bool LimitsParticleDrawDistance => true;
	/// <summary>
	/// Only the streaks of rain. The heat haze of explosions, fire and muzzle smoke is in other files. The engine bends a copy of the scene
	/// from before anything translucent was drawn, so the haze would wipe out the flames and smoke behind it.
	/// </summary>
	internal override bool DrawsRefractParticles( string pcfPath ) =>
		pcfPath.Equals( "particles/vietnam_precipitation_effects.pcf", StringComparison.OrdinalIgnoreCase );
	/// <summary>
	/// The game picks one of three systems for each size at random. A splash has a size of 8 to 12 for a bullet, and from 8 up it is a
	/// large one. "vientam" is the game's own spelling.
	/// </summary>
	internal override string GetWaterParticle( WaterImpact.Sizes size ) => size switch
	{
		WaterImpact.Sizes.Ripple => "vientam_water_wake_surface_small_",
		WaterImpact.Sizes.Small => "impact_water_small_",
		_ => "impact_water_large_"
	} + Game.Random.Int( 1, 3 );

	// Animations

	internal override bool ReadsFadedLayers => true;
	/// <summary>For the guns on tripods.</summary>
	internal override bool ReadsTwoFramePoses => true;
	/// <summary>
	/// The walking and the running layer both hold the hands with IK. Added up, they turn the hands twice as far in every draw and reload,
	/// and all the time on a revolver.
	/// </summary>
	internal override bool AppliesHandIkOnce => true;

	// Models

	internal override bool HasVtxTopology => true;
	/// <summary>In degrees, while firing from the hip. Aiming down the sights narrows it to 54.</summary>
	internal override float ViewModelFov => 64;
	/// <summary>
	/// For the melee weapons of a squad of soldiers. Holding one takes a pose from a soldier's model, which may belong to one of the squad
	/// and still be loading.
	/// </summary>
	internal override bool BlocksWhileModelsLoad => true;
	/// <summary><see cref="WeaponOptions"/> gives every weapon its picture.</summary>
	internal override bool DefersWeaponIcons => true;
	internal override bool AddsEyeBones => true;
	/// <summary>The soldiers' heads have no face shapes. The older class models of the same side have them.</summary>
	internal override string GetFaceShapeDonor( string modelPath ) => System.IO.Path.GetFileName( modelPath )?.ToLowerInvariant() switch
	{
		{ } file when file.StartsWith( "soldier_vc_", StringComparison.Ordinal ) => "models/player/vc_assault.mdl",
		{ } file when file.StartsWith( "soldier_", StringComparison.Ordinal ) => "models/player/us_assault.mdl",
		_ => null
	};
	internal override string GetBodyGroupTitle( string modelPath, string part ) => SoldierBodyGroups.GetTitle( modelPath, part );
	internal override string GetBodyGroupChoiceTitle( string modelPath, string part, int choice, int count ) =>
		SoldierBodyGroups.GetChoiceTitle( modelPath, part, choice, count );
	internal override void CorrectSequences( string modelPath, SourceModelSequenceData[] sequences ) =>
		CorrectAnimalSequences( modelPath, sequences );
	internal override void AddMissingRagdoll( ModelBuilder builder, string modelPath, string[] boneNames, Transform[] bones ) =>
		AddRatRagdoll( builder, modelPath, boneNames, bones );
	internal override bool DropsSpawnedNpcs => true;

	/// <summary>
	/// Adds a prop for each view model, such as models/weapons/view_models/view_v_ak47, then the spawn menu's lists and the models of the
	/// gameplay's parts. The Sandbox game's spawn menu leaves out weapon models named v_*, because view models don't work as props.
	/// </summary>
	private protected override void MountExtraModels( MountContext context, IEnumerable<string> models )
	{
		const string weaponFolder = "models/weapons/", viewModelPrefix = weaponFolder + "v_";
		// The subfolders hold the soldiers' arms, and v_fist is an empty model that only shows such arms.
		var viewModels = models.Where( path => path.StartsWith( viewModelPrefix, StringComparison.OrdinalIgnoreCase )
			&& path.IndexOf( '/', viewModelPrefix.Length ) < 0
			&& !path.Equals( viewModelPrefix + "fist.mdl", StringComparison.OrdinalIgnoreCase ) );
		foreach ( var path in viewModels )
			context.Add( ResourceType.Model, $"{weaponFolder}view_models/view_{path[weaponFolder.Length..]}",
				new ViewModelPropLoader( path ) );
		context.Add( ResourceType.Text, SpawnlistSystem.Folder, new SpawnlistFolder { Flags = ResourceFlags.DeveloperOnly } );
		AddPartModels( context );
	}

	// Materials

	internal override string ResolveShader( string shader ) => shader == "character" ? "vertexlitgeneric" : base.ResolveShader( shader );
	/// <summary>For the view through the gas mask, whose material asks for frame 1 of a normal map that has one frame.</summary>
	internal override bool FallsBackToFirstTextureFrame => true;
	internal override bool DrawsFlowingWater => true;
	internal override bool DrawsBeachFoam => true;
	internal override bool SupportsTreeSway => true;
	internal override bool IgnoresZeroAlphaReference => true;
	internal override bool SupportsWorldPhong => true;
	internal override bool SupportsSrgbTint => true;
	internal override bool ProvidesWhiteTexture => true;

	/// <summary>
	/// Several soldiers still name the uniforms from before each was merged into one texture: usnew_body_tops_jungle and
	/// usnew_body_bottom_jungle are now both usnew_body_jungle.
	/// </summary>
	internal override string FindReplacementMaterial( string name )
	{
		name = GetMaterialFileName( name );
		if ( name.StartsWith( "usnew_body_", StringComparison.Ordinal )
			&& name.Split( '_', 4 ) is [_, _, "tops" or "topl" or "bottom", var pattern] )
			return $"usnew_body_{pattern}";
		return name switch
		{
			"usbody_greenl" => "usnew_body_green",
			"usbody_tigerl" => "usnew_body_tiger",
			"vcbody_greenl" or "vcbody_greens" => "vcnew_body_green",
			"vcbody_brownl" or "vcbody_browns" => "vcnew_body_brown",
			"vcbody_blackl" or "vcbody_blacks" => "vcnew_body_black",
			"vcbody_greyl" => "vcnew_body_urban",
			"vcbody_parachutel" => "vcnew_body_parachute",
			// The low-detail version of gate_door_scissors_1.mdl.
			"gate_metal_scissors_lod.png" => "gate_metal_scissors_lod",
			// Other missing materials are only in another folder than the one the model looks in.
			_ => FindModelMaterial( name )
		};
	}

	/// <summary>
	/// Makes the material of the RPG-7's rocket, which ships with textures only, from that of the RPG-2's. Also gives the water buffalo its
	/// hide (<see cref="FindBuffaloHide"/>).
	/// </summary>
	internal override Material LoadExternalMaterial( string name )
	{
		Material hide = null;
		FindBuffaloHide( GetMaterialFileName( name ), ref hide );
		if ( hide is not null ) return hide;
		if ( GetMaterialFileName( name ) is not ("rpg7_missile" or "rpg7rocket") ) return null;
		lock ( _rpg7RocketLock )
		{
			if ( _rpg7RocketMaterial is { IsValid: true } ) return _rpg7RocketMaterial;
			var bindings = new SourceMaterialOverrides();
			foreach ( var (input, texture) in new[] { ("g_tColor", "diffuse"), ("g_tNormal", "normal"), ("g_tPhongExponent", "exponent") } )
				bindings.Textures[input] = GetSourceTexture( $"{ShellModelFolder}rpg7rocket_{texture}" ).GetFrame( 0 );
			return _rpg7RocketMaterial = CreateMaterialVariant( LoadContentMaterial( $"materials/{ShellModelFolder}rpg2rocket.vmt" ),
				$"source1/{Ident}/materials/{ShellModelFolder}rpg7rocket.vmat", bindings );
		}
	}

	/// <summary>What guns, launchers and vehicles fire. The materials have a folder of the same name.</summary>
	const string ShellModelFolder = "models/weapons/shells/";
	Material _rpg7RocketMaterial;
	readonly object _rpg7RocketLock = new();

	// Map entities and props

	internal override BspFormat CreateMapFormat() => new MapFormat();
	internal override IEnumerable<string> PlayerStartClasses => ["info_player_usa", "info_player_vc"];
	/// <summary>These entities draw their own models, which nothing else in the map places.</summary>
	internal override bool IsObjectiveFlag( string className ) => className is "vietnam_conquest_point" or "vietnam_ctf_point";
	internal override bool IsDemolitionObject( string className ) =>
		className is "vietnam_demolition_target" or "vietnam_demolition_controller";
	internal override bool SkipsTemplatedEntities => true;
	internal override bool LimitsDebrisCollision => true;
	internal override bool RespectsPropContents => true;
	internal override bool FadesDistantProps => true;
	internal override bool HidesPlayerClipsFromTraces => true;
	internal override bool BatchesMapCables => true;
	internal override bool LightsRopes => true;
	internal override bool LightsMapParticles => true;
	internal override bool SupportsParticlePrecipitation => true;
	internal override bool DrawsSpotlightBeams => true;
	/// <summary>
	/// Measured, not decoded. With all of the game's rules for beams in place (texture read raw, brightness from renderamt, color scale,
	/// fade, no dimming by viewing angle), the beams in Depot's hangars were brighter than in pictures of the game by the same share from
	/// every view.
	/// </summary>
	internal override float SpotlightBeamBrightnessScale => 0.38f;
	internal override bool RunsTrackTrains => true;
	internal override bool HangsPropsOnJoints => true;
	internal override bool ShowsGlowsInsideProps => true;
	internal override bool ShowsCyclers => true;

	/// <summary>
	/// The map's picture in the game's play menu. A map with _night_ in its name that has none gets the picture of the same place by day.
	/// </summary>
	internal override string FindMapThumbnail( string mapName )
	{
		return Find( mapName ) ?? Find( mapName.Replace( "_night_", "_", StringComparison.OrdinalIgnoreCase ) );

		string Find( string name ) => GetContentPath( $"materials/panorama/images/map_icons/playmenu/{name}.png" );
	}

	// Light, sky and post-processing of maps

	internal override bool ReadsTonemapCurves => true;
	internal override bool UsesSourceBloomAndExposure => true;
	/// <summary>Players' configs run it in its temporal mode (mat_ssao_mode 2). The game's default is off.</summary>
	internal override bool UsesSourceAmbientOcclusion => true;
	internal override bool DrawsSunShafts => true;
	internal override bool UsesRadialFog => true;
	/// <summary>The game itself draws them for only 400 to 1024 inches, by each map's env_cascade_light.</summary>
	internal override float SunShadowDistance => 6000;
	internal override bool JoinsLightProbeCells => true;
	internal override int SunShadowCascades => 3;
	/// <summary>
	/// The game has none. They would darken every tuft of grass from the inside and draw streaks on the ground around it.
	/// </summary>
	internal override bool CastsContactShadows => false;

	/// <summary>
	/// The game draws its sky live from env_sky and ignores skyname, which mostly names skies that don't exist. Every env_sky also names a
	/// picture of its finished sky, which the game shows instead when mat_sky_force_static is on.
	/// </summary>
	internal override string FindSkyPanorama( BspFile bsp, string contentRoot ) =>
		new[] { "env_sky", "env_atmosphere" }
			.SelectMany( name => bsp.Entities.Where( e => e.Get( "classname" ) == name ) )
			.Select( e => e.Get( "staticskytexpath" ) )
			.Where( path => !string.IsNullOrWhiteSpace( path ) )
			.Select( path => VmtFile.NormalizePath( path, ".vmt" ) )
			.FirstOrDefault( path => GetContentPath( path, contentRoot ) is not null );

	/// <summary>Draws the sky live, as the game does when mat_sky_force_static is 0, unless mcv_sky_live is off.</summary>
	internal override void ConfigureSky( GameObject sky, SkyBox2D box, BspFile bsp, string contentRoot ) =>
		LiveSky.Attach( this, sky, bsp, contentRoot );
}
