using System;
using Sandbox.Movement;

namespace Source1.Mcv;

/// <summary>
/// Turns the third-person camera around the player while a key is held. Meanwhile, the player, what they hold and the turret that they aim
/// keep pointing where they did. When the key is let go, the camera swings back.
/// </summary>
public sealed class LookAroundSystem : GameObjectSystem<LookAroundSystem>, ICameraModifier
{
	/// <summary>How fast the camera swings back, per second.</summary>
	const float ReturnRate = 8;
	/// <summary>Steepest view from above and below, in degrees.</summary>
	const float MaxPitch = 85;

	[Title( "Key To Look Around In Third Person" ), Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_look_key", ConVarFlags.Saved,
		Help = "Hold this key in third person to turn the camera around yourself or your vehicle. Empty for none." )]
	public static string Key { get; set; } = "mouse3";

	/// <summary>How far the camera is turned from where it would be.</summary>
	Angles _turn;
	PlayerController _player;

	/// <summary>Whether the camera looks elsewhere than the player does.</summary>
	internal bool IsTurned => _turn.yaw != 0 || _turn.pitch != 0;

	// The players' own code reads the mouse in the update that follows.
	public LookAroundSystem( Scene scene ) : base( scene ) => Listen( Stage.StartUpdate, -100, ReadMouse, nameof( LookAroundSystem ) );

	void ReadMouse()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying || MilitaryConflictVietnam.Mounted is null ) return;
		if ( !_player.IsValid() || _player.IsProxy )
			_player = Scene.GetAll<PlayerController>().FirstOrDefault( player => !player.IsProxy );
		if ( !_player.IsValid() || !_player.ThirdPerson )
		{
			_turn = Angles.Zero;
			return;
		}
		if ( !string.IsNullOrEmpty( Key ) && !Input.MouseCursorVisible && Input.Keyboard.Down( Key ) && !IsKeyTaken( _player ) )
		{
			var look = Input.AnalogLook;
			_turn.yaw = MathX.DeltaDegrees( 0, _turn.yaw + look.yaw );
			_turn.pitch = (_turn.pitch + look.pitch).Clamp( -MaxPitch * 2, MaxPitch * 2 );
			Input.AnalogLook = default;
			return;
		}
		if ( !IsTurned ) return;
		_turn *= MathF.Exp( -ReturnRate * RealTime.Delta );
		if ( MathF.Abs( _turn.yaw ) + MathF.Abs( _turn.pitch ) < 0.1f ) _turn = Angles.Zero;
	}

	/// <summary>Whether what the player holds may have a use for the key: the Sandbox game's tool gun, or a weapon of another game.</summary>
	static bool IsKeyTaken( PlayerController player )
	{
		if ( player.GetComponentInParent<ISitTarget>() is not null ) return false;
		var held = player.GetComponentInChildren<BaseInventoryComponent>()?.ActiveItem;
		return held is Weapon weapon && MountContent.OfWeapon( weapon ) != McvMount.Ident || held?.GetType().Name == "Toolgun";
	}

	/// <summary>After the cameras of players, vehicles and turrets.</summary>
	int ICameraModifier.CameraOrder => 190;

	void ICameraModifier.ModifyCamera( CameraComponent camera, ref CameraView view )
	{
		if ( !IsTurned || Scene.Camera != camera || !_player.IsValid() || !_player.ThirdPerson ) return;
		// The camera goes around the point in the middle of the screen that is nearest to the player.
		var distance = MathF.Max( (_player.EyeTransform.Position - view.Position).Dot( view.Rotation.Forward ), 0 );
		var middle = view.Position + view.Rotation.Forward * distance;
		var seat = _player.GetComponentInParent<ISitTarget>() as Component;
		// With a wall behind the player, the camera has been moved nearer. That wall isn't in the way on the other sides.
		if ( !seat.IsValid() ) distance = MathF.Max( distance, _player.CameraOffset.x * _player.WorldScale.x );

		var angles = view.Rotation.Angles();
		var turned = Rotation.From( (angles.pitch + _turn.pitch).Clamp( -MaxPitch, MaxPitch ), angles.yaw + _turn.yaw, angles.roll );
		var trace = Scene.Trace.Sphere( 8, middle, middle + turned.Backward * distance );
		trace = seat.IsValid()
			? trace.WithTag( "world" ).IgnoreGameObjectHierarchy( seat.GameObject.Root )
			: trace.WithoutTags( _player.CameraCollisionIgnore ).IgnoreGameObjectHierarchy( _player.GameObject );
		view.Position = trace.Run().EndPosition;
		view.Rotation = turned;
	}
}
