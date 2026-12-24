using System;

namespace Source1.Mcv;

/// <summary>
/// A gun's scope that the player can see through. A second camera at the eye draws what the lens of the gun shows, at the field of view
/// that the script has for the lens. The view itself only narrows as it does for iron sights.
/// </summary>
sealed class Scope
{
	/// <summary>The tag that hides the gun from the scope's camera, as the gun would be in the way of its own scope.</summary>
	const string Hidden = "scope_hidden";
	/// <summary>How many points around the rim of the lens are checked for things in the way, besides its middle.</summary>
	const int RimPoints = 6;

	/// <summary>The camera that draws the picture in the lens.</summary>
	CameraComponent _camera;
	/// <summary>The viewmodel with the lens, and its gun.</summary>
	WeaponViewModel _view;
	Firearm _gun;

	/// <summary>Which of the script's one or two zoom levels the player has chosen, from 0.</summary>
	internal int Level { get; private set; }

	/// <summary>The field of view through the lens, in degrees. 0 for a gun without a scope.</summary>
	internal float FieldOfView( ScriptWeapon script ) =>
		script.ScopeLevels.Count > 0 ? script.ScopeLevels[Math.Min( Level, script.ScopeLevels.Count - 1 )] : 0;

	/// <summary>Runs each frame for the player who has the gun in their hands.</summary>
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
		// The game has a key for the zoom, and the Sandbox game has none for it. A tap of use does it instead, as use is free unless the
		// player looks at something usable.
		if ( gun.TakeZoomTap() && gun.Aim > 0.5f && script.ScopeLevels.Count > 1 ) Level = (Level + 1) % script.ScopeLevels.Count;
		Soften( script.BlursScope ? gun.Aim : 0 );
	}

	/// <summary>Points the scope's camera where the player looks, once the lens of their own camera has been applied.</summary>
	void Draw( CameraView view, float _ )
	{
		if ( !_gun.IsValid() || _gun.Aim <= 0.05f || _gun.Setup.Data is not ScriptWeapon script || _gun.Scene.Camera is not { } main
			|| Sandbox.Mounting.Directory.Get( MountContent.OfWeapon( _gun ) ) is not SourceGameMount mount )
		{
			if ( _camera.IsValid() ) _camera.Enabled = false;
			return;
		}

		if ( !_camera.IsValid() ) MakeCamera( main.Scene );
		// The camera draws along with the frame, just before the view itself. If it drew right now, the game would have to wait until the
		// last frame is drawn.
		_camera.RenderTarget = mount.GetScopeRenderTarget();
		_camera.Priority = main.Priority - 1;
		_camera.WorldPosition = view.Position;
		_camera.WorldRotation = view.Rotation;
		_camera.WorldScale = 1;
		_camera.FieldOfView = FieldOfView( script );
		_camera.ZFar = main.ZFar;
		_camera.BackgroundColor = main.BackgroundColor;
		_camera.RenderTags.SetFrom( main.RenderTags );
		_camera.RenderExcludeTags.SetFrom( main.RenderExcludeTags );
		// Two cameras share the drawing of the sun's shadows if they leave out the same tags, and the shadows are most of what the lens
		// costs. So the picture starts past the muzzle, which leaves the gun out as well. Only where that would cut into something solid,
		// the gun is left out by its tag.
		var reach = view.Rotation.Forward.Dot( _view.MuzzlePosition - view.Position ) + 3;
		var clear = reach > main.ZNear && SeesClear( view, reach, _camera.FieldOfView );
		_camera.ZNear = clear ? reach : main.ZNear;
		if ( !clear ) _camera.RenderExcludeTags.Add( Hidden );
		_camera.EnablePostProcessing = false;
		_camera.Enabled = true;
	}

	void MakeCamera( Scene scene )
	{
		var go = new GameObject( _view.GameObject, true, "Scope camera" );
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_camera = go.AddComponent<CameraComponent>( false );
		_camera.IsMainCamera = false;
		ScopeCameras.Get( scene ).Add( _camera );
	}

	/// <summary>Whether there is nothing solid within a distance from the eye, anywhere the lens looks.</summary>
	bool SeesClear( CameraView view, float distance, float fieldOfView )
	{
		var rim = MathF.Tan( fieldOfView.DegreeToRadian() * 0.5f );
		for ( var i = 0; i <= RimPoints; i++ )
		{
			var (up, right) = MathF.SinCos( i * MathF.Tau / RimPoints );
			// The last of the points is the middle of the lens.
			var aside = i == RimPoints ? Vector3.Zero : (view.Rotation.Right * right + view.Rotation.Up * up) * rim;
			var trace = _gun.Scene.Trace.Sphere( 3, view.Position, view.Position + (view.Rotation.Forward + aside) * distance )
				.IgnoreGameObjectHierarchy( _gun.AimIgnoreRoot ).WithoutTags( "trigger", "projectile", "playerclip" ).Run();
			if ( trace.Hit || trace.StartedSolid ) return false;
		}
		return true;
	}

	ScopeBlur _blur;

	/// <summary>Puts the world behind the gun out of focus while the player's eye is at the lens.</summary>
	/// <param name="strength">How far, from 0 to 1.</param>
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
			// Players can turn depth of field off, and this counts as that.
			if ( _gun.Scene.Camera is not { } main || ConsoleSystem.GetValue( "r_dof_quality" ) == "0" ) return;
			_blur = main.GameObject.AddComponent<ScopeBlur>();
			_blur.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked | ComponentFlags.Hidden;
		}
		_blur.Radius = strength * 24;
	}

	/// <summary>Removes the camera and the blur.</summary>
	internal void Close()
	{
		Soften( 0 );
		if ( _view.IsValid() ) _view.LensApplied -= Draw;
		_view = null;
		if ( _camera.IsValid() ) _camera.DestroyGameObject();
		_camera = null;
	}
}

/// <summary>
/// Has the camera of a scope draw the map's haze, but not its exposure and bloom. The picture in the lens is a part of the view, which gets
/// those itself. At the end of an update, the engine gathers exposure and bloom for the cameras whose effects are on. When it draws, it
/// gives the haze only to cameras whose effects are on. So the effects are turned on in between.
/// </summary>
sealed class ScopeCameras : GameObjectSystem<ScopeCameras>
{
	readonly HashSet<CameraComponent> _cameras = [];

	public ScopeCameras( Scene scene ) : base( scene ) => Listen( Stage.PrepareRender, 0, Show, nameof( ScopeCameras ) );

	internal void Add( CameraComponent camera ) => _cameras.Add( camera );

	void Show()
	{
		if ( _cameras.Count == 0 ) return;
		_cameras.RemoveWhere( camera => !camera.IsValid() );
		foreach ( var camera in _cameras ) camera.EnablePostProcessing = true;
	}
}
