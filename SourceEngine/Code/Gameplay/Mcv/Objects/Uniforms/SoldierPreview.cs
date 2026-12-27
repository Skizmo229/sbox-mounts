using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// A panel that shows a soldier in a small scene of its own. Dragging turns the soldier, and the mouse wheel brings them closer.
/// </summary>
internal sealed class SoldierPreview : ScenePanel
{
	// Angles in degrees, distances in inches.
	const float FieldOfView = 24;
	const float InitialYaw = 20;
	const float DegreesPerPixel = 0.5f;

	// The camera when it shows all of the soldier.
	const float BodyCameraHeight = 37;
	const float BodyCameraDistance = 205;
	// The camera when it shows the head: how far above and in front of the head it is.
	const float HeadCameraOffset = 3;
	const float HeadCameraDistance = 62;

	/// <summary>The share of the way to the head for each notch of the mouse wheel.</summary>
	const float ZoomPerNotch = 0.2f;
	/// <summary>The camera covers 63% of the rest of the way in 1 / this many seconds.</summary>
	const float ZoomRate = 8;

	readonly CameraComponent _camera;
	readonly SoldierFigure _figure;
	/// <summary>0 shows all of the soldier, 1 shows the head.</summary>
	float _targetZoom;
	float _currentZoom;
	bool _isTurning;

	internal SoldierPreview()
	{
		using var scope = RenderScene.Push();
		_camera = new GameObject( true, "Camera" ).AddComponent<CameraComponent>();
		_camera.BackgroundColor = Color.Transparent;
		_camera.FovAxis = CameraComponent.Axis.Vertical;
		_camera.FieldOfView = FieldOfView;
		(_camera.ZNear, _camera.ZFar) = (4, 1024);
		_camera.WorldRotation = Rotation.FromYaw( 180 );

		new GameObject( true, "Fill" ).AddComponent<AmbientLight>().Color = new Color( 0.45f, 0.47f, 0.5f );
		AddLight( new( -1, 0.6f, -0.7f ), new Color( 1, 0.96f, 0.9f ) * 2, true );
		// From behind, so that dark hair and gear stand out from the dark background.
		AddLight( new( 1, -0.8f, -0.4f ), new Color( 0.6f, 0.7f, 0.85f ) * 1.5f, false );

		_figure = new GameObject( true, "Soldier" ).AddComponent<SoldierFigure>();
		_figure.WorldRotation = Rotation.FromYaw( InitialYaw );

		static void AddLight( Vector3 direction, Color color, bool shadows )
		{
			var light = new GameObject( true, "Light" ).AddComponent<DirectionalLight>();
			light.WorldRotation = Rotation.LookAt( direction );
			(light.LightColor, light.SkyColor, light.Shadows) = (color, Color.Black, shadows);
		}
	}

	internal bool IsReady => _figure.IsReady;

	internal void Show( Army army, SoldierLook look ) => (_figure.Army, _figure.Look) = (army, look);

	internal void FocusHead( bool isFocused ) => _targetZoom = isFocused ? 1 : 0;

	public override void Tick()
	{
		_isTurning &= HasActive;
		if ( _isTurning ) _figure.WorldRotation *= Rotation.FromYaw( Mouse.Delta.x * DegreesPerPixel );
		_currentZoom = MathX.Lerp( _currentZoom, _targetZoom, 1 - MathF.Exp( -RealTime.Delta * ZoomRate ) );
		var head = _figure.HeadPosition;
		var bodyView = new Vector3( BodyCameraDistance, 0, BodyCameraHeight );
		var headView = new Vector3( head.x + HeadCameraDistance, head.y, head.z + HeadCameraOffset );
		_camera.WorldPosition = Vector3.Lerp( bodyView, headView, _currentZoom );
		base.Tick();
	}

	protected override void OnMouseDown( MousePanelEvent e )
	{
		base.OnMouseDown( e );
		_isTurning = true;
	}

	public override void OnMouseWheel( Vector2 value ) => _targetZoom = Math.Clamp( _targetZoom - value.y * ZoomPerNotch, 0, 1 );
}
