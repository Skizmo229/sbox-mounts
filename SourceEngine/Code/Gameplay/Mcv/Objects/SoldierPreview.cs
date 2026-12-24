using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>A soldier on a panel, in a small world of their own. Dragging turns them, and the wheel brings them closer.</summary>
internal sealed class SoldierPreview : ScenePanel
{
	const float FieldOfView = 24, Turned = 20, TurnPerPixel = 0.5f, ZoomPerNotch = 0.2f, ZoomRate = 8;
	/// <summary>Where the camera looks, and from how far: at all of them, and at their head.</summary>
	const float Middle = 37, Away = 205, AboveHead = 3, Near = 62;

	readonly CameraComponent _camera;
	readonly SoldierFigure _figure;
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
		// From behind, so that dark hair and gear stand out from the dark.
		Light( new( 1, -0.8f, -0.4f ), new Color( 0.6f, 0.7f, 0.85f ) * 1.5f, false );

		_figure = new GameObject( true, "Soldier" ).AddComponent<SoldierFigure>();
		_figure.WorldRotation = Rotation.FromYaw( Turned );

		static void Light( Vector3 direction, Color color, bool shadows )
		{
			var light = new GameObject( true, "Light" ).AddComponent<DirectionalLight>();
			light.WorldRotation = Rotation.LookAt( direction );
			(light.LightColor, light.SkyColor, light.Shadows) = (color, Color.Black, shadows);
		}
	}

	/// <summary>Whether they are there to be seen.</summary>
	internal bool IsReady => _figure.IsReady;

	internal void Show( Army army, Look look ) => (_figure.Army, _figure.Look) = (army, look);

	/// <summary>Moves in on the head, or away to all of them.</summary>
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

/// <summary>The soldier in a <see cref="SoldierPreview"/>, who stands about as in the game's own menus.</summary>
[Hide]
public sealed class SoldierFigure : Component
{
	const string Stance = "noweapon_menu";
	const string HeadBone = "ValveBiped.Bip01_Head1";

	internal Army Army { get; set; }
	internal Look Look { get; set; }
	internal bool IsReady { get; private set; }
	/// <summary>Where their head is.</summary>
	internal Vector3 Head { get; private set; } = new( 0, 0, 64 );

	readonly SoldierDress _dress = new();
	readonly SoldierReadiness _readiness = new();
	AnimationPlayer _animation = new();
	SkinnedModelRenderer _body;
	string _face, _clothes;
	Outfit _written;

	protected override void OnUpdate()
	{
		if ( Look is not { } look || Army is null ) return;
		if ( _face != look.Face || !_body.IsValid() ) Make( look.Face );
		if ( _written != look.Clothes ) (_written, _clothes) = (look.Clothes, Json.Serialize( look.Clothes ));
		_dress.Update( _body, Army, _clothes );

		var stands = _body.Model is { IsError: false } && _animation.Ensure( _body, [(Stance, true)] );
		if ( stands ) _animation.Tick();
		// Someone who changes a part of what they wear goes on being seen.
		if ( !IsReady ) IsReady = stands && _dress.IsReady && _readiness.Check( _body, _dress.Worn );
		if ( IsReady && _body.TryGetBoneTransform( HeadBone, out var head ) ) Head = head.Position;
	}

	void Make( string face )
	{
		if ( _body.IsValid() ) _body.GameObject.Destroy();
		_dress.Clear();
		_animation.Dispose();
		_animation = new();
		_readiness.Reset();
		(_face, IsReady) = (face, false);

		var go = new GameObject( GameObject, false, "Body" );
		_body = go.AddComponent<SkinnedModelRenderer>();
		_body.UseAnimGraph = false;
		var mounted = go.AddComponent<MountedModel>();
		(mounted.MountName, mounted.ModelPath, mounted.Renderer) = ("mcv", face, _body);
		go.Enabled = true;
	}

	protected override void OnDestroy() => _animation.Dispose();
}
