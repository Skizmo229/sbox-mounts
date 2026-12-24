using System;
using Source1.Valve;

namespace Source1.Mcv;

internal sealed class MilitaryConflictMapFormat : LaterMapFormat
{
	/// <summary>Static prop version 12 is CS:GO's version 11 followed by the prop's LOD distance scale.</summary>
	internal override PropLayout StaticProps( int version ) => version == 12
		? new( 84, TintOffset: 64, ScaleOffset: 76 ) : base.StaticProps( version );
	internal override bool HasDetailSprites => true;
	internal override bool HasThinBrushSides => true;
	internal override bool HasBakedSunAmount => true;
	internal override bool BakesBumpMappedProps => true;
	internal override int? MultiblendLump => 63;

	/// <summary>The trigger flag is also on thousands of ordinary walls and floors, up to two in five of a map's surfaces.</summary>
	internal override bool IsTriggerSurface( string material ) => material.StartsWith( "tools/toolstrigger", StringComparison.OrdinalIgnoreCase )
		|| material.Equals( "tools/toolsocclusion", StringComparison.OrdinalIgnoreCase );
}

/// <summary>Military Conflict: Vietnam, built on a 2018 branch of CS:GO.</summary>
public sealed partial class MilitaryConflictVietnam : ValveGameMount
{
	internal override BspFormat CreateMapFormat() => new MilitaryConflictMapFormat();
	internal override string ResolveShader( string shader ) => shader == "character" ? "vertexlitgeneric" : base.ResolveShader( shader );
	internal override bool HasVtxTopology => true;
	/// <summary>From the hip. The sights narrow it to 54 (<see cref="Firearm"/>).</summary>
	internal override float ViewModelFov => 64;

	/// <summary>Objectives draw their own models, which nothing else in the map places.</summary>
	internal override bool IsObjectiveFlag( string className ) => className is "vietnam_conquest_point" or "vietnam_ctf_point";
	internal override bool IsDemolitionObject( string className ) => className is "vietnam_demolition_target" or "vietnam_demolition_controller";
	internal override bool HoldsTemplates => true;
	internal override bool HasTonemapCurves => true;
	internal override bool HasMapParticles => true;
	internal override bool HasParticlePrecipitation => true;
	/// <summary>Depot's falling embers: without this, the flames of embers not there yet burn as one ball of fire that follows the view.</summary>
	internal override bool EndsParentlessParticles => true;
	internal override bool HasSlowEmitters => true;
	/// <summary>The smoke of Depot's fires, of helicopters' dust and of burning people: without this it glows orange in places, as its sheet has fire on it too.</summary>
	internal override bool HasTwoPartSprites => true;
	/// <summary>The fireballs of rockets and shells.</summary>
	internal override bool SortsGlowingSprites => true;
	/// <summary>Smoke, fire and splashes right in front of the eye, and the glow of flares far away.</summary>
	internal override bool LimitsSpriteSize => true;
	/// <summary>Three of each, picked from at random. The game gives a bullet a size of 8 to 12, and those from 8 up are the large ones.</summary>
	internal override string WaterParticle( WaterImpact.Sizes size ) => size switch
	{
		WaterImpact.Sizes.Ripple => "vientam_water_wake_surface_small_",
		WaterImpact.Sizes.Small => "impact_water_small_",
		_ => "impact_water_large_"
	} + Game.Random.Int( 1, 3 );
	/// <summary>The rain's streaks. The heat haze of explosions, fire and muzzle smoke, in other PCFs, isn't drawn yet.</summary>
	internal override bool RefractsParticles( string pcf ) => pcf.Equals( "particles/vietnam_precipitation_effects.pcf", StringComparison.OrdinalIgnoreCase );
	internal override bool HasTreeSway => true;
	/// <summary>Players' configs run it temporal (mat_ssao_mode 2); the game's default is off.</summary>
	internal override bool HasMapAmbientOcclusion => true;
	/// <summary>The game stops at 400 to 1024, as each map's env_cascade_light says.</summary>
	internal override (float Range, int Layers) SunShadows => (6000, 3);
	internal override bool FadesDistantProps => true;
	internal override bool DrawsCablesTogether => true;
	internal override bool LightsRopes => true;
	internal override bool HasMapSpotlights => true;
	/// <summary>
	/// Measured, not decoded: with every beam rule read from the game in place (texture read raw, brightness from renderamt, colour scale,
	/// fade, no dimming by viewing angle), the beams in Depot's hangars still came out brighter than in the game's own pictures, by the
	/// same share from every view; this brings them down to match.
	/// </summary>
	internal override float MapSpotlightBeamScale => 0.38f;
	internal override bool HasMapSunShafts => true;
	internal override bool HasWeightedBloom => true;
	internal override bool HasRadialFog => true;
	internal override bool ZeroAlphaReferenceIsDefault => true;
	internal override bool HasWorldPhong => true;
	// The gas mask's view asks for frame 1 of a normal map with one.
	internal override bool WrapsMissingTextureFrames => true;

