using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// A panel that shows a soldier in a small scene of its own. Dragging turns the soldier, and the mouse wheel brings them closer.
/// </summary>
internal sealed class SoldierPreview : ScenePanel
{
	// In degrees: the camera's field of view, how far the soldier is turned at first, and how far a pixel of dragging turns them. Then the
	// share of the way to the head that a notch of the wheel moves the camera, and how fast the camera gets there.
	const float FieldOfView = 24, Turned = 20, TurnPerPixel = 0.5f, ZoomPerNotch = 0.2f, ZoomRate = 8;
	/// <summary>
	/// In inches. For all of the soldier: how high the camera is and how far away. For the head: how far
	/// above and in front of it the camera is.
	/// </summary>
	const float Middle = 37, Away = 205, AboveHead = 3, Near = 62;

	readonly CameraComponent _camera;
	readonly SoldierFigure _figure;
	// Where the camera should be and where it is: 0 shows all of the soldier, 1 shows the head.
	float _zoom, _zoomed;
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
		Light( new( -1, 0.6f, -0.7f ), new Color( 1, 0.96f, 0.9f ) * 2, true );
		// This light comes from behind, so that dark hair and gear stand out from the dark background.
		Light( new( 1, -0.8f, -0.4f ), new Color( 0.6f, 0.7f, 0.85f ) * 1.5f, false );

		_figure = new GameObject( true, "Soldier" ).AddComponent<SoldierFigure>();
		_figure.WorldRotation = Rotation.FromYaw( Turned );

		// Adds a light to the scene.
		static void Light( Vector3 direction, Color color, bool shadows )
		{
			var light = new GameObject( true, "Light" ).AddComponent<DirectionalLight>();
			light.WorldRotation = Rotation.LookAt( direction );
			(light.LightColor, light.SkyColor, light.Shadows) = (color, Color.Black, shadows);
		}
	}

	/// <summary>Whether the soldier can be seen, with everything that they wear.</summary>
	internal bool IsReady => _figure.IsReady;

	/// <summary>Shows a soldier of an army in this look.</summary>
	internal void Show( Army army, Look look ) => (_figure.Army, _figure.Look) = (army, look);

	/// <summary>Moves the camera to the head, or back to show all of the soldier.</summary>
	internal void Frame( bool head ) => _zoom = head ? 1 : 0;

	public override void Tick()
	{
		_isTurning &= HasActive;
		if ( _isTurning ) _figure.WorldRotation *= Rotation.FromYaw( Mouse.Delta.x * TurnPerPixel );
		_zoomed = MathX.Lerp( _zoomed, _zoom, 1 - MathF.Exp( -RealTime.Delta * ZoomRate ) );
		var head = _figure.Head;
		_camera.WorldPosition = Vector3.Lerp( new( Away, 0, Middle ), new( head.x + Near, head.y, head.z + AboveHead ), _zoomed );
		base.Tick();
	}

	protected override void OnMouseDown( MousePanelEvent e )
	{
		base.OnMouseDown( e );
		_isTurning = true;
	}

	public override void OnMouseWheel( Vector2 value ) => _zoom = Math.Clamp( _zoom - value.y * ZoomPerNotch, 0, 1 );
}
