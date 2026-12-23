using System;

namespace Source1;

public abstract partial class SourceGameMount : BaseGameMount
{
	public abstract long AppId { get; }
	public override long? SteamAppId => AppId;
	public virtual GameRules GameRules { get; } = new();
	internal virtual float ViewModelFov => ViewModel.DefaultFieldOfView;
	protected internal virtual ViewModelMotion.Settings ViewModelMovement => ViewModelMotion.Settings.Default;
	internal virtual bool HasVtxTopology => false;
	internal virtual bool HasMixedVtxLayouts => false;
	internal virtual void ConfigureSequenceEvents( SourceModelSequenceData[] sequences ) { }
	protected abstract string ContentDirectory { get; }
	internal virtual void PlayNpcEvent( Sandbox.Npcs.BaseNpc npc, SourceModelSequenceData sequence, SourceModelSequenceData.Event evt, AnimationPlayer player ) { }

	protected internal virtual string[] VoicePatterns( string prefix, VoiceLine line ) => [];
	protected internal virtual string FallbackCubemap => null;

	private FileIndex index = new();
	private IEnumerable<ContentSource> contentSources;
	private readonly object indexLock = new();

	private protected readonly record struct ResourceFactory( ResourceType Type, Func<string, Sandbox.Mounting.ResourceLoader> Create );

	private protected static readonly Dictionary<string, ResourceFactory> FileTypes = new( StringComparer.OrdinalIgnoreCase )
	{
		{ ".bsp", new( ResourceType.Scene, static path => new MapLoader( path ) ) },
		{ ".mdl", new( ResourceType.Model, static path => new ModelLoader( path ) ) },
		{ ".vmt", new( ResourceType.Material, static path => new MaterialLoader( path ) ) },
		{ ".vtf", new( ResourceType.Texture, static path => new TextureLoader( path ) ) },
		{ ".png", new( ResourceType.Texture, static path => new PngTextureLoader( path ) ) },
		{ ".raw", new( ResourceType.Texture, static path => new SourceColorLookupLoader( path ) ) },
		{ ".wav", new( ResourceType.Sound, static path => new SourceSoundLoader( path ) ) },
		{ ".mp3", new( ResourceType.Sound, static path => new SourceSoundLoader( path ) ) },
		{ ".ogg", new( ResourceType.Sound, static path => new SourceSoundLoader( path ) ) }
	};

	/// <summary>Resource loaders by file extension.</summary>
	private protected virtual Dictionary<string, ResourceFactory> ResourceTypes => FileTypes;

	/// <summary>Respawn content (Titanfall) embeds model geometry in the .mdl and has no Source map paks or skyboxes.</summary>
	private protected virtual bool IsRespawn => false;

	/// <summary>A material for a name with no VMT, from engine-specific storage (Titanfall's RPaks).</summary>
	internal virtual Material LoadExternalMaterial( string name ) => null;
	/// <summary>Called on the thread reading a model, ahead of its build on the main thread, to load what its materials need.</summary>
	internal virtual void PrepareMaterials( MdlFile mdl ) { }
	/// <summary>
	/// Reads what CS:GO's branch fades: animation layers by a pose parameter, particle colors by the light, and costly particle
	/// systems to a cheaper one. CS:GO itself has all three, but hasn't been tried with them.
	/// </summary>
	internal virtual bool HasFadedContent => false;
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

	protected override void Initialize( InitializeContext context )
	{
		ReplaceIndex( new FileIndex() );
		IsInstalled = false;
		contentSources = FindContent( context );
		// Finding the installation must not open every archive and map in it. The sources
		// describe where to look; their files are indexed only when this mount is used.
		IsInstalled = contentSources is not null && (!contentSources.TryGetNonEnumeratedCount( out var count ) || count > 0);
	}

	private protected virtual IEnumerable<ContentSource> FindContent( InitializeContext context ) =>
		context.GetFileSystem( AppId ) is { } fs ? ScanContent( fs ) : null;

	internal void IndexContent( BaseFileSystem fs ) => IsInstalled = IndexContent( ScanContent( fs ) );

	private bool IndexContent( IEnumerable<ContentSource> sources, SourceIndexCache cache = null )
	{
		var next = new FileIndex( ResourceTypes ) { MapFormat = CreateMapFormat() };
		try
		{
			IndexSources( next, sources );
			if ( !IsRespawn )
			{
				IndexMapPaks( next, cache );
				next.RemoveUnavailableModels();
			}
			var foundResources = next.Resources.Count > 0;
			ReplaceIndex( next );
			next = null;
			return foundResources;
		}
		finally
		{
			next?.Dispose();
		}
	}

