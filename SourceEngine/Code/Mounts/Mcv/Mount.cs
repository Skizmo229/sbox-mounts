using System;
using Source1.Valve;

namespace Source1.Mcv;

/// <summary>
/// Military Conflict: Vietnam, built on a 2018 branch of CS:GO. This file has what the mount switches on (<see cref="SourceGameMount"/>
/// says what each switch does), and where the parts of the gameplay add what they offer. The folders beside it hold those parts.
/// </summary>
public sealed partial class MilitaryConflictVietnam : ValveGameMount
{
	public override string Ident => "mcv";
	public override string Title => "Military Conflict: Vietnam";
	public override long AppId => 1012110;
	protected override string ContentDirectory => "vietnam";
	/// <summary>The engine's own folder, for vgui/black: the plain black that Saigon, Notre Dam and three more maps use.</summary>
	protected override string[] SharedDirectories => [EngineDirectory];
	const string EngineDirectory = "platform";

	/// <summary>
	/// Leaves out add-ons and files downloaded from servers, which are content roots of their own and not folders of the game. Of the
	/// engine's folder it takes only the materials.
	/// </summary>
	private protected override IEnumerable<ContentSource> FindContent( InitializeContext context ) =>
		base.FindContent( context )?.Select( source => source with
		{
			Include = source.Path.StartsWith( EngineDirectory, StringComparison.OrdinalIgnoreCase ) ? IsMaterial : IsGameFile
		} );

	static bool IsGameFile( string path ) => !path.StartsWith( "custom/", StringComparison.OrdinalIgnoreCase )
		&& !path.StartsWith( "download/", StringComparison.OrdinalIgnoreCase );

	static bool IsMaterial( string path ) => path.StartsWith( "materials/", StringComparison.OrdinalIgnoreCase );

	// Maps

	internal override BspFormat CreateMapFormat() => new MapFormat();
	internal override IEnumerable<string> PlayerStartClasses => ["info_player_usa", "info_player_vc"];
	/// <summary>These entities draw their own models, which nothing else in the map places.</summary>
	internal override bool IsObjectiveFlag( string className ) => className is "vietnam_conquest_point" or "vietnam_ctf_point";
	internal override bool IsDemolitionObject( string className ) =>
		className is "vietnam_demolition_target" or "vietnam_demolition_controller";
	/// <summary>
	/// The map's picture in the game's own play menu. A night version of a map isn't part of the game and has none, so
	/// it gets the picture of the same place by day.
	/// </summary>
	internal override string MapPicture( string map )
	{
		return Find( map ) ?? Find( map.Replace( "_night_", "_", StringComparison.OrdinalIgnoreCase ) );

		string Find( string name ) => GetContentPath( $"materials/panorama/images/map_icons/playmenu/{name}.png" );
	}
	internal override bool HoldsTemplates => true;
	internal override bool HasLooseDebris => true;
	internal override bool HasPassableProps => true;
	internal override bool FadesDistantProps => true;
	internal override bool SeesThroughClips => true;
	internal override bool DrawsCablesTogether => true;
	internal override bool LightsRopes => true;

	// The light and look of maps

	internal override bool HasTonemapCurves => true;
	internal override bool HasWeightedBloom => true;
	internal override bool HasRadialFog => true;
	/// <summary>Players' configs run the ambient occlusion in its temporal mode (mat_ssao_mode 2). The game's default is off.</summary>
	internal override bool HasMapAmbientOcclusion => true;
	internal override bool HasMapSunShafts => true;
	/// <summary>The game itself draws them for only 400 to 1024 inches, as each map's env_cascade_light says.</summary>
	internal override (float Range, int Layers) SunShadows => (6000, 3);
	/// <summary>
	/// The game has none. They would darken every tuft of grass from the inside and draw streaks on the ground around it.
	/// </summary>
	internal override bool HasContactShadows => false;
	internal override bool HasMapSpotlights => true;
	internal override bool HasMapTrains => true;
	/// <summary>
	/// This number is measured, not decoded. With every rule for beams read from the game in place (texture read raw, brightness from
	/// renderamt, color scale, fade, no dimming by viewing angle), the beams in Depot's hangars still came out brighter than in pictures of
	/// the game, by the same share from every view. The scale brings them down to match.
	/// </summary>
	internal override float MapSpotlightBeamScale => 0.38f;

