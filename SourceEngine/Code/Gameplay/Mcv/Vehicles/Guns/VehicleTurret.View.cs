using System;

namespace Source1.Mcv;

/// <summary>What the gunner sees: the gunsight, the third-person view and the readout on the screen.</summary>
public sealed partial class VehicleTurret
{
	/// <summary>The button that looks through the gunsight.</summary>
	const string ZoomAction = "Run";
	/// <summary>Inches that the third-person view circles above the turret. The camera is this much higher again.</summary>
	const float ThirdPersonHeight = 70;
	/// <summary>
	/// The steepest that the third-person view looks up from below, in degrees. Beyond that it only tilts, or the camera would be down on
	/// the ground beside the vehicle.
	/// </summary>
	const float MaxThirdPersonUpAngle = 18;

	/// <summary>The player on this machine who looks through the gunsight.</summary>
	PlayerController _sightUser;
	float _normalLookSensitivity;

	bool IsUsingSight( PlayerController player ) => Sight.IsValid() && player == Gunner?.GetOccupant()
		&& !player.ThirdPerson && !Input.MouseCursorVisible && Input.Down( ZoomAction );

	/// <summary>Starts to look through the gunsight, or stops for null. The view turns slower by the magnification.</summary>
	void SetSightUser( PlayerController player )
	{
		if ( player == _sightUser ) return;
		if ( _sightUser.IsValid() ) _sightUser.LookSensitivity = _normalLookSensitivity;
		_sightUser = player;
		if ( !player.IsValid() ) return;
		_normalLookSensitivity = player.LookSensitivity;
		player.LookSensitivity = _normalLookSensitivity / Zoom;
	}

	/// <summary>After the player's own code has moved the camera.</summary>
	int ICameraModifier.CameraOrder => 110;

	void ICameraModifier.ModifyCamera( CameraComponent camera, ref CameraView view )
	{
		if ( Scene.Camera != camera || Gunner?.GetOccupant() is not { IsValid: true, IsProxy: false } gunner ) return;
		if ( _sightUser == gunner )
		{
			view.Position = Sight.WorldPosition;
			view.FieldOfView = (MathF.Atan( MathF.Tan( view.FieldOfView.DegreeToRadian() / 2 ) / Zoom ) * 2).RadianToDegree();
		}
		else if ( gunner.ThirdPerson && ThirdPersonDistance > 0 )
		{
			var middle = TraverseBone.WorldPosition + Vector3.Up * ThirdPersonHeight;
			var angles = view.Rotation.Angles();
			var back = Rotation.From( MathF.Max( angles.pitch, -MaxThirdPersonUpAngle ), angles.yaw, 0 ).Backward;
			var wanted = middle + back * ThirdPersonDistance + Vector3.Up * ThirdPersonHeight;
			view.Position = Scene.Trace.Sphere( 8, middle, wanted ).WithTag( "world" )
				.IgnoreGameObjectHierarchy( GameObject.Root ).Run().EndPosition;
		}
	}

	/// <summary>
	/// Draws a crosshair, a ring where the barrel points, the ammunition of each gun and the other buttons. Sizes are for a screen that is
	/// 1080 pixels high.
	/// </summary>
	void DrawHud()
	{
		var camera = Scene.Camera;
		if ( !camera.IsValid() || PlayerHud.IsHidden || Guns.Count == 0 ) return;
		using var painter = camera.BeginHud();
		var screen = camera.ScreenRect.Size;
		var scale = screen.y / 1080;
		var middle = screen * 0.5f;
		GunHud.DrawCrosshair( painter, middle, scale );

		// The ring lags behind the crosshair while the turret turns.
		var muzzle = Guns[0].Boresight;
		var hit = TraceLine( muzzle.Position, muzzle.Position + muzzle.Forward * MaxAimDistance );
		var ringColor = Guns[0].IsReady ? GunHud.CrosshairColor : new Color( 1, 0.55f, 0.1f );
		GunHud.DrawRing( painter, camera, hit.EndPosition, ringColor, scale );

		for ( var i = 0; i < Guns.Count; i++ )
		{
			var gun = Guns[i];
			var key = Guns.Count > 1 ? $"{GunHud.GetKey( gun.Action )}   " : "";
			var color = gun.IsReady ? Color.White : new Color( 1, 0.55f, 0.2f );
			GunHud.DrawText( painter, $"{key}{gun.Title}   {gun.AmmoText}", color, 22 * scale,
				new Rect( middle.x - 400 * scale, screen.y * 0.8f + i * 30 * scale, 800 * scale, 30 * scale ) );
		}

		var hints = new List<(string Action, string Text)>();
		if ( Spade.IsValid() ) hints.Add( (VehicleSpade.ToggleAction, Spade.ToggleHint) );
		if ( Sight.IsValid() && _sightUser is null && Gunner?.GetOccupant() is { IsValid: true, IsProxy: false, ThirdPerson: false } )
			hints.Add( (ZoomAction, "gunsight") );
		for ( var i = 0; i < hints.Count; i++ )
			GunHud.DrawText( painter, $"{GunHud.GetKey( hints[i].Action )}   {hints[i].Text}", GunHud.CrosshairColor, 18 * scale,
				new Rect( middle.x - 400 * scale, screen.y * 0.8f + (Guns.Count * 30 + i * 26) * scale, 800 * scale, 26 * scale ) );
	}
}