	private void ReplaceIndex( FileIndex next )
	{
		FileIndex previous;
		lock ( indexLock )
		{
			previous = index;
			index = next;
		}
		previous.Dispose();
	}

	private FileIndex AcquireIndex()
	{
		lock ( indexLock )
		{
			index.Retain();
			return index;
		}
	}

	protected override void Shutdown()
	{
		ReplaceIndex( new FileIndex() );
		lock ( animations ) animations.Clear();
	}

	protected override Task Mount( MountContext context )
	{
		var cache = new SourceIndexCache( Ident );
		if ( IsInstalled && index.Resources.Count == 0 && contentSources is not null )
			IndexContent( contentSources, cache );

		using var current = AcquireIndex();
		foreach ( var error in current.Errors )
			context.AddError( error );
		if ( current.Resources.Count == 0 )
		{
			context.AddError( $"No supported {Title} resources were found." );
			return Task.CompletedTask;
		}

		foreach ( var resource in current.Resources )
		{
			context.Add( resource.Factory.Type, resource.Path, resource.Factory.Create( resource.Path ) );
			if ( resource.Factory.Type == ResourceType.Scene && !IsRespawn )
			{
				context.Add( ResourceType.Scene, $"{resource.Path}_skybox", new MapLoader( resource.Path, skybox: true ) );
				context.Add( ResourceType.Texture, $"{resource.Path}_grading.vtex", new MapColorLookupLoader( resource.Path ) );
			}
			else if ( resource.Factory.Type == ResourceType.Scene )
				context.Add( ResourceType.Scene, $"{resource.Path}_skybox", new RespawnMapLoader( resource.Path, skybox: true ) { Flags = ResourceFlags.DeveloperOnly } );
		}

		MountModels( context, current.Resources.Where( resource => resource.Factory.Type == ResourceType.Model ).Select( resource => resource.Path ) );

		PlayerStarts = CommonPlayerStarts.Concat( PlayerStartClasses ).ToHashSet( StringComparer.OrdinalIgnoreCase );
		MountDecals( context, current );
		MountSoundscapes( context, current );
		MountSoundEvents( context, current );
		ReadWeaponScripts( context, current );
		MountGameSounds( context, current.Weapons.Values.SelectMany( x => x ).Distinct() );
		MountSpeech( context, current );
		MountParticles( context, current, cache );
		MountWeaponHolds( context );
		MountEntities( context, current );
		try
		{
			MountSurfaces( context, current );
		}
		catch ( Exception e ) when ( e is IOException or InvalidDataException or NotSupportedException )
		{
			current.Surfaces.Clear();
			Log.Trace( $"{Title}: Source surfaces were not mounted: {e.Message}" );
			context.AddError( $"Source surfaces were not mounted: {e.Message}" );
		}

		cache.Save();
		IsMounted = true;
		return Task.CompletedTask;
	}

	/// <summary>Registers more versions of a game's models, beside the ones its files are.</summary>
	private protected virtual void MountModels( MountContext context, IEnumerable<string> models ) { }

	void MountWeaponHolds( MountContext context )
	{
		var loaderType = Game.TypeLibrary.GetType( typeof( WeaponHoldPoseBuilder<> ) ).MakeGenericType( [GetType()] );
		foreach ( var builder in Game.TypeLibrary.GetTypes( loaderType ) )
		{
			if ( builder.GetAttribute<WeaponHoldPoseAttribute>() is not { } holds ) continue;
			foreach ( var name in holds.Names )
			{
				var path = $"animations/holds/{name}.ag";
				if ( GetByPath( $"mount://{Ident}/{path}" ) is { } existing )
				{
					Log.Warning( $"Cannot register weapon hold pose {builder.Name}: {existing.Path} is already registered." );
					continue;
				}
				context.Add( ResourceType.AnimationGraph, path, builder.Create<Sandbox.Mounting.ResourceLoader>() );
			}
		}
	}

	internal string GetContentPath( string path, string contentRoot = "" ) =>
		FindContentFile( index, path, contentRoot ) is { } filename ? $"mount://{Ident}/{filename}" : null;

}