	/// <summary>
	/// The game draws its sky and clouds live from env_sky and ignores skyname, which mostly names skies that don't exist. Every
	/// env_sky also names a picture of its finished sky, which the game shows in its place when mat_sky_force_static is on.
	/// </summary>
	internal override string SkyPanorama( BspFile bsp, string contentRoot ) =>
		new[] { "env_sky", "env_atmosphere" }
			.SelectMany( name => bsp.Entities.Where( e => e.Get( "classname" ) == name ) )
			.Select( e => e.Get( "staticskytexpath" ) )
			.Where( path => !string.IsNullOrWhiteSpace( path ) )
			.Select( path => VmtFile.NormalizePath( path, ".vmt" ) )
			.FirstOrDefault( path => GetContentPath( path, contentRoot ) is not null );

	/// <summary>
	/// Draws the sky live, as the game does when mat_sky_force_static is 0, unless mcv_sky_live is off. The picture of
	/// <see cref="SkyPanorama"/> was taken from the game's live sky.
	/// </summary>
	internal override void DressSky( GameObject sky, SkyBox2D box, BspFile bsp, string contentRoot ) =>
		LiveSky.Attach( this, sky, bsp, contentRoot );

	// Particles

	internal override bool HasMapParticles => true;
	internal override bool HasParticlePrecipitation => true;
	/// <summary>
	/// For Depot's falling embers. Without it, the flames of embers that aren't there yet burn as one ball of fire that follows the view.
	/// </summary>
	internal override bool EndsParentlessParticles => true;
	internal override bool HasSlowEmitters => true;
	/// <summary>
	/// For the smoke of Depot's fires, of helicopters' dust and of burning people. Without it the smoke glows orange in places, because its
	/// sheet of pictures has fire on it too.
	/// </summary>
	internal override bool HasTwoPartSprites => true;
	/// <summary>For the fireballs of rockets and shells.</summary>
	internal override bool SortsGlowingSprites => true;
	/// <summary>For smoke, fire and splashes right in front of the eye, and the glow of flares far away.</summary>
	internal override bool LimitsSpriteSize => true;
	/// <summary>
	/// The game has three particle systems for each size and picks one at random. It gives a bullet a size of 8 to 12, and sizes from 8 up
	/// get the large ones.
	/// </summary>
	internal override string WaterParticle( WaterImpact.Sizes size ) => size switch
	{
		WaterImpact.Sizes.Ripple => "vientam_water_wake_surface_small_",
		WaterImpact.Sizes.Small => "impact_water_small_",
		_ => "impact_water_large_"
	} + Game.Random.Int( 1, 3 );
	/// <summary>
	/// Only the streaks of rain. The heat haze of explosions, fire and muzzle smoke is in other PCFs and isn't drawn yet.
	/// </summary>
	internal override bool RefractsParticles( string pcf ) =>
		pcf.Equals( "particles/vietnam_precipitation_effects.pcf", StringComparison.OrdinalIgnoreCase );
	/// <summary>This switch is also for animation layers that a pose parameter fades in.</summary>
	internal override bool HasFadedContent => true;

	// Materials

	internal override string ResolveShader( string shader ) => shader == "character" ? "vertexlitgeneric" : base.ResolveShader( shader );
	internal override bool HasFlowingWater => true;
	internal override bool HasTreeSway => true;
	internal override bool HasWorldPhong => true;
	internal override bool HasSrgbTint => true;
	internal override bool HasWhiteTexture => true;
	internal override bool ZeroAlphaReferenceIsDefault => true;
	/// <summary>For the view through the gas mask, whose material asks for frame 1 of a normal map that has one frame.</summary>
	internal override bool WrapsMissingTextureFrames => true;