	/// <summary>
	/// The game draws its sky and clouds live from env_sky and ignores skyname, which mostly names skies that don't exist. Every
	/// env_sky also names a picture of its finished sky, which the game shows in its place when mat_sky_force_static is on.
	/// </summary>
	internal override string SkyPanorama( BspFile bsp, string contentRoot ) =>
		new[] { "env_sky", "env_atmosphere" }.SelectMany( name => bsp.Entities.Where( e => e.Get( "classname" ) == name ) )
			.Select( e => e.Get( "staticskytexpath" ) ).Where( path => !string.IsNullOrWhiteSpace( path ) )
			.Select( path => VmtFile.NormalizePath( path, ".vmt" ) ).FirstOrDefault( path => GetContentPath( path, contentRoot ) is not null );

	/// <summary>The game draws its sky live when mat_sky_force_static is 0, which the still picture above was taken from; so does this, unless mcv_sky_live is off.</summary>
	internal override void DressSky( GameObject sky, SkyBox2D box, BspFile bsp, string contentRoot ) =>
		Mcv.LiveSky.Attach( this, sky, box, bsp, contentRoot );

	/// <summary>
	/// The Sandbox game's spawn menu leaves out weapon models named v_*, because viewmodels don't work as props. Here are ones
	/// that do, under a name it shows: models/weapons/view_models/view_v_ak47.
	/// </summary>
	private protected override void MountModels( MountContext context, IEnumerable<string> models )
	{
		const string weapons = "models/weapons/", view = weapons + "v_";
		// The folder in there holds the soldiers' arms, and the fists are an empty model for those.
		foreach ( var path in models.Where( path => path.StartsWith( view, StringComparison.OrdinalIgnoreCase ) && path.IndexOf( '/', view.Length ) < 0
			&& !path.Equals( view + "fist.mdl", StringComparison.OrdinalIgnoreCase ) ) )
			context.Add( ResourceType.Model, $"{weapons}view_models/view_{path[weapons.Length..]}", new ViewModelPropLoader( path ) );
		if ( Gameplay.Vehicles ) AddVehicleModels( context );
		if ( Gameplay.Npcs ) AddNpcModels( context );
		if ( Gameplay.Objects ) AddObjectModels( context );
	}

	#region Parts

	// What each part adds. One whose folder isn't there adds nothing.
	partial void AddVehicleModels( MountContext context );
	partial void AddNpcModels( MountContext context );
	partial void AddObjectModels( MountContext context );
	partial void AddWeapons( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities );
	partial void AddSoldiers( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities );
	partial void AddVehicles( MountContext context );
	partial void AddAircraft( MountContext context );
	partial void StockPool( MapEntity pool, GameObject world, ref Component placed );
	partial void PlaceMountedGun( MapEntity entity, GameObject world, BspFile bsp, ref Component placed );
	partial void FindHide( string name, ref Material hide );

	private protected override IEnumerable<EntityDefinition> WeaponDefinitions( IEnumerable<SourceModelWeaponData> scripts )
	{
		var entities = new List<EntityDefinition>();
		if ( Gameplay.Weapons ) AddWeapons( scripts, entities );
		if ( Gameplay.Npcs ) AddSoldiers( scripts, entities );
		return entities;
	}

	/// <summary>Vehicles go last, because their prefabs are built from models that are put together here.</summary>
	protected override Task Mount( MountContext context )
	{
		var mounted = base.Mount( context );
		if ( Gameplay.Vehicles ) AddVehicles( context );
		if ( Gameplay.Aircraft ) AddAircraft( context );
		return mounted;
	}

	internal override Component CreateMapPoint( MapEntity entity, GameObject world, BspFile bsp, string contentRoot )
	{
		Component placed = null;
		if ( entity.Get( "classname" ) == "func_fish_pool" )
		{
			if ( Gameplay.Npcs ) StockPool( entity, world, ref placed );
		}
		else if ( Gameplay.Vehicles ) PlaceMountedGun( entity, world, bsp, ref placed );
		return placed;
	}

