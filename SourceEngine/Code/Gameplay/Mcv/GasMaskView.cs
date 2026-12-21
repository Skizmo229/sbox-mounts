using Sandbox.Rendering;
using Sandbox.Volumes;

namespace Source1.Mcv;

/// <summary>
/// The game's view through a gas mask (effects/screen_overlay_gasmask_01): the two lenses, the frame round them and the blur at their
/// edges, over the screen of the player at this machine while they wear one and look through their own eyes.
/// </summary>
public sealed class GasMaskView : GameObjectSystem<GasMaskView>
{
	const string Overlay = "effects/screen_overlay_gasmask_01";

	GameObject _volume;
	Material _material;
	bool _failed;

	public GasMaskView( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, Look, nameof( GasMaskView ) );

	void Look()
	{
		var wears = !Application.IsDedicatedServer && Game.IsPlaying && Sandbox.Mounting.Directory.Get( "mcv" ) is Valve.MilitaryConflictVietnam { IsMounted: true }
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
		if ( _material is null && Sandbox.Mounting.Directory.Get( "mcv" ) is Valve.MilitaryConflictVietnam mount )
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
