using System;

namespace Source1;

/// <summary>
/// The switches for what Military Conflict: Vietnam does that the other games' mounts don't. The shared code asks these members, and each
/// one changes nothing until a mount overrides it.
/// </summary>
public abstract partial class SourceGameMount
{
	private sealed partial class FileIndex
	{
		/// <summary>The paths of the models' materials by their file names, for <see cref="FindModelMaterial"/>.</summary>
		public Dictionary<string, string> ModelMaterials;
		/// <summary>The picture of <see cref="GetScopeRenderTarget"/>.</summary>
		public Texture ScopeRenderTarget;
	}

	// Particles

	/// <summary>
	/// Whether to read what CS:GO's branch adds to Source: animation layers that a pose parameter fades in, and more of what particle
	/// systems can do. That is colors by the light, simple alpha fades, a top speed, colors from a control point, dynamic lights, glows
	/// that walls hide, very short lives, and a cheaper system in place of a costly one. CS:GO itself has these too, but hasn't been tried
	/// with them.
	/// </summary>
	internal virtual bool HasFadedContent => false;
	/// <summary>
	/// Whether particle systems that make less than one particle a second make any. Otherwise they make none, because s&amp;box drops the
	/// fraction of a rate.
	/// </summary>
	internal virtual bool HasSlowEmitters => false;
	/// <summary>
	/// Whether particles that start at a parent system's particles end at once when the parent has none, as Source's do. Otherwise they
	/// live on at the effect's own place.
	/// </summary>
	internal virtual bool EndsParentlessParticles => false;
	/// <summary>
	/// Whether particle sprites that take their shape from one picture and their color from another are drawn that way. Otherwise both come
	/// from the picture with the shape.
	/// </summary>
	internal virtual bool HasTwoPartSprites => false;
	/// <summary>
	/// Whether glowing particle sprites are sorted together with smoke, sprite by sprite. Otherwise all glowing sprites on the map are
	/// drawn before or after all the smoke on it, whichever has its middle farther away, and a blast's smoke can hide the fire in front of
	/// it.
	/// </summary>
	internal virtual bool SortsGlowingSprites => false;
	/// <summary>
	/// Whether particle sprites keep to their material's limits on the screen: they fade out as they fill it ("$startfadesize"), and get no
	/// smaller or larger than set ("$minsize", "$maxsize").
	/// </summary>
	internal virtual bool LimitsSpriteSize => false;
	/// <summary>
	/// Whether particles of a PCF file whose material is Refract are drawn as refraction. Otherwise those particles aren't drawn.
	/// </summary>
	internal virtual bool RefractsParticles( string pcf ) => false;
	/// <summary>
	/// The particle system of a splash, or of a ripple when something enters the water too softly for a splash. Null leaves the white
	/// splashes of Half-Life 2.
	/// </summary>
	internal virtual string WaterParticle( WaterImpact.Sizes size ) => null;

	// Animations and models

	/// <summary>Whether an aiming pose that a model stores as two frames is read, as one of a single frame is.</summary>
	internal virtual bool HasTwoFramePoses => false;
	/// <summary>
	/// Whether clips of view models have more than one additive layer that holds the hands with IK. The hold then goes to the clip under
	/// the layers, once.
	/// </summary>
	internal virtual bool HasPlainLayers => false;
	/// <summary>The rules for reading a model's animations, from the switches above.</summary>
	internal MdlFile.LayerRules LayerRules => new( HasFadedContent, HasTwoFramePoses, HasPlainLayers );
	/// <summary>
	/// Whether a load that needs a model still being read on a worker waits without letting the main thread run anything else. The engine's
	/// own wait does run queued work, and whatever in that work asks for the same model, or for the prefab that needs it, gets null.
	/// </summary>
	internal virtual bool LoadsModelsUndisturbed => false;

	/// <summary>
	/// Whether a weapon asks for the spawn menu's picture of itself once the weapon is in a scene. Otherwise its prefab asks while the
	/// prefab is being built. Now and then that picture is worked on at once, asks for the unfinished prefab and gets null. The engine then
	/// keeps an empty picture, and the weapon's tile in the spawn menu stays empty until the game restarts.
	/// </summary>
	internal virtual bool HasLateWeaponPictures => false;

	/// <summary>Waits for a model that a worker is reading, for a mount with <see cref="LoadsModelsUndisturbed"/>.</summary>
	internal void WaitUndisturbed( Task reading )
	{
		if ( LoadsModelsUndisturbed )
			while ( reading?.IsCompleted == false ) { }
	}

	/// <summary>A readable name for a model's bodygroup, or null to keep the one in the model's file. Only the name changes.</summary>
	internal virtual string BodyGroupTitle( string model, string part ) => null;
	/// <summary>A readable name for a choice of a model's bodygroup, or null to keep the one in the model's file.</summary>
	internal virtual string BodyGroupChoiceTitle( string model, string part, int choice, int count ) => null;
	/// <summary>
	/// Whether a model with two eyeballs gets the bones eye_L and eye_R at their centers, with the eyeballs skinned to them, so
	/// that tools that turn eye bones (the Sandbox's eye poser) can turn them. Unposed, the bones sit still and change nothing.
	/// </summary>
	internal virtual bool HasEyeBones => false;
	/// <summary>The path of a model whose face shapes this model borrows if it has none of its own, or null.</summary>
	internal virtual string FaceShapeDonor( string model ) => null;

