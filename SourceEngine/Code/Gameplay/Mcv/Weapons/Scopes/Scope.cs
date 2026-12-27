using System;

namespace Source1.Mcv;

/// <summary>
/// The picture in the lens of a gun's scope. A second camera at the eye draws it, with the field of view that the script has for the lens.
/// The view itself only narrows as it does for iron sights.
/// </summary>
sealed class Scope
{
	/// <summary>Hides the gun from the scope's camera.</summary>
	const string HiddenTag = "scope_hidden";
	/// <summary>Points around the rim of the lens that are checked for obstacles, besides its middle.</summary>
	const int RimPoints = 6;

	CameraComponent _camera;
	WeaponViewModel _viewModel;
	Firearm _gun;

	/// <summary>Index of the chosen zoom level in the script's ScopeFovs.</summary>
	internal int ZoomLevel { get; private set; }

	/// <summary>In degrees. 0 for a gun without a scope.</summary>
	internal float LensFieldOfView( WeaponScriptData script ) =>
		script.ScopeFovs.Count > 0 ? script.ScopeFovs[Math.Min( ZoomLevel, script.ScopeFovs.Count - 1 )] : 0;

	/// <summary>Runs every frame for the player who holds the gun.</summary>
	internal void Update( Firearm gun, WeaponScriptData script )
	{
		_gun = gun;
		if ( script.ScopeFovs.Count == 0 || gun.WeaponModel is not WeaponViewModel view )
		{
			Close();
			return;
		}
		if ( _viewModel != view )
		{
			Close();
			_viewModel = view;
			view.Tags.Add( HiddenTag );
			view.LensApplied += UpdateCamera;
		}
		// The game has a key for the zoom, and the Sandbox game has none for it. A tap of use is free unless the player looks at something
		// usable.
		if ( gun.ConsumeZoomTap() && gun.AimFraction > 0.5f && script.ScopeFovs.Count > 1 )
			ZoomLevel = (ZoomLevel + 1) % script.ScopeFovs.Count;
		SetBlur( script.BlursScope ? gun.AimFraction : 0 );
	}

	/// <summary>Runs once the lens of the player's own camera has been applied.</summary>
	void UpdateCamera( CameraView view, float _ )
	{
		if ( !_gun.IsValid() || _gun.AimFraction <= 0.05f || _gun.Setup.Data is not WeaponScriptData script
			|| _gun.Scene.Camera is not { } mainCamera
			|| Sandbox.Mounting.Directory.Get( MountContent.OfWeapon( _gun ) ) is not SourceGameMount mount )
		{
			if ( _camera.IsValid() ) _camera.Enabled = false;
			return;
		}

		if ( !_camera.IsValid() ) CreateCamera( mainCamera.Scene );
		// The camera draws with the frame, just before the main view. Drawing it right now would wait for the last frame to finish.
		_camera.RenderTarget = mount.GetScopeRenderTarget();
		_camera.Priority = mainCamera.Priority - 1;
		_camera.WorldPosition = view.Position;
		_camera.WorldRotation = view.Rotation;
		_camera.WorldScale = 1;
		_camera.FieldOfView = LensFieldOfView( script );
		_camera.ZFar = mainCamera.ZFar;
		_camera.BackgroundColor = mainCamera.BackgroundColor;
		_camera.RenderTags.SetFrom( mainCamera.RenderTags );
		_camera.RenderExcludeTags.SetFrom( mainCamera.RenderExcludeTags );
		// The sun's shadows are most of what the lens costs, and two cameras only share them if they leave out the same tags. So the near
		// plane is past the muzzle, which leaves the gun out as well. The tag is only used where that would cut into something solid.
		var nearPlane = view.Rotation.Forward.Dot( _viewModel.MuzzlePosition - view.Position ) + 3;
		var isClear = nearPlane > mainCamera.ZNear && IsLensViewClear( view, nearPlane, _camera.FieldOfView );
		_camera.ZNear = isClear ? nearPlane : mainCamera.ZNear;
		if ( !isClear ) _camera.RenderExcludeTags.Add( HiddenTag );
		_camera.EnablePostProcessing = false;
		_camera.Enabled = true;
	}

	void CreateCamera( Scene scene )
	{
		var go = new GameObject( _viewModel.GameObject, true, "Scope camera" );
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_camera = go.AddComponent<CameraComponent>( false );
		_camera.IsMainCamera = false;
		ScopeCameraSystem.Get( scene ).Add( _camera );
	}

	/// <summary>Whether nothing solid is within a distance from the eye, anywhere in the lens.</summary>
	bool IsLensViewClear( CameraView view, float distance, float fieldOfView )
	{
		var rimRadius = MathF.Tan( fieldOfView.DegreeToRadian() * 0.5f );
		for ( var i = 0; i <= RimPoints; i++ )
		{
			var (up, right) = MathF.SinCos( i * MathF.Tau / RimPoints );
			// The last point is the middle of the lens.
			var offset = i == RimPoints ? Vector3.Zero : (view.Rotation.Right * right + view.Rotation.Up * up) * rimRadius;
			var trace = _gun.Scene.Trace.Sphere( 3, view.Position, view.Position + (view.Rotation.Forward + offset) * distance )
				.IgnoreGameObjectHierarchy( _gun.AimIgnoreRoot ).WithoutTags( TraceTags.NonTarget ).Run();
			if ( trace.Hit || trace.StartedSolid ) return false;
		}
		return true;
	}

	ScopeBlur _blur;

	/// <summary>Puts the world behind the gun out of focus, for a strength from 0 to 1.</summary>
	void SetBlur( float strength )
	{
		if ( strength <= 0 )
		{
			if ( _blur.IsValid() ) _blur.Destroy();
			_blur = null;
			return;
		}
		if ( !_blur.IsValid() )
		{
			// Players can turn depth of field off, and this counts as that.
			if ( _gun.Scene.Camera is not { } main || ConsoleSystem.GetValue( "r_dof_quality" ) == "0" ) return;
			_blur = main.GameObject.AddComponent<ScopeBlur>();
			_blur.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked | ComponentFlags.Hidden;
		}
		_blur.Radius = strength * 24;
	}

	internal void Close()
	{
		SetBlur( 0 );
		if ( _viewModel.IsValid() ) _viewModel.LensApplied -= UpdateCamera;
		_viewModel = null;
		if ( _camera.IsValid() ) _camera.DestroyGameObject();
		_camera = null;
	}
}
