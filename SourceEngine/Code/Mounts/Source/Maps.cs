using System;
using System.Threading;

namespace Source1;

public abstract partial class SourceGameMount
{
	internal static readonly IReadOnlySet<string> CommonPlayerStarts = new HashSet<string>( ["info_player_start", "info_player_deathmatch", "info_player_counterterrorist", "info_player_terrorist", "info_player_teamspawn"], StringComparer.OrdinalIgnoreCase );
	internal virtual IEnumerable<string> PlayerStartClasses => [];
	internal IReadOnlySet<string> PlayerStarts { get; private set; } = CommonPlayerStarts;

	internal virtual string TriggerTag( string className ) => null;
	internal virtual (string Model, Func<GameObject, Component> Configure)? MapPickup( string className ) => null;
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
	/// <summary>VertexLitGeneric materials with $treeswayenabled move their vertices in the wind (Military Conflict: Vietnam's palms, rice and flags).</summary>
	internal virtual bool HasTreeSway => false;
	/// <summary>The game's own screen-space ambient occlusion in place of s&box's (Military Conflict: Vietnam's mat_ssao_mode 2).</summary>
	internal virtual bool HasMapAmbientOcclusion => false;
	/// <summary>Draws the light beams a map places with point_spotlight, such as under hangar lamps.</summary>
	internal virtual bool HasMapSpotlights => false;
	/// <summary>How bright those beams come out against the rule decoded from the game, where that rule alone comes out brighter than the game's own pictures.</summary>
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
	/// <summary>A bumped map surface keeps its reflection with $envmapmask or $basealphaenvmapmask, as CS:GO's LightmappedGeneric does. Off for MCV
	/// too until the shader has $envmaplightscale, which dims that reflection where the lightmap is dark: without it, the inside of Depot's hangars
	/// came out far lighter than in MCV.</summary>
	internal virtual bool HasBumpedEnvMask => false;
	/// <summary>What NPCs see, and blasts, go through a map's player clips. Traces then only find those people walk on, because the player's controller looks for the floor with one.</summary>
	internal virtual bool SeesThroughClips => false;
	/// <summary>The Sandbox's own collision rules let something with this tag touch only the map and bullets.</summary>
	internal const string LooseDebrisTag = "nocollide_props";
	/// <summary>Physics props flagged as debris pass through characters and each other.</summary>
	internal virtual bool HasLooseDebris => false;
	/// <summary>The material of a whole-sky picture that a map's own entity shows in place of the six-sided sky in its settings.</summary>
	internal virtual string SkyPanorama( BspFile bsp, string contentRoot ) => null;
	/// <summary>Lets a game add to the map's sky once it is built, such as to draw it live. Nothing by default.</summary>
	internal virtual void DressSky( GameObject sky, SkyBox2D box, BspFile bsp, string contentRoot ) { }

	internal static string GetMapPakRoot( string path ) => $"{Path.ChangeExtension( path, null )}/pak/";

	internal virtual BspFormat CreateMapFormat() => BspFormat.Default;
	internal virtual string MapEntityPatchPath( string map ) => null;
	private SourceFile? FindEntityPatch( FileIndex files, string map ) =>
		MapEntityPatchPath( map ) is { } path && files.Files.TryGetValue( path, out var file ) ? file : null;
	internal BspFormat MapFormat { get { lock ( indexLock ) return index.MapFormat; } }

	private sealed class MapImportEntry( SourceFile file, BspFormat format, IReadOnlySet<string> playerStarts, SourceFile? entityPatch )
	{
		public readonly Lazy<BspFile> Data = new( () =>
		{
			using var stream = file.Open();
			using var patch = entityPatch?.Open();
			return new BspFile( stream, format, playerStarts, patch );
		} );
		public int Users;
	}

	internal sealed class MapImport( BspFile data, Action release ) : IDisposable
	{
		public BspFile Data { get; } = data;
		private Action release = release;
		public void Dispose() => Interlocked.Exchange( ref release, null )?.Invoke();
	}

	internal MapImport BeginMapImport( string path )
	{
		var files = AcquireIndex();
		MapImportEntry entry;
		string filename;
		try
		{
			lock ( indexLock )
			{
				filename = ResolveContentFile( files, path );
				if ( !files.MapImports.TryGetValue( filename, out entry ) )
					files.MapImports.Add( filename, entry = new MapImportEntry( files.Files[filename], files.MapFormat, PlayerStarts, FindEntityPatch( files, filename ) ) );
				entry.Users++;
			}
		}
		catch
		{
			files.Dispose();
			throw;
		}

		void Release()
		{
			lock ( indexLock )
				if ( --entry.Users == 0 )
					files.MapImports.Remove( filename );
			files.Dispose();
		}
		try
		{
			return new MapImport( entry.Data.Value, Release );
		}
		catch
		{
			Release();
			throw;
		}
	}

	private void IndexMapPaks( FileIndex files, SourceIndexCache cache )
	{
		var maps = files.Resources.Where( resource => resource.Factory.Type == ResourceType.Scene ).ToArray();
		foreach ( var map in maps )
		{
			var root = GetMapPakRoot( map.Path );
			var file = files.Files[map.Path];
			BspPakArchive indexed;
			try
			{
				using var stream = file.Open();
				var header = new BspHeader( stream, files.MapFormat );
				using var patch = FindEntityPatch( files, map.Path )?.Open();
				var lump = BspFile.ReadEntityLump( stream, header, patch );
				var textures = cache is null ? BspFile.ReadDecalTextures( lump ) : cache.GetOrAdd(
					$"decals:{lump.UncompressedSize}:{SourceIndexCache.Hash( lump.Data )}", () => BspFile.ReadDecalTextures( lump ) );
				foreach ( var texture in textures )
					files.MapDecals.Add( (VmtFile.NormalizePath( texture, ".vmt" ), root) );

				indexed = new BspPakArchive( stream, file.Open, header, map.Path );
				files.Packages.Add( indexed );
			}
			catch ( Exception e ) when ( e is IOException or InvalidDataException or NotSupportedException )
			{
				var diagnostic = $"{map.Path}: BSP pak was not indexed: {e.Message}";
				files.Errors.Add( diagnostic );
				Log.Trace( diagnostic );
				continue;
			}

			files.MapFormat.IndexMap( map.Path, files.Files );
			files.ContentParents.Add( root, GetContentRoot( map.Path, "maps" ) );
			files.MapPaks.Add( root, indexed );
			foreach ( var path in indexed.GetFilePaths() )
			{
				// Per-prop vertex lighting is only read by its own map. Keep one copy of its index.
				if ( path.EndsWith( ".vhv", StringComparison.OrdinalIgnoreCase ) && !path.Contains( '/' ) ) continue;
				files.Add( $"{root}{path}", new SourceFile( path, indexed ) );
				if ( path.StartsWith( "sound/", StringComparison.OrdinalIgnoreCase ) )
					files.PackedAudioRoots.Add( root );
			}
		}
	}
}
