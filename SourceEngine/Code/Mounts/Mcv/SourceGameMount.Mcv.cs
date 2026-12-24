using System;

namespace Source1;

/// <summary>
/// What Military Conflict: Vietnam does that the other games' mounts don't. The shared code asks here, and every answer is the one that
/// changes nothing until a mount overrides it.
/// </summary>
public abstract partial class SourceGameMount
{
	private sealed partial class FileIndex
	{
		public Dictionary<string, string> ModelMaterials;
		public Texture ScopeRenderTarget;
	}

	/// <summary>
	/// Reads what CS:GO's branch fades: animation layers by a pose parameter, particle colors by the light, and costly particle
	/// systems to a cheaper one. CS:GO itself has all three, but hasn't been tried with them.
	/// </summary>
	internal virtual bool HasFadedContent => false;
	/// <summary>Whether particle systems that make less than one particle a second make any. s&box drops the fraction of a rate.</summary>
	internal virtual bool HasSlowEmitters => false;
	/// <summary>Whether a model's aiming poses of two frames are read, as ones of a single frame are.</summary>
	internal virtual bool HasTwoFramePoses => false;
	/// <summary>Whether particles that start at a parent system's particles end at once when it has none, as Source's do. Otherwise they live on at the effect's own place.</summary>
	internal virtual bool EndsParentlessParticles => false;
	/// <summary>Whether particle sprites that take their shape from one picture and their color from another are drawn so. Otherwise both come from the shape's.</summary>
	internal virtual bool HasTwoPartSprites => false;
	/// <summary>
	/// Whether glowing particle sprites are sorted together with smoke, sprite by sprite. Otherwise all glowing sprites on the map are drawn
	/// before or after all the smoke on it, whichever has its middle farther away, and a blast's smoke can hide the fire in front of it.
	/// </summary>
	internal virtual bool SortsGlowingSprites => false;
	/// <summary>Whether particle sprites keep to their material's limits on screen: fading out as they fill it ("$startfadesize"), and no smaller or larger than set ("$minsize").</summary>
	internal virtual bool LimitsSpriteSize => false;
	/// <summary>The particle system of a splash, or of a ripple when something enters too softly for one. Null leaves the white ones of Half-Life 2.</summary>
	internal virtual string WaterParticle( WaterImpact.Sizes size ) => null;
	/// <summary>Whether its view models' clips have more than one additive layer that holds the hands with IK. The hold then goes to the clip under them, once.</summary>
	internal virtual bool HasPlainLayers => false;
	/// <summary>
	/// A load that needs a model still being read on a worker waits without letting the main thread run anything else. The engine's
	/// own wait does run queued work, and whatever in there asks for the same model, or for the prefab that needs it, gets null.
	/// </summary>
	internal virtual bool LoadsModelsUndisturbed => false;
	/// <summary>
	/// An NPC put down a little above the ground falls onto it. The engine gives an NPC's body to physics only when it leaves or
	/// reaches the ground, so one that starts out in the air with a still body would hang there and never do anything.
	/// </summary>
	internal virtual bool NpcsFallWhenSpawned => false;
	/// <summary>A material that asks for a frame its texture doesn't have gets the first, as in Source, instead of failing to load.</summary>
	internal virtual bool WrapsMissingTextureFrames => false;
	/// <summary>The material to use when a model names one its game doesn't ship.</summary>
	internal virtual string ReplacementMaterial( string name ) => null;
	/// <summary>A readable name for a model's bodygroup, or null to keep the one in its files. Only names change.</summary>
	internal virtual string BodyGroupTitle( string model, string part ) => null;
	/// <summary>A readable name for a choice of a model's bodygroup, or null to keep the one in its files.</summary>
	internal virtual string BodyGroupChoiceTitle( string model, string part, int choice, int count ) => null;
	/// <summary>
	/// Whether a model with two eyeballs gets the bones eye_L and eye_R at their centres, with the eyeballs skinned to them, so
	/// that tools that turn eye bones (the Sandbox's eye poser) can turn them. Unposed, they sit still and change nothing.
	/// </summary>
	internal virtual bool HasEyeBones => false;
	/// <summary>A model whose face shapes a model without any of its own borrows, or null.</summary>
	internal virtual string FaceShapeDonor( string model ) => null;