	#endregion

	/// <summary>The folder of what guns, launchers and vehicles fire.</summary>
	const string Rounds = "models/weapons/shells/";

	Pictures _pictures;
	internal Pictures Pictures => _pictures ??= new( this );

	internal override bool HasLooseDebris => true;
	internal override bool HasPassableProps => true;
	internal override bool HasFadedContent => true;
	internal override bool SeesThroughClips => true;
	// A squad's blades need the pose of a soldier who may be among them, and still be loading.
	internal override bool LoadsModelsUndisturbed => true;
	internal override bool NpcsFallWhenSpawned => true;
	internal override string BodyGroupTitle( string model, string part ) => SoldierParts.Title( model, part );
	internal override string BodyGroupChoiceTitle( string model, string part, int choice, int count ) => SoldierParts.Choice( model, part, choice, count );
	internal override bool HasEyeBones => true;
	// The soldiers' heads have no face shapes of their own; the older class models of their side have the game's.
	internal override string FaceShapeDonor( string model ) => System.IO.Path.GetFileName( model )?.ToLowerInvariant() switch
	{
		{ } file when file.StartsWith( "soldier_vc_", StringComparison.Ordinal ) => "models/player/vc_assault.mdl",
		{ } file when file.StartsWith( "soldier_", StringComparison.Ordinal ) => "models/player/us_assault.mdl",
		_ => null
	};

	/// <param name="stray">What to leave out wherever it is.</param>
	internal VmtNode ReadResource( string path, string stray = null )
	{
		if ( !TryOpenContentFile( path, out var stream ) ) return null;
		using var reader = new System.IO.StreamReader( stream );
		var text = reader.ReadToEnd();
		return ScriptManifest.Parse( stray is null ? text : text.Replace( stray, "" ), path, message => Log.Trace( message ) ).FirstOrDefault( node => node.IsBlock );
	}

	internal override IEnumerable<string> PlayerStartClasses => ["info_player_usa", "info_player_vc"];

	/// <summary>
	/// Several soldiers still name the uniforms they had before each was merged into one texture: usnew_body_tops_jungle
	/// and usnew_body_bottom_jungle are now both usnew_body_jungle.
	/// </summary>
	internal override string ReplacementMaterial( string name )
	{
		name = MaterialName( name );
		if ( name.StartsWith( "usnew_body_", StringComparison.Ordinal ) && name.Split( '_', 4 ) is [_, _, "tops" or "topl" or "bottom", var pattern] )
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
			// Others are only kept in another folder than the model looks in.
			_ => FindModelMaterial( name )
		};
	}

	/// <summary>The RPG-7's rocket ships with textures but no material. It is the RPG-2's with those textures.</summary>
	internal override Material LoadExternalMaterial( string name )
	{
		Material hide = null;
		FindHide( MaterialName( name ), ref hide );
		if ( hide is not null ) return hide;
		if ( MaterialName( name ) is not ("rpg7_missile" or "rpg7rocket") ) return null;
		lock ( _rocketLock )
		{
			if ( _rocket is { IsValid: true } ) return _rocket;
			const string folder = "models/weapons/shells/";
			var bindings = new SourceMaterialOverrides();
			foreach ( var (input, texture) in new[] { ("g_tColor", "diffuse"), ("g_tNormal", "normal"), ("g_tPhongExponent", "exponent") } )
				bindings.Textures[input] = GetSourceTexture( $"{folder}rpg7rocket_{texture}" ).GetFrame( 0 );
			return _rocket = CreateMaterialVariant( LoadContentMaterial( $"materials/{folder}rpg2rocket.vmt" ), $"source1/{Ident}/materials/{folder}rpg7rocket.vmat", bindings );
		}
	}
	Material _rocket;
	readonly object _rocketLock = new();

	public override string Ident => "mcv";
	public override string Title => "Military Conflict: Vietnam";
	public override long AppId => 1012110;
	protected override string ContentDirectory => "vietnam";

	// Add-ons and server downloads are separate content roots, not folders of the game's own.
	private protected override IEnumerable<ContentSource> FindContent( InitializeContext context ) =>
		base.FindContent( context )?.Select( source => source with { Include = IsGameFile } );

	static bool IsGameFile( string path ) => !path.StartsWith( "custom/", StringComparison.OrdinalIgnoreCase )
		&& !path.StartsWith( "download/", StringComparison.OrdinalIgnoreCase );
}
