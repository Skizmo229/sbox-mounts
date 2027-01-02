using System;

namespace Source1;

/// <summary>
/// Switches for what the Source branch of Military Conflict: Vietnam and CS:GO does differently. Shared code asks them, and a mount turns
/// them on by overriding them. The defaults are how all other mounts behave.
/// </summary>
public abstract partial class SourceGameMount
{
	// Particles

	/// <summary>
	/// Reads the particle functions that CS:GO's branch added: color by the light, simple alpha fades, a maximum velocity, color from a
	/// control point, dynamic lights, glows that walls hide, and cheaper systems in place of costly ones. Also raises lifetimes that are
	/// too short for s&amp;box to end. Otherwise all of this is ignored. CS:GO's own mount hasn't been tried with it.
	/// </summary>
	internal virtual bool SupportsCsgoParticles => false;
	/// <summary>
	/// Whether particles that are locked to a control point only follow its position, unless their file says that they turn with it too, as
	/// in Source. Otherwise they always do both.
	/// </summary>
	internal virtual bool LocksParticlesWithoutTurning => false;
	/// <summary>
	/// Emits particles for systems that make less than one a second. Otherwise they make none, because s&amp;box drops the fraction.
	/// </summary>
	internal virtual bool SupportsFractionalEmissionRates => false;
	/// <summary>
	/// Ends particles that start at a parent system's particles when the parent has none, and keeps the others from being locked to their
	/// control point instead, as in Source. Otherwise all of them live on at the effect's origin.
	/// </summary>
	internal virtual bool EndsOrphanedParticles => false;
	/// <summary>
	/// Draws $dualsequence sprites with the shape of their first sequence and the color of their second. Otherwise the first gives both.
	/// </summary>
	internal virtual bool SupportsDualSequenceSprites => false;
	/// <summary>
	/// Sorts additive sprites among smoke, one by one. Otherwise all additive sprites of a map are drawn before or after all of its smoke,
	/// whichever has its center farther away, and a blast's smoke can hide the fire in front of it.
	/// </summary>
	internal virtual bool SortsAdditiveSprites => false;
	/// <summary>Fades sprites out as they fill the screen ($startfadesize and $endfadesize). Otherwise these limits are ignored.</summary>
	internal virtual bool FadesScreenFillingSprites => false;
	/// <summary>Hides effects beyond the "maximum draw distance" of their definition. Otherwise they are drawn at any distance.</summary>
	internal virtual bool LimitsParticleDrawDistance => false;
	/// <summary>
	/// Whether particles of a PCF file whose material is Refract are drawn. Only counts with <see cref="SupportsCsgoParticles"/>.
	/// </summary>
	internal virtual bool DrawsRefractParticles( string pcfPath ) => true;
	/// <summary>The particle system of a splash or ripple, or null for the white splashes of Half-Life 2.</summary>
	internal virtual string GetWaterParticle( WaterImpact.Sizes size ) => null;

	// Animations

	/// <summary>Reads animation layers that a pose parameter fades in. Otherwise they are left out.</summary>
	internal virtual bool ReadsFadedLayers => false;
	/// <summary>
	/// Reads aim poses that a model stores as two frames. Otherwise only those of one frame count, and such a model can't aim.
	/// </summary>
	internal virtual bool ReadsTwoFramePoses => false;
	/// <summary>
	/// Applies the hands' IK hold of a view model's clip once, below its additive layers. Otherwise every layer applies it, and the holds
	/// add up.
	/// </summary>
	internal virtual bool AppliesHandIkOnce => false;
	/// <summary>The three switches above, for the reader of a model's animations.</summary>
	internal MdlFile.LayerRules LayerRules => new( ReadsFadedLayers, ReadsTwoFramePoses, AppliesHandIkOnce );

	// Models

