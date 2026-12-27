using Sandbox.Volumes;

namespace Source1.Mcv;

/// <summary>
/// Shows worn gas masks. The local player looks through the game's own overlay while in first person, and everyone else sees the mask on
/// the wearer's head.
/// </summary>
public sealed class GasMaskSystem : GameObjectSystem<GasMaskSystem>
{
	/// <summary>The game's overlay: two lenses, the frame around them and a blur at their edges.</summary>
	const string OverlayMaterialPath = "effects/screen_overlay_gasmask_01";
	/// <summary>A wearer's eyes in the space of the mask's model, whose origin is at a soldier's feet.</summary>
	static readonly Transform MaskEyes = new( new Vector3( 3.55f, 0, 67 ) );
	/// <summary>Scale of the mask per inch between the head bone and the eyes. A citizen's head is far bigger than a human's.</summary>
	const float ScalePerEyeOffset = 0.24f;

	GameObject _overlayVolume;
	Material _overlayMaterial;
	/// <summary>Keeps a failed load from being tried again on every frame.</summary>
	bool _hasOverlayFailed;
	readonly Dictionary<PlayerController, (GasMask Mask, GameObject Shown)> _shownMasks = [];

	public GasMaskSystem( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, Update, nameof( GasMaskSystem ) );

	void Update()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		UpdateOverlay();
		UpdateWornMasks();
	}

	void UpdateOverlay()
	{
		var isLookingThroughMask = MilitaryConflictVietnam.Mounted is not null
			&& Scene.GetAll<PlayerController>().FirstOrDefault( player => !player.IsProxy ) is { ThirdPerson: false } player
			&& player.GetComponentInChildren<BaseInventoryComponent>( true ) is { } inventory
			&& inventory.Items.Any( item => item is GasMask { IsWorn: true } );
		if ( !isLookingThroughMask )
		{
			if ( _overlayVolume.IsValid() && _overlayVolume.Enabled ) _overlayVolume.Enabled = false;
			return;
		}
		if ( !_overlayVolume.IsValid() && !TryCreateOverlay() ) return;
		if ( !_overlayVolume.Enabled ) _overlayVolume.Enabled = true;
	}

	bool TryCreateOverlay()
	{
		if ( _hasOverlayFailed ) return false;
		if ( _overlayMaterial is null && MilitaryConflictVietnam.Mounted is { } mount )
		{
			var source = mount.GetMaterialSource( mount.LoadContentMaterial( OverlayMaterialPath ) );
			_overlayMaterial = source?.CreateMaterial( $"{OverlayMaterialPath}_screen.vmat", screenOverlay: true );
		}
		if ( !_overlayMaterial.IsValid() )
		{
			_hasOverlayFailed = true;
			Log.Warning( $"MCV: the gas mask's view ({OverlayMaterialPath}) couldn't be loaded." );
			return false;
		}

		_overlayVolume = new GameObject( Scene, false, "MCV gas mask view" ) { NetworkMode = NetworkMode.Never };
		_overlayVolume.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var volume = _overlayVolume.AddComponent<PostProcessVolume>();
		volume.SceneVolume = new SceneVolume { Type = SceneVolume.VolumeTypes.Infinite };
		volume.Priority = 100;
		volume.BlendDistance = 0;
		_overlayVolume.AddComponent<GasMaskOverlay>().Overlay = _overlayMaterial;
		return true;
	}

	/// <summary>The Sandbox game's bodies have none of the bones that this game puts a mask on, so masks are placed by the eyes.</summary>
	void UpdateWornMasks()
	{
		foreach ( var (player, worn) in _shownMasks.ToArray() )
		{
			if ( IsStillWorn( player, worn.Mask, worn.Shown ) ) continue;
			if ( worn.Shown.IsValid() ) worn.Shown.Destroy();
			_shownMasks.Remove( player );
		}
		foreach ( var player in Scene.GetAll<PlayerController>() )
		{
			// A soldier's uniform comes with a mask made for its body.
			if ( _shownMasks.ContainsKey( player ) || IUniform.FindOn( player.GameObject ) is not null ) continue;
			if ( GasMask.WornBy( player.GameObject ) is { WornModelPath: { } path } mask ) ShowMask( player, mask, path );
		}
	}

	static bool IsStillWorn( PlayerController player, GasMask mask, GameObject shown ) =>
		player.IsValid() && shown.IsValid() && mask.IsValid()
		&& GasMask.WornBy( player.GameObject ) == mask && IUniform.FindOn( player.GameObject ) is null;

	/// <summary>Does nothing for a body without an "eyes" attachment.</summary>
	void ShowMask( PlayerController player, GasMask mask, string path )
	{
		if ( !player.Renderer.IsValid() || player.Renderer.Model?.Attachments.Get( "eyes" ) is not { Bone: { } head } eyes
			|| player.Renderer.GetBoneObject( head.Name ) is not { } parent ) return;
		var shown = new GameObject( parent, false, "gas mask" ) { NetworkMode = NetworkMode.Never };
		shown.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var scale = eyes.LocalTransform.Position.Length * ScalePerEyeOffset;
		shown.LocalTransform = eyes.LocalTransform.WithScale( scale ).ToWorld( MaskEyes.ToLocal( global::Transform.Zero ) );
		var renderer = shown.AddComponent<SkinnedModelRenderer>();
		renderer.UseAnimGraph = false;
		var model = shown.AddComponent<MountedModel>();
		(model.MountName, model.ModelPath, model.Renderer) = (MountContent.OfWeapon( mask ), path, renderer);
		shown.Enabled = true;
		_shownMasks[player] = (mask, shown);
	}
}