	/// <summary>Registers more versions of a game's models, beside those that its files hold.</summary>
	private protected virtual void MountModels( MountContext context, IEnumerable<string> models ) { }

	// Materials

	/// <summary>
	/// Whether a material that asks for a frame its texture doesn't have gets the first frame, as in Source. Otherwise the material fails
	/// to load.
	/// </summary>
	internal virtual bool WrapsMissingTextureFrames => false;
	/// <summary>
	/// Whether water is drawn the way Military Conflict: Vietnam does it: with ripples in world space that can follow a flow map, and
	/// reflections that are added on top. Also whether a material with $beachfoam draws surf.
	/// </summary>
	internal virtual bool HasFlowingWater => false;
	/// <summary>Whether VertexLitGeneric materials with $treeswayenabled move their vertices in the wind.</summary>
	internal virtual bool HasTreeSway => false;
	/// <summary>
	/// Whether an $alphatestreference of 0 means the usual cutoff, as in Source. Otherwise it means a surface without holes.
	/// </summary>
	internal virtual bool ZeroAlphaReferenceIsDefault => false;
	/// <summary>Whether $phong of LightmappedGeneric puts a highlight of the sun on map surfaces, as in CS:GO.</summary>
	internal virtual bool HasWorldPhong => false;
	/// <summary>Whether $srgbtint tints a surface, as in CS:GO.</summary>
	internal virtual bool HasSrgbTint => false;
	/// <summary>Whether materials can name the plain white texture that Source's engine makes itself ("white").</summary>
	internal virtual bool HasWhiteTexture => false;
	/// <summary>The name of the material to use when a model names one that its game doesn't ship, or null.</summary>
	internal virtual string ReplacementMaterial( string name ) => null;

	/// <summary>The file name of a material in lower case, without the folder and extension that a model may name it with.</summary>
	private protected static string MaterialName( string name )
	{
		name = name[(name.LastIndexOfAny( ['/', '\\'] ) + 1)..].ToLowerInvariant();
		return name.EndsWith( ".vmt", StringComparison.Ordinal ) ? name[..^".vmt".Length] : name;
	}

	/// <summary>
	/// Finds a material by its file name alone in all folders under materials/models, or null. The result has no extension and doesn't
	/// start with materials/.
	/// </summary>
	private protected string FindModelMaterial( string name )
	{
		Dictionary<string, string> names;
		lock ( indexLock )
			names = index.ModelMaterials ??= index.Files.Keys
				.Where( path => path.StartsWith( "materials/models/", StringComparison.OrdinalIgnoreCase )
					&& path.EndsWith( ".vmt", StringComparison.OrdinalIgnoreCase ) )
				.Select( path => path["materials/".Length..^".vmt".Length] )
				.GroupBy( path => path[(path.LastIndexOf( '/' ) + 1)..], StringComparer.OrdinalIgnoreCase )
				.ToDictionary( group => group.Key, group => group.Order( StringComparer.OrdinalIgnoreCase ).First(),
					StringComparer.OrdinalIgnoreCase );
		return names.GetValueOrDefault( MaterialName( name ) );
	}

	/// <summary>CS:GO's _rt_SniperScope: the picture that the lenses of all its scopes show. The scope in use draws it.</summary>
	internal Texture GetScopeRenderTarget()
	{
		lock ( indexLock )
		{
			return index.ScopeRenderTarget ??= Texture.CreateRenderTarget().WithSize( 1024, 1024 )
				.WithFormat( ImageFormat.RGBA8888 ).WithInitialColor( Color.Black )
				.Create( $"source1/{Ident}/_rt_sniperscope" );
		}
	}

	// Map entities and props

