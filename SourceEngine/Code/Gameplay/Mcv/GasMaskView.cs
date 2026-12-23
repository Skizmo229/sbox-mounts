using Sandbox.Rendering;
using Sandbox.Volumes;

namespace Source1.Mcv;

/// <summary>
/// The game's view through a gas mask (effects/screen_overlay_gasmask_01): the two lenses, the frame round them and the blur at their
/// edges, over the screen of the player at this machine while they wear one and look through their own eyes. Everyone else sees the mask
/// on the head of whoever wears it.
/// </summary>
public sealed class GasMaskView : GameObjectSystem<GasMaskView>
{
	const string Overlay = "effects/screen_overlay_gasmask_01";

	GameObject _volume;
	Material _material;
	bool _failed;

	readonly Dictionary<PlayerController, (GasMask Mask, GameObject Shown)> _worn = [];

	public GasMaskView( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, Update, nameof( GasMaskView ) );

	void Update()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		Look();
		Dress();
	}

	// Where the wearer's eyes go in the space the mask is modelled in, which is that of a soldier's whole body, and its size for each
	// unit from the bone of the wearer's head to their eyes: a citizen's head is far bigger than a human's.
	static readonly Transform Eyes = new( new Vector3( 3.55f, 0, 67 ) );
	const float HeadSize = 0.24f;

	/// <summary>The sandbox's bodies have no bones of the game's to put the mask on, so it goes by the eyes.</summary>
	void Dress()
	{
		foreach ( var (player, worn) in _worn.ToArray() )
			if ( !player.IsValid() || !worn.Shown.IsValid() || !worn.Mask.IsValid() || GasMask.WornBy( player.GameObject ) != worn.Mask || PlayerSoldier.Of( player.GameObject ) is not null )
			{
				if ( worn.Shown.IsValid() ) worn.Shown.Destroy();
				_worn.Remove( player );
			}
		foreach ( var player in Scene.GetAll<PlayerController>() )
		{
			// A soldier has one that is made for them.
			if ( _worn.ContainsKey( player ) || PlayerSoldier.Of( player.GameObject ) is not null || GasMask.WornBy( player.GameObject ) is not { WornModel: { } path } mask ) continue;
			if ( !player.Renderer.IsValid() || player.Renderer.Model?.Attachments.Get( "eyes" ) is not { Bone: { } head } eyes
				|| player.Renderer.GetBoneObject( head.Name ) is not { } parent ) continue;
			var shown = new GameObject( parent, false, "gas mask" ) { NetworkMode = NetworkMode.Never };
			shown.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			shown.LocalTransform = eyes.LocalTransform.WithScale( eyes.LocalTransform.Position.Length * HeadSize ).ToWorld( Eyes.ToLocal( global::Transform.Zero ) );
			var renderer = shown.AddComponent<SkinnedModelRenderer>();
			renderer.UseAnimGraph = false;
			var model = shown.AddComponent<MountedModel>();
			(model.MountName, model.ModelPath, model.Renderer) = (MountContent.OfWeapon( mask ), path, renderer);
			shown.Enabled = true;
			_worn[player] = (mask, shown);
		}
	}

	void Look()
	{
		var wears = Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true }
			&& Scene.GetAll<PlayerController>().FirstOrDefault( player => !player.IsProxy ) is { ThirdPerson: false } player
			&& player.GetComponentInChildren<BaseInventoryComponent>( true ) is { } inventory && inventory.Items.Any( item => item is GasMask { Worn: true } );
		if ( !wears )
		{
			if ( _volume.IsValid() && _volume.Enabled ) _volume.Enabled = false;
			return;
		}
		if ( !_volume.IsValid() && !Make() ) return;
		if ( !_volume.Enabled ) _volume.Enabled = true;
	}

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

/// <summary>Draws the gas mask's view over the finished picture, refracting what is behind it.</summary>
[Hide]
public sealed class GasMaskOverlay : BasePostProcess<GasMaskOverlay>
{
	[Property] public Material Overlay { get; set; }

	public override void Render()
	{
		if ( !Overlay.IsValid() ) return;
		Blit( BlitMode.WithBackbuffer( Overlay, Stage.AfterPostProcess, 100 ), "MCV gas mask" );
	}
}