	/// <summary>
	/// Blocks the main thread while a worker reads a model that is needed at once. Otherwise the engine runs queued work meanwhile, and
	/// whatever in it asks for the same model, or for the prefab that needs it, gets null.
	/// </summary>
	internal virtual bool BlocksWhileModelsLoad => false;
	/// <summary>
	/// Leaves it to a weapon in the scene to ask for its spawn menu thumbnail. Otherwise the weapon's prefab asks while it is being built.
	/// If the thumbnail is then made right away, it finds no prefab, and the tile stays empty until the game restarts.
	/// </summary>
	internal virtual bool DefersWeaponIcons => false;
	/// <summary>
	/// Adds the bones eye_L and eye_R at the centers of a model's two eyeballs, for the Sandbox's eye poser. Otherwise it can't turn them.
	/// </summary>
	internal virtual bool AddsEyeBones => false;
	/// <summary>The model whose face shapes a model borrows if it has none, or null.</summary>
	internal virtual string GetFaceShapeDonor( string modelPath ) => null;
	/// <summary>A readable name for a model's bodygroup, or null to keep the one in its file.</summary>
	internal virtual string GetBodyGroupTitle( string modelPath, string part ) => null;
	/// <summary>A readable name for a choice of a bodygroup, or null to keep the one in the model's file.</summary>
	internal virtual string GetBodyGroupChoiceTitle( string modelPath, string part, int choice, int count ) => null;
	/// <summary>Changes what a model's file says about its animations, where that is wrong or missing.</summary>
	internal virtual void CorrectSequences( string modelPath, SourceModelSequenceData[] sequences ) { }
	/// <summary>Adds bodies and joints to a model whose game has no collision file for it.</summary>
	/// <param name="bones">The bones' places in the model, in the order of their names.</param>
	internal virtual void AddMissingRagdoll( ModelBuilder builder, string modelPath, string[] boneNames, Transform[] bones ) { }
	/// <summary>Registers models that the mount makes itself, beside those in the game's files.</summary>
	private protected virtual void MountExtraModels( MountContext context, IEnumerable<string> models ) { }

	// Materials

	/// <summary>
	/// Shows a texture's first frame when a material asks for one that the texture doesn't have, as Source does. Otherwise the material
	/// fails to load.
	/// </summary>
	internal virtual bool FallsBackToFirstTextureFrame => false;
	/// <summary>
	/// Draws water with ripples in world space, which can follow a $flowmap, and with reflections added on top. Otherwise it is drawn by
	/// the shader that the other games share.
	/// </summary>
	internal virtual bool DrawsFlowingWater => false;
	/// <summary>
	/// Draws UnlitTwoTexture materials with $beachfoam as surf. Otherwise the patterns in their texture show as red, green and blue.
	/// </summary>
	internal virtual bool DrawsBeachFoam => false;
	/// <summary>Moves VertexLitGeneric materials with $treeswayenabled in the wind. Otherwise they stand still.</summary>
	internal virtual bool SupportsTreeSway => false;
	/// <summary>Reads an $alphatestreference of 0 as the usual cutoff, as Source does. Otherwise it closes the surface's holes.</summary>
	internal virtual bool IgnoresZeroAlphaReference => false;
	/// <summary>Gives LightmappedGeneric surfaces with $phong a highlight of the sun, as in CS:GO. Otherwise they have none.</summary>
	internal virtual bool SupportsWorldPhong => false;
	/// <summary>Tints a surface by $srgbtint, as in CS:GO. Otherwise it is ignored.</summary>
	internal virtual bool SupportsSrgbTint => false;
	/// <summary>Provides the plain white texture "white", which Source's engine makes itself. Otherwise materials can't use it.</summary>
	internal virtual bool ProvidesWhiteTexture => false;
	/// <summary>The material to use when a model names one that the game doesn't ship, or null.</summary>
	internal virtual string FindReplacementMaterial( string name ) => null;

	// Map entities and props

