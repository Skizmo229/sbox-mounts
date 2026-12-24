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
	// Points around the rim of the lens that are looked through, besides its middle
	const int RimPoints = 6;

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
			|| Sandbox.Mounting.Directory.Get( MountContent.OfWeapon( _gun ) ) is not SourceGameMount mount )
		{
			if ( _camera.IsValid() ) _camera.Enabled = false;
			return;
		}

		if ( !_camera.IsValid() )
		{
			var go = new GameObject( _view.GameObject, true, "Scope camera" );
			go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_camera = go.AddComponent<CameraComponent>( false );
			_camera.IsMainCamera = false;
			ScopeCameras.Get( main.Scene ).Add( _camera );
		}
		// Drawn with the frame, just before the view itself. Asking for a picture on the spot has the game wait for the last frame's drawing.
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
		// Two cameras draw the sun's shadows once between them if they leave out the same tags, and those are most of what the lens
		// costs. So the picture starts past the muzzle, and the gun is only left out by its tag where that would cut into something.
		var reach = view.Rotation.Forward.Dot( _view.MuzzlePosition - view.Position ) + 3;
		var clear = reach > main.ZNear && SeesClear( view, reach, _camera.FieldOfView );
		_camera.ZNear = clear ? reach : main.ZNear;
		if ( !clear ) _camera.RenderExcludeTags.Add( Hidden );
		_camera.EnablePostProcessing = false;
		_camera.Enabled = true;
	}

	/// <summary>Whether nothing solid is nearer than that, anywhere the lens looks.</summary>
	bool SeesClear( CameraView view, float distance, float fieldOfView )
	{
		var rim = MathF.Tan( fieldOfView.DegreeToRadian() * 0.5f );
		for ( var i = 0; i <= RimPoints; i++ )
		{
			var (up, right) = MathF.SinCos( i * MathF.Tau / RimPoints );
			var aside = i == RimPoints ? Vector3.Zero : (view.Rotation.Right * right + view.Rotation.Up * up) * rim;
			var trace = _gun.Scene.Trace.Sphere( 3, view.Position, view.Position + (view.Rotation.Forward + aside) * distance )
				.IgnoreGameObjectHierarchy( _gun.AimIgnoreRoot ).WithoutTags( "trigger", "projectile", "playerclip" ).Run();
			if ( trace.Hit || trace.StartedSolid ) return false;
		}
		return true;
	}

	ScopeBlur _blur;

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
			// Players can turn depth of field off.
			if ( _gun.Scene.Camera is not { } main || ConsoleSystem.GetValue( "r_dof_quality" ) == "0" ) return;
			_blur = main.GameObject.AddComponent<ScopeBlur>();
			_blur.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked | ComponentFlags.Hidden;
		}
		_blur.Radius = strength * 24;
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

/// <summary>
/// Has a scope's camera draw the map's haze but not its exposure and bloom, which the lens gets once more as a part of the view. The
/// engine gathers those at the end of an update for cameras that have effects on, and only draws the haze for a camera that has them on.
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