	/// <summary>
	/// Several soldiers still name the uniforms they had before each was merged into one texture: usnew_body_tops_jungle
	/// and usnew_body_bottom_jungle are now both usnew_body_jungle.
	/// </summary>
	internal override string ReplacementMaterial( string name )
	{
		name = MaterialName( name );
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
			// The far version of gate_door_scissors_1.mdl.
			"gate_metal_scissors_lod.png" => "gate_metal_scissors_lod",
			// Other missing materials are only in another folder than the one the model looks in.
			_ => FindModelMaterial( name )
		};
	}

	/// <summary>
	/// The RPG-7's rocket ships with textures but no material. This makes one from the RPG-2 rocket's material and those textures. It also
	/// gives the water buffalo its hide (<see cref="FindHide"/>).
	/// </summary>
	internal override Material LoadExternalMaterial( string name )
	{
		Material hide = null;
		FindHide( MaterialName( name ), ref hide );
		if ( hide is not null ) return hide;
		if ( MaterialName( name ) is not ("rpg7_missile" or "rpg7rocket") ) return null;
		lock ( _rocketLock )
		{
			if ( _rocket is { IsValid: true } ) return _rocket;
			var bindings = new SourceMaterialOverrides();
			foreach ( var (input, texture) in new[] { ("g_tColor", "diffuse"), ("g_tNormal", "normal"), ("g_tPhongExponent", "exponent") } )
				bindings.Textures[input] = GetSourceTexture( $"{Rounds}rpg7rocket_{texture}" ).GetFrame( 0 );
			return _rocket = CreateMaterialVariant( LoadContentMaterial( $"materials/{Rounds}rpg2rocket.vmt" ),
				$"source1/{Ident}/materials/{Rounds}rpg7rocket.vmat", bindings );
		}
	}
	Material _rocket;
	readonly object _rocketLock = new();

	// Models

	/// <summary>The folder with the models of what guns, launchers and vehicles fire.</summary>
	const string Rounds = "models/weapons/shells/";

	internal override bool HasVtxTopology => true;
	/// <summary>The field of view while firing from the hip, in degrees. Aiming down the sights narrows it to 54.</summary>
	internal override float ViewModelFov => 64;
	/// <summary>
	/// For the melee weapons of a squad of soldiers. Holding one takes a pose from a soldier's model, and that model may belong to one of
	/// the squad and still be loading.
	/// </summary>
	internal override bool LoadsModelsUndisturbed => true;
	/// <summary><see cref="WeaponOptions"/> gives every weapon its picture.</summary>
	internal override bool HasLateWeaponPictures => true;
	internal override bool NpcsFallWhenSpawned => true;
	internal override string BodyGroupTitle( string model, string part ) => SoldierParts.Title( model, part );
	internal override string BodyGroupChoiceTitle( string model, string part, int choice, int count ) =>
		SoldierParts.Choice( model, part, choice, count );
	internal override bool HasEyeBones => true;
	/// <summary>The soldiers' heads have no face shapes of their own. The older class models of the same side have the game's.</summary>
	internal override string FaceShapeDonor( string model ) => System.IO.Path.GetFileName( model )?.ToLowerInvariant() switch
	{
		{ } file when file.StartsWith( "soldier_vc_", StringComparison.Ordinal ) => "models/player/vc_assault.mdl",
		{ } file when file.StartsWith( "soldier_", StringComparison.Ordinal ) => "models/player/us_assault.mdl",
		_ => null
	};

	/// <summary>
	/// Adds a prop for each view model of a weapon, such as models/weapons/view_models/view_v_ak47. The Sandbox game's spawn menu leaves
	/// out weapon models named v_*, because view models don't work as props. These ones do, and have a name that the menu shows.
	/// </summary>
	private protected override void MountModels( MountContext context, IEnumerable<string> models )
	{
		const string weapons = "models/weapons/", view = weapons + "v_";
		// Folders are left out because they hold the soldiers' arms, and v_fist because it is an empty model that only shows such arms.
		var viewModels = models.Where( path => path.StartsWith( view, StringComparison.OrdinalIgnoreCase )
			&& path.IndexOf( '/', view.Length ) < 0
			&& !path.Equals( view + "fist.mdl", StringComparison.OrdinalIgnoreCase ) );
		foreach ( var path in viewModels )
			context.Add( ResourceType.Model, $"{weapons}view_models/view_{path[weapons.Length..]}", new ViewModelPropLoader( path ) );
		context.Add( ResourceType.Text, Spawnlist.Folder, new SpawnlistFolder { Flags = ResourceFlags.DeveloperOnly } );
		if ( Gameplay.Vehicles ) AddVehicleModels( context );
		if ( Gameplay.Npcs ) AddNpcModels( context );
		if ( Gameplay.Objects ) AddObjectModels( context );
	}

	// The spawn menu

	/// <summary>
	/// The pages that this mount has in the Sandbox game's spawn menu, in the order of the menu. What the installed game has no files for
	/// is left out.
	/// </summary>
	internal List<SpawnPage> SpawnPages()
	{
		var pages = new List<SpawnPage>();
		if ( Gameplay.Npcs ) ListNpcs( pages );
		if ( Gameplay.Weapons ) ListWeapons( pages );
		if ( Gameplay.Vehicles ) ListVehicles( pages );
		if ( Gameplay.Objects ) ListObjects( pages );
		return
		[
			.. pages.Select( page => page with
			{
				Sections =
				[
					.. page.Sections
						.Select( section => section with { Items = [.. section.Items.Where( HasItem )] } )
						.Where( section => section.Items.Length > 0 )
				]
			} ).Where( page => page.Sections.Length > 0 )
		];

		bool HasItem( SpawnItem item ) => GetByPath( item.Path ) is not null;
	}

	/// <summary>A heading of the spawn menu with these entities under it, by their own titles.</summary>
	static SpawnSection Section( string title, IEnumerable<EntityDefinition> entities ) =>
		new( title, [.. entities.Select( entity => new SpawnItem( entity.Title, entity.Path ) )] );

	/// <summary>
	/// The same for entities whose titles start with a label, such as Animal: Chicken. Under a heading that isn't needed.
	/// </summary>
	static SpawnSection SectionWithoutLabels( string title, IEnumerable<EntityDefinition> entities ) =>
		new( title, [.. entities.Select( entity => new SpawnItem( entity.Title.Split( ": " )[^1], entity.Path ) )] );

	// The parts of the gameplay. Each implements some of these methods in its folder, and a method whose folder isn't there does nothing.

	/// <summary>NPCs: adds the page of soldiers, zombies and animals.</summary>
	partial void ListNpcs( List<SpawnPage> pages );
	/// <summary>Weapons: adds the page of weapons.</summary>
	partial void ListWeapons( List<SpawnPage> pages );
	/// <summary>Vehicles: adds the pages of ground vehicles, boats, emplaced weapons, heavy weapons and what can be towed.</summary>
	partial void ListVehicles( List<SpawnPage> pages );
	/// <summary>Objects: adds the page of supplies and things to place.</summary>
	partial void ListObjects( List<SpawnPage> pages );

	/// <summary>Vehicles: adds the models of the guns on tripods, in the pose they stand in.</summary>
	partial void AddVehicleModels( MountContext context );
	/// <summary>NPCs: adds the soldiers that the spawn menu's pictures show.</summary>
	partial void AddNpcModels( MountContext context );
	/// <summary>Objects: adds the models of the crates of weapons.</summary>
	partial void AddObjectModels( MountContext context );
	/// <summary>Weapons: adds a weapon for each of the game's scripts.</summary>
	partial void AddWeapons( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities );
	/// <summary>NPCs: adds the soldiers, who carry those weapons.</summary>
	partial void AddSoldiers( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities );
	/// <summary>Vehicles: adds the vehicles and the guns on tripods.</summary>
	partial void AddVehicles( MountContext context );
	/// <summary>Aircraft: adds the sounds and guns of aircraft.</summary>
	partial void AddAircraft( MountContext context );
	/// <summary>NPCs: puts fish into a map's func_fish_pool.</summary>
	partial void StockPool( MapEntity pool, GameObject world, ref Component placed );
	/// <summary>Vehicles: places the gun of a map's prop_mountedgun_*, and leaves other entities alone.</summary>
	partial void PlaceMountedGun( MapEntity entity, GameObject world, BspFile bsp, ref Component placed );
	/// <summary>NPCs: finds the water buffalo's hide, for a material that is it.</summary>
	partial void FindHide( string name, ref Material hide );

	private protected override IEnumerable<EntityDefinition> WeaponDefinitions( IEnumerable<SourceModelWeaponData> scripts )
	{
		var entities = new List<EntityDefinition>();
		if ( Gameplay.Weapons ) AddWeapons( scripts, entities );
		if ( Gameplay.Npcs ) AddSoldiers( scripts, entities );
		return entities;
	}

	/// <summary>
	/// Adds the vehicles after everything else, because their prefabs are built from models that the mount itself puts together.
	/// </summary>
	protected override Task Mount( MountContext context )
	{
		var mounted = base.Mount( context );
		if ( Gameplay.Vehicles ) AddVehicles( context );
		if ( Gameplay.Aircraft ) AddAircraft( context );
		return mounted;
	}

	/// <summary>Places what a part of the gameplay makes of a map entity: fish in a pool, or a gun on its tripod.</summary>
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

	// What the parts read from the game's files

	Pictures _pictures;
	/// <summary>The game's pictures of weapons.</summary>
	internal Pictures Pictures => _pictures ??= new( this );

	/// <summary>
	/// Reads one of the game's text files in KeyValues format. Returns its first block, or null if the game doesn't have the file.
	/// </summary>
	/// <param name="path">The file's path in the game's content.</param>
	/// <param name="stray">Text to take out of the file before it is read, because it would break the format.</param>
	internal VmtNode ReadResource( string path, string stray = null )
	{
		if ( !TryOpenContentFile( path, out var stream ) ) return null;
		using var reader = new System.IO.StreamReader( stream );
		var text = reader.ReadToEnd();
		return ScriptManifest.Parse( stray is null ? text : text.Replace( stray, "" ), path, message => Log.Trace( message ) )
			.FirstOrDefault( node => node.IsBlock );
	}
}
