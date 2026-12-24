using Sandbox.Rendering;
using Sandbox.Volumes;

namespace Source1.Mcv;

/// <summary>
/// Shows gas masks that are worn. The player at this machine looks through the game's own picture of one
/// (effects/screen_overlay_gasmask_01) while they wear a mask and see through their own eyes: two lenses, the frame around them, and a
/// blur at their edges. Everyone else sees the mask on the head of whoever wears it.
/// </summary>
public sealed class GasMaskView : GameObjectSystem<GasMaskView>
{
	const string Overlay = "effects/screen_overlay_gasmask_01";

	/// <summary>The volume that draws the picture over the screen, and the material with the picture.</summary>
	GameObject _volume;
	Material _material;
	/// <summary>Whether the picture couldn't be loaded, so that it isn't tried again on each frame.</summary>
	bool _failed;

	/// <summary>The masks that are shown on the heads of players.</summary>
	readonly Dictionary<PlayerController, (GasMask Mask, GameObject Shown)> _worn = [];

	public GasMaskView( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, Update, nameof( GasMaskView ) );

	void Update()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		Look();
		Dress();
	}

	/// <summary>
	/// Where a wearer's eyes are in the space of the mask's model. That space is the one of a soldier's whole body, with the origin at the
	/// feet.
	/// </summary>
	static readonly Transform Eyes = new( new Vector3( 3.55f, 0, 67 ) );
	/// <summary>
	/// The scale of the mask for each unit between the bone of the wearer's head and their eyes. A citizen's head is far bigger than a
	/// human's.
	/// </summary>
	const float HeadSize = 0.24f;

	/// <summary>
	/// Puts masks on the heads of the players who wear one, and takes them off the others. The Sandbox game's bodies have none of this
	/// game's bones to put the mask on, so it goes by the eyes.
	/// </summary>
	void Dress()
	{
		foreach ( var (player, worn) in _worn.ToArray() )
		{
			if ( IsStillWorn( player, worn.Mask, worn.Shown ) ) continue;
			if ( worn.Shown.IsValid() ) worn.Shown.Destroy();
			_worn.Remove( player );
		}
		foreach ( var player in Scene.GetAll<PlayerController>() )
		{
			// A player in a soldier's uniform has a mask that is made for that body.
			if ( _worn.ContainsKey( player ) || IUniform.Of( player.GameObject ) is not null ) continue;
			if ( GasMask.WornBy( player.GameObject ) is { WornModel: { } path } mask ) PutOn( player, mask, path );
		}
	}

	static bool IsStillWorn( PlayerController player, GasMask mask, GameObject shown ) =>
		player.IsValid() && shown.IsValid() && mask.IsValid()
		&& GasMask.WornBy( player.GameObject ) == mask && IUniform.Of( player.GameObject ) is null;

	/// <summary>Puts the model of a mask on a player's head, if their body has eyes to go by.</summary>
	void PutOn( PlayerController player, GasMask mask, string path )
	{
		if ( !player.Renderer.IsValid() || player.Renderer.Model?.Attachments.Get( "eyes" ) is not { Bone: { } head } eyes
			|| player.Renderer.GetBoneObject( head.Name ) is not { } parent ) return;
		var shown = new GameObject( parent, false, "gas mask" ) { NetworkMode = NetworkMode.Never };
		shown.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var scale = eyes.LocalTransform.Position.Length * HeadSize;
		shown.LocalTransform = eyes.LocalTransform.WithScale( scale ).ToWorld( Eyes.ToLocal( global::Transform.Zero ) );
		var renderer = shown.AddComponent<SkinnedModelRenderer>();
		renderer.UseAnimGraph = false;
		var model = shown.AddComponent<MountedModel>();
		(model.MountName, model.ModelPath, model.Renderer) = (MountContent.OfWeapon( mask ), path, renderer);
		shown.Enabled = true;
		_worn[player] = (mask, shown);
	}

	/// <summary>Shows or hides the view through a mask for the player at this machine.</summary>
	void Look()
	{
		var wears = Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true }
			&& Scene.GetAll<PlayerController>().FirstOrDefault( player => !player.IsProxy ) is { ThirdPerson: false } player
			&& player.GetComponentInChildren<BaseInventoryComponent>( true ) is { } inventory
			&& inventory.Items.Any( item => item is GasMask { Worn: true } );
		if ( !wears )
		{
			if ( _volume.IsValid() && _volume.Enabled ) _volume.Enabled = false;
			return;
		}
		if ( !_volume.IsValid() && !Make() ) return;
		if ( !_volume.Enabled ) _volume.Enabled = true;
	}

	/// <summary>Makes the volume that draws the picture. False if the picture can't be loaded.</summary>
	bool Make()
	{
		if ( _failed ) return false;
		if ( _material is null && Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam mount )
		{
			var source = mount.GetMaterialSource( mount.LoadContentMaterial( Overlay ) );
			_material = source?.CreateMaterial( $"{Overlay}_screen.vmat", screenOverlay: true );
		}
		if ( !_material.IsValid() )
		{
			_failed = true;
			Log.Warning( $"MCV: the gas mask's view ({Overlay}) couldn't be loaded." );
			return false;
		}

		_volume = new GameObject( Scene, false, "MCV gas mask view" ) { NetworkMode = NetworkMode.Never };
		_volume.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var volume = _volume.AddComponent<PostProcessVolume>();
		volume.SceneVolume = new SceneVolume { Type = SceneVolume.VolumeTypes.Infinite };
		volume.Priority = 100;
		volume.BlendDistance = 0;
		_volume.AddComponent<GasMaskOverlay>().Overlay = _material;
		return true;
	}
}

/// <summary>Draws the view through a gas mask over the finished picture, and bends what is behind it as glass does.</summary>
[Hide]
public sealed class GasMaskOverlay : BasePostProcess<GasMaskOverlay>
{
	/// <summary>The material with the picture of the mask.</summary>
	[Property] public Material Overlay { get; set; }

	public override void Render()
	{
		if ( !Overlay.IsValid() ) return;
		Blit( BlitMode.WithBackbuffer( Overlay, Stage.AfterPostProcess, 100 ), "MCV gas mask" );
	}
}