	/// <summary>
	/// What turns a prop of this model into something to use, such as a box of supplies: given the prop, it adds and returns the component.
	/// Null for scenery.
	/// </summary>
	internal virtual Func<GameObject, Component> PropUse( Model model ) => null;
	/// <summary>Whether an entity is a flag that belongs to a game mode. The map keeps these flags hidden.</summary>
	internal virtual bool IsObjectiveFlag( string className ) => false;
	/// <summary>
	/// Whether an entity is an explosive that belongs to a game mode, or a crate that hands them out. The map keeps both hidden.
	/// </summary>
	internal virtual bool IsDemolitionObject( string className ) => false;
	/// <summary>
	/// Whether to leave out what a point_template holds until something spawns it, such as a plane's wreckage. Nothing spawns it here yet.
	/// </summary>
	internal virtual bool HoldsTemplates => false;
	/// <summary>The tag that lets something touch only the map and bullets, by the Sandbox game's own collision rules.</summary>
	internal const string LooseDebrisTag = "nocollide_props";
	/// <summary>Whether physics props flagged as debris pass through characters and each other.</summary>
	internal virtual bool HasLooseDebris => false;
	/// <summary>
	/// Whether static props stop only what their models' $contents say. Some models stop neither people nor bullets, and are only there to
	/// block the view of bots.
	/// </summary>
	internal virtual bool HasPassableProps => false;
	/// <summary>Whether props are left out beyond the distance that the map gives them.</summary>
	internal virtual bool FadesDistantProps => false;
	/// <summary>
	/// Whether NPCs see, and blasts go, through a map's player clips. Traces then only find the clips that people walk on, because the
	/// player's controller looks for the floor with a trace.
	/// </summary>
	internal virtual bool SeesThroughClips => false;
	/// <summary>Whether a map's still cables are all drawn at once, and swing on the graphics card.</summary>
	internal virtual bool DrawsCablesTogether => false;
	/// <summary>Whether ropes have the light of the place where they hang. Otherwise they are as bright by night as by day.</summary>
	internal virtual bool LightsRopes => false;
	/// <summary>
	/// Whether to play the effects that a map places with info_particle_system, such as chimney smoke, insects and blowing leaves.
	/// </summary>
	internal virtual bool HasMapParticles => false;
	/// <summary>
	/// Whether a func_precipitation of the particle type plays the three particle systems that the map names around the viewer, as in
	/// CS:GO. func_precipitation_blocker then keeps the particles out of its volume.
	/// </summary>
	internal virtual bool HasParticlePrecipitation => false;
	/// <summary>Whether to draw the light beams that a map places with point_spotlight, such as under hangar lamps.</summary>
	internal virtual bool HasMapSpotlights => false;
	/// <summary>
	/// Multiplies the brightness of those beams, for a game whose own pictures show them darker than Source's rule makes them.
	/// </summary>
	internal virtual float MapSpotlightBeamScale => 1;
	/// <summary>
	/// The path of the picture that stands for a map in s&amp;box's menus. Null looks for one beside the map, where Garry's Mod has them.
	/// </summary>
	/// <param name="map">The name of the map's file, without its folder and extension.</param>
	internal virtual string MapPicture( string map ) => null;
	/// <summary>Whether props move that a map puts on a func_tracktrain, such as a plane that lands in the distance.</summary>
	internal virtual bool HasMapTrains => false;

	// The light and look of maps

	/// <summary>Whether a map's env_tonemap_controller also picks a tonemapping curve and the brightness that goes into it.</summary>
	internal virtual bool HasTonemapCurves => false;
	/// <summary>Whether only bright light takes part in bloom, and the exposure follows Source's own rule.</summary>
	internal virtual bool HasWeightedBloom => false;
	/// <summary>Whether to use the game's own screen-space ambient occlusion instead of s&amp;box's.</summary>
	internal virtual bool HasMapAmbientOcclusion => false;
	/// <summary>Whether a light_environment with volumetrics draws sun shafts.</summary>
	internal virtual bool HasMapSunShafts => false;
	/// <summary>Whether fog thickens with the distance from the eye. Otherwise it thickens with the depth ahead of the eye.</summary>
	internal virtual bool HasRadialFog => false;
	/// <summary>
	/// How far from the viewer the sun's live shadows are drawn, in inches, and in how many layers (cascades). Only the baked shadows are
	/// farther out. 0 leaves either number to the engine.
	/// </summary>
	internal virtual (float Range, int Layers) SunShadows => default;
	/// <summary>Whether the sun also casts the engine's contact shadows: short ones, worked out from what is on the screen.</summary>
	internal virtual bool HasContactShadows => true;
	/// <summary>
	/// The material of a picture of the whole sky, which one of the map's entities names, or null. It takes the place of the six-sided sky
	/// in the map's settings.
	/// </summary>
	internal virtual string SkyPanorama( BspFile bsp, string contentRoot ) => null;
	/// <summary>Lets a game add to the map's sky once it is built, such as to draw it live.</summary>
	internal virtual void DressSky( GameObject sky, SkyBox2D box, BspFile bsp, string contentRoot ) { }

	// NPCs, and weapons in third person

	/// <summary>
	/// Whether an NPC that is put down a little above the ground falls onto it. The engine gives an NPC's body to physics only when it
	/// leaves or reaches the ground, so one that starts out in the air with a still body would hang there and never do anything.
	/// </summary>
	internal virtual bool NpcsFallWhenSpawned => false;
	/// <summary>Whether a player's body has the skeleton that the poses for holding weapons are made for.</summary>
	internal virtual bool FitsWeaponHolds( Model body ) => body?.ResourcePath == "models/citizen_human/human.vmdl";
	/// <summary>
	/// Whether held guns hang by their main bone alone, even if their model has a hand bone too. Otherwise a gun's hand bone goes to the
	/// holder's hand.
	/// </summary>
	internal virtual bool IgnoresHandBones => false;
	/// <summary>Whether a weapon that has such a pose is placed in the hand of this body by the pose's own anchor.</summary>
	internal virtual bool AnchorsWeaponHold( Model body ) => true;
}