	/// <summary>The file name of a material as a model names it, with or without a folder and extension.</summary>
	private protected static string MaterialName( string name )
	{
		name = name[(name.LastIndexOfAny( ['/', '\\'] ) + 1)..].ToLowerInvariant();
		return name.EndsWith( ".vmt", StringComparison.Ordinal ) ? name[..^".vmt".Length] : name;
	}

	/// <summary>A material by its file name alone, wherever the models' materials keep it.</summary>
	private protected string FindModelMaterial( string name )
	{
		Dictionary<string, string> names;
		lock ( indexLock )
			names = index.ModelMaterials ??= index.Files.Keys.Where( path => path.StartsWith( "materials/models/", StringComparison.OrdinalIgnoreCase ) && path.EndsWith( ".vmt", StringComparison.OrdinalIgnoreCase ) )
				.Select( path => path["materials/".Length..^".vmt".Length] ).GroupBy( path => path[(path.LastIndexOf( '/' ) + 1)..], StringComparer.OrdinalIgnoreCase )
				.ToDictionary( group => group.Key, group => group.Order( StringComparer.OrdinalIgnoreCase ).First(), StringComparer.OrdinalIgnoreCase );
		return names.GetValueOrDefault( MaterialName( name ) );
	}

	/// <summary>Registers more versions of a game's models, beside the ones its files are.</summary>
	private protected virtual void MountModels( MountContext context, IEnumerable<string> models ) { }

	internal MdlFile.LayerRules LayerRules => new( HasFadedContent, HasTwoFramePoses, HasPlainLayers );

	/// <summary>Waits for a model that a worker is reading, for a mount that <see cref="LoadsModelsUndisturbed"/>.</summary>
	internal void WaitUndisturbed( Task reading )
	{
		if ( LoadsModelsUndisturbed )
			while ( reading?.IsCompleted == false ) { }
	}

	/// <summary>CS:GO's _rt_SniperScope, the picture the lenses of its scopes show. The scope in use draws it.</summary>
	internal Texture GetScopeRenderTarget()
	{
		lock ( indexLock )
		{
			return index.ScopeRenderTarget ??= Texture.CreateRenderTarget().WithSize( 1024, 1024 )
				.WithFormat( ImageFormat.RGBA8888 ).WithInitialColor( Color.Black )
				.Create( $"source1/{Ident}/_rt_sniperscope" );
		}
	}

