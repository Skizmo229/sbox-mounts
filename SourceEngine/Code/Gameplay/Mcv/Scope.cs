using System;

namespace Source1.Mcv;

/// <summary>
/// A scope, seen through: a second camera at the eye draws what the gun's lens shows, at the script's own field of view. The
/// view itself only narrows as it does for iron sights.
/// </summary>
sealed class Scope
{
	// The gun is in the way of its own scope.
	const string Hidden = "scope_hidden";

	CameraComponent _camera;
	WeaponViewModel _view;
	Firearm _gun;

	/// <summary>Which of the script's one or two zooms is dialled in.</summary>
	internal int Level { get; private set; }

	internal float FieldOfView( ScriptWeapon script ) => script.ScopeLevels.Count > 0 ? script.ScopeLevels[Math.Min( Level, script.ScopeLevels.Count - 1 )] : 0;

	internal void Update( Firearm gun, ScriptWeapon script )
	{
		_gun = gun;
		if ( script.ScopeLevels.Count == 0 || gun.WeaponModel is not WeaponViewModel view )
		{
			Close();
			return;
		}
		if ( _view != view )
		{
			Close();
			_view = view;
			view.Tags.Add( Hidden );
			view.LensApplied += Draw;
		}
		// The game has a key for this, which the sandbox doesn't. Use is free unless something usable is in the way.
		if ( gun.TakeZoomTap() && gun.Aim > 0.5f && script.ScopeLevels.Count > 1 ) Level = (Level + 1) % script.ScopeLevels.Count;
		Soften( script.BlursScope ? gun.Aim : 0 );
	}

	void Draw( CameraView view, float stretch )
	{
		if ( !_gun.IsValid() || _gun.Aim <= 0.05f || _gun.Setup.Data is not ScriptWeapon script || _gun.Scene.Camera is not { } main
			|| Sandbox.Mounting.Directory.Get( MountContent.OfWeapon( _gun ) ) is not SourceGameMount mount ) return;

		if ( !_camera.IsValid() )
		{
			var go = new GameObject( _view.GameObject, true, "Scope camera" );
			go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_camera = go.AddComponent<CameraComponent>( false );
			_camera.IsMainCamera = false;
		}
		_camera.WorldPosition = view.Position;
		_camera.WorldRotation = view.Rotation;
		_camera.WorldScale = 1;
		_camera.FieldOfView = FieldOfView( script );
		_camera.ZNear = main.ZNear;
		_camera.ZFar = main.ZFar;
		_camera.BackgroundColor = main.BackgroundColor;
		_camera.RenderTags.SetFrom( main.RenderTags );
		_camera.RenderExcludeTags.SetFrom( main.RenderExcludeTags );
		_camera.RenderExcludeTags.Add( Hidden );
		_camera.RenderToTexture( mount.GetScopeRenderTarget() );
	}

	DepthOfField _blur;

	/// <summary>The eye is on the lens, so the world behind the gun goes soft.</summary>
	void Soften( float strength )
	{
		if ( strength <= 0 )
		{
			if ( _blur.IsValid() ) _blur.Destroy();
			_blur = null;
			return;
		}
		if ( !_blur.IsValid() )
		{
			if ( _gun.Scene.Camera is not { } main ) return;
			_blur = main.GameObject.AddComponent<DepthOfField>();
			_blur.FrontBlur = false;
			_blur.BackBlur = true;
			_blur.FocalDistance = 60;
			_blur.FocusRange = 60;
			_blur.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked | ComponentFlags.Hidden;
		}
		_blur.BlurSize = strength * 12;
	}

	internal void Close()
	{
		Soften( 0 );
		if ( _view.IsValid() ) _view.LensApplied -= Draw;
		_view = null;
		if ( _camera.IsValid() ) _camera.DestroyGameObject();
		_camera = null;
	}
}