	/// <summary>
	/// What makes a prop of this model usable, such as a box of supplies, or null for scenery. Given the prop, it adds and returns the
	/// component.
	/// </summary>
	internal virtual Func<GameObject, Component> GetPropInteraction( Model model ) => null;
	/// <summary>Whether an entity is a flag of one game mode. The map keeps these hidden (<see cref="Mcv.MapObjectives"/>).</summary>
	internal virtual bool IsObjectiveFlag( string className ) => false;
	/// <summary>Whether an entity is an explosive of one game mode, or a crate that hands them out. The map keeps both hidden.</summary>
	internal virtual bool IsDemolitionObject( string className ) => false;
	/// <summary>
	/// Leaves out the entities that a point_template holds, such as a plane's wreckage. Otherwise they are there from the start. Nothing
	/// spawns them later in either case.
	/// </summary>
	internal virtual bool SkipsTemplatedEntities => false;
	/// <summary>
	/// Lets props that are flagged as debris pass through characters and each other, by <see cref="WorldCollisionOnlyTag"/>. Otherwise they
	/// bump into both.
	/// </summary>
	internal virtual bool LimitsDebrisCollision => false;
	/// <summary>The tag of what touches only the map and bullets, by the Sandbox game's collision rules.</summary>
	internal const string WorldCollisionOnlyTag = "nocollide_props";
	/// <summary>
	/// Gives a static prop no collision if its model's $contents stop neither people nor bullets. Such models only block the view of bots.
	/// Otherwise they are solid.
	/// </summary>
	internal virtual bool RespectsPropContents => false;
	/// <summary>Fades props out at the distance that the map gives them. Otherwise they show at any distance.</summary>
	internal virtual bool FadesDistantProps => false;
	/// <summary>
	/// Lets sight lines and blasts through player clips. Otherwise these stop them. Clips that people walk on always do, because the
	/// player's controller finds the floor with a trace.
	/// </summary>
	internal virtual bool HidesPlayerClipsFromTraces => false;
	/// <summary>
	/// Draws all of a map's still cables at once and swings them on the graphics card. Otherwise each cable draws itself, which is slow.
	/// </summary>
	internal virtual bool BatchesMapCables => false;
	/// <summary>Lights ropes by the place where they hang. Otherwise they are as bright by night as by day.</summary>
	internal virtual bool LightsRopes => false;
	/// <summary>
	/// Darkens the effects of info_particle_system by the light around them, as far as each effect asks for it. Otherwise smoke is as
	/// bright by night as by day.
	/// </summary>
	internal virtual bool LightsMapParticles => false;
	/// <summary>
	/// Plays CS:GO's particle precipitation: the three systems that a func_precipitation names, around the viewer, but not inside a
	/// func_precipitation_blocker. Otherwise these entities are left out.
	/// </summary>
	internal virtual bool SupportsParticlePrecipitation => false;
	/// <summary>Draws the light beams of point_spotlight, such as under hangar lamps. Otherwise they are left out.</summary>
	internal virtual bool DrawsSpotlightBeams => false;
	/// <summary>Brightness of those beams, relative to what Source's formula gives.</summary>
	internal virtual float SpotlightBeamBrightnessScale => 1;
	/// <summary>
	/// Moves props that hang on a func_tracktrain, such as a plane that lands in the distance. Otherwise they stand still.
	/// </summary>
	internal virtual bool RunsTrackTrains => false;
	/// <summary>
	/// Hangs props such as chandeliers and signs on the map's phys_ragdollconstraint and phys_hinge. Otherwise they fall to the floor.
	/// </summary>
	internal virtual bool HangsPropsOnJoints => false;
	/// <summary>Shows a glow although the prop that it's on is around it, such as a chandelier. Otherwise the prop's shape hides it.</summary>
	internal virtual bool ShowsGlowsInsideProps => false;
	/// <summary>Shows the people of cycler entities. Otherwise they are left out.</summary>
	internal virtual bool ShowsCyclers => false;
	/// <summary>The picture of a map for s&amp;box's menus. Null looks for one beside the map, where Garry's Mod has them.</summary>
	/// <param name="mapName">The map's file name, without its extension.</param>
	internal virtual string FindMapThumbnail( string mapName ) => null;

	// Light, sky and post-processing of maps

	/// <summary>
	/// Uses the tonemapping curve and exposure scale that env_tonemap_controller picks. Otherwise the curve is linear.
	/// </summary>
	internal virtual bool ReadsTonemapCurves => false;
	/// <summary>Lets only bright light bloom, and sets the exposure by Source's own rule. Otherwise s&amp;box does both.</summary>
	internal virtual bool UsesSourceBloomAndExposure => false;
	/// <summary>Uses CS:GO's screen-space ambient occlusion. Otherwise the player's camera uses s&amp;box's.</summary>
	internal virtual bool UsesSourceAmbientOcclusion => false;
	/// <summary>Draws sun shafts for a light_environment with volumetrics. Otherwise there are none.</summary>
	internal virtual bool DrawsSunShafts => false;
	/// <summary>Thickens fog with the distance from the eye. Otherwise it thickens with the depth ahead of the eye.</summary>
	internal virtual bool UsesRadialFog => false;
	/// <summary>
	/// How far from the viewer the sun casts live shadows, in inches. Only the baked shadows are farther out. 0 leaves it to the engine.
	/// </summary>
	internal virtual float SunShadowDistance => 0;
	/// <summary>
	/// Joins the cells of a map that have about the same light, for fewer light probe volumes. Otherwise each cell has its own, and s&amp;box
	/// searches all of these for each moving model in every frame.
	/// </summary>
	internal virtual bool JoinsLightProbeCells => false;
	/// <summary>How many cascades those shadows have. 0 leaves it to the engine.</summary>
	internal virtual int SunShadowCascades => 0;
	/// <summary>
	/// Adds the engine's contact shadows to the sun: short ones, traced in screen space. On by default.
	/// </summary>
	internal virtual bool CastsContactShadows => true;
	/// <summary>
	/// The material of a panorama that one of the map's entities names. It replaces the six-sided sky in the map's settings. Null keeps
	/// that.
	/// </summary>
	internal virtual string FindSkyPanorama( BspFile bsp, string contentRoot ) => null;
	/// <summary>Called once the map's sky is built, to add to it or draw it live.</summary>
	internal virtual void ConfigureSky( GameObject sky, SkyBox2D box, BspFile bsp, string contentRoot ) { }