	/// <summary>What makes a prop of this model something to use, such as a box of supplies. Null for scenery.</summary>
	internal virtual Func<GameObject, Component> PropUse( Model model ) => null;
	/// <summary>Flags that belong to a game mode. The map holds them hidden.</summary>
	internal virtual bool IsObjectiveFlag( string className ) => false;
	/// <summary>Explosives, and the crates that hand them out, that belong to a game mode. The map holds them hidden.</summary>
	internal virtual bool IsDemolitionObject( string className ) => false;
	/// <summary>Leave out what a point_template holds until something spawns it, such as a plane's wreckage. Nothing spawns it here yet.</summary>
	internal virtual bool HoldsTemplates => false;
	/// <summary>A map's env_tonemap_controller also picks a tonemapping curve and the brightness it is given.</summary>
	internal virtual bool HasTonemapCurves => false;
	/// <summary>Plays the effects a map places with info_particle_system, such as chimney smoke, insects and blowing leaves.</summary>
	internal virtual bool HasMapParticles => false;
	/// <summary>
	/// A func_precipitation of the particle type plays the three particle systems the map names around the viewer, as CS:GO's does, and
	/// func_precipitation_blocker keeps them out of its volume.
	/// </summary>
	internal virtual bool HasParticlePrecipitation => false;
	/// <summary>Particles of this PCF whose material is Refract are drawn as refraction. Otherwise those particles aren't drawn.</summary>
	internal virtual bool RefractsParticles( string pcf ) => false;
	/// <summary>VertexLitGeneric materials with $treeswayenabled move their vertices in the wind.</summary>
	internal virtual bool HasTreeSway => false;
	/// <summary>The game's own screen-space ambient occlusion in place of s&box's.</summary>
	internal virtual bool HasMapAmbientOcclusion => false;
	/// <summary>How far from the viewer the sun's shadows are drawn, and in how many layers. Beyond that there are the baked ones. 0 is what the engine does.</summary>
	internal virtual (float Range, int Layers) SunShadows => default;
	/// <summary>Leaves out props beyond the distance the map gives them.</summary>
	internal virtual bool FadesDistantProps => false;
	/// <summary>Draws a map's still cables all at once, and swings them on the graphics card.</summary>
	internal virtual bool DrawsCablesTogether => false;
	/// <summary>Ropes have the light of where they hang. Otherwise they are as bright by night as by day.</summary>
	internal virtual bool LightsRopes => false;
	/// <summary>Draws the light beams a map places with point_spotlight, such as under hangar lamps.</summary>
	internal virtual bool HasMapSpotlights => false;
	/// <summary>How bright those beams come out against Source's rule, where that alone comes out brighter than the game's own pictures.</summary>
	internal virtual float MapSpotlightBeamScale => 1;
	/// <summary>A light_environment with volumetrics draws sun shafts.</summary>
	internal virtual bool HasMapSunShafts => false;
	/// <summary>Fog thickens with the distance from the eye instead of the depth ahead of it.</summary>
	internal virtual bool HasRadialFog => false;
	/// <summary>Only bright light takes part in bloom, and the exposure follows Source's own rule.</summary>
	internal virtual bool HasWeightedBloom => false;
	/// <summary>An $alphatestreference of 0 means the usual cutoff, as in Source, instead of a surface without holes.</summary>
	internal virtual bool ZeroAlphaReferenceIsDefault => false;
	/// <summary>LightmappedGeneric's $phong lights a sun highlight on map surfaces, as CS:GO's does.</summary>
	internal virtual bool HasWorldPhong => false;
	/// <summary>What NPCs see, and blasts, go through a map's player clips. Traces then only find those people walk on, because the player's controller looks for the floor with one.</summary>
	internal virtual bool SeesThroughClips => false;
	/// <summary>The Sandbox's own collision rules let something with this tag touch only the map and bullets.</summary>
	internal const string LooseDebrisTag = "nocollide_props";
	/// <summary>Physics props flagged as debris pass through characters and each other.</summary>
	internal virtual bool HasLooseDebris => false;
	/// <summary>Static props go by what their models are made of ($contents), and some of those are only there for the eyes of bots.</summary>
	internal virtual bool HasPassableProps => false;
	/// <summary>The material of a whole-sky picture that a map's own entity shows in place of the six-sided sky in its settings.</summary>
	internal virtual string SkyPanorama( BspFile bsp, string contentRoot ) => null;
	/// <summary>Lets a game add to the map's sky once it is built, such as to draw it live. Nothing by default.</summary>
	internal virtual void DressSky( GameObject sky, SkyBox2D box, BspFile bsp, string contentRoot ) { }

	/// <summary>Whether a player's body has the skeleton that the holds are made for.</summary>
	internal virtual bool FitsWeaponHolds( Model body ) => body?.ResourcePath == "models/citizen_human/human.vmdl";
	/// <summary>Whether a weapon with a hold is placed for it on this body.</summary>
	internal virtual bool AnchorsWeaponHold( Model body ) => true;
}