	// NPCs, and weapons in third person

	/// <summary>
	/// Lets an NPC that spawns above the ground fall onto it. Otherwise it hangs there and never acts, because the engine gives an NPC's
	/// body to physics only when it leaves or reaches the ground.
	/// </summary>
	internal virtual bool DropsSpawnedNpcs => false;
	/// <summary>Whether a player's body has the skeleton that the poses for holding weapons are made for.</summary>
	internal virtual bool SupportsWeaponHolds( Model body ) => body?.ResourcePath == "models/citizen_human/human.vmdl";
	/// <summary>Places a weapon in this body's hand by the anchor of its hold pose. Otherwise its grip is aligned to the wrist.</summary>
	internal virtual bool AnchorsWeaponHold( Model body ) => true;
	/// <summary>Hangs held guns by their main bone. Otherwise a gun's hand bone, if its model has one, goes to the holder's hand.</summary>
	internal virtual bool IgnoresHandBones => false;

	// What the switches need

	/// <summary>Waits for a model that a worker is reading, if <see cref="BlocksWhileModelsLoad"/> is on.</summary>
	internal void BlockUntilRead( Task pendingRead )
	{
		if ( BlocksWhileModelsLoad )
			while ( pendingRead?.IsCompleted == false ) { }
	}

	/// <summary>A material's file name in lower case, without the folder and extension that a model may give.</summary>
	private protected static string GetMaterialFileName( string name )
	{
		name = name[(name.LastIndexOfAny( ['/', '\\'] ) + 1)..].ToLowerInvariant();
		return name.EndsWith( ".vmt", StringComparison.Ordinal ) ? name[..^".vmt".Length] : name;
	}

	/// <summary>Finds a material by its file name in any folder under materials/models, or null.</summary>
	/// <returns>The path without materials/ and the extension.</returns>
	private protected string FindModelMaterial( string name )
	{
		Dictionary<string, string> pathsByName;
		lock ( indexLock )
			pathsByName = index.ModelMaterials ??= index.Files.Keys
				.Where( path => path.StartsWith( "materials/models/", StringComparison.OrdinalIgnoreCase )
					&& path.EndsWith( ".vmt", StringComparison.OrdinalIgnoreCase ) )
				.Select( path => path["materials/".Length..^".vmt".Length] )
				.GroupBy( path => path[(path.LastIndexOf( '/' ) + 1)..], StringComparer.OrdinalIgnoreCase )
				.ToDictionary( group => group.Key, group => group.Order( StringComparer.OrdinalIgnoreCase ).First(),
					StringComparer.OrdinalIgnoreCase );
		return pathsByName.GetValueOrDefault( GetMaterialFileName( name ) );
	}

	/// <summary>CS:GO's _rt_SniperScope: the texture on the lenses of all scopes. The scope in use draws it.</summary>
	internal Texture GetScopeRenderTarget()
	{
		lock ( indexLock )
		{
			return index.ScopeRenderTarget ??= Texture.CreateRenderTarget().WithSize( 1024, 1024 )
				.WithFormat( ImageFormat.RGBA8888 ).WithInitialColor( Color.Black )
				.Create( $"source1/{Ident}/_rt_sniperscope" );
		}
	}

	private sealed partial class FileIndex
	{
		/// <summary>The paths of the models' materials by file name, for <see cref="FindModelMaterial"/>.</summary>
		public Dictionary<string, string> ModelMaterials;
		public Texture ScopeRenderTarget;
	}
}
