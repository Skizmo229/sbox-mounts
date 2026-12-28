using System;

namespace Source1.Mcv;

/// <summary>
/// Fires the guns, rockets and bombs that are fixed to an aircraft, for whoever sits in one of its seats. It works on any aircraft that it
/// is put on, such as an addon's. The guns fire where this object points, and get more rounds while the aircraft stands still.
/// </summary>
/// <remarks>The shooter's machine tells the host which buttons are down. The host fires the guns.</remarks>
[Title( "Aircraft Armament" ), Category( "Military Conflict: Vietnam" )]
public sealed class AircraftArmament : Component
{
	/// <summary>Name of the object with the seat of whoever fires the guns.</summary>
	[Property] public string SeatName { get; set; } = "pilot_seat";
	/// <summary>The guns, rockets and bombs. Each has a button of its own.</summary>
	[Property] public List<VehicleGun> Guns { get; set; } = [];
	/// <summary>Seconds that the aircraft has to stand still for its guns to get another part of their rounds.</summary>
	[Property] public float RearmTime { get; set; } = 15;

	/// <summary>How far ahead the readout looks for what the guns point at, in inches.</summary>
	const float AimRange = 20000;
	/// <summary>In inches per second.</summary>
	const float MaxParkedSpeed = 20;
	/// <summary>In inches. A bomb that is let go on the ground, or just above it, takes the aircraft with it.</summary>
	const float MinDropHeight = 600;

	BaseChair _seat;
	/// <summary>Only on the host.</summary>
	PlayerController _shooter;
	/// <summary>Only on the host: whether the shooter holds the button of each gun.</summary>
	bool[] _triggers = [];
	/// <summary>What the shooter's machine last told the host.</summary>
	bool[] _sentTriggers = [];
	TimeSince _sinceMoved;
	Vector3 _lastPosition;

	BaseChair Seat => _seat.IsValid() ? _seat
		: _seat = GameObject.Root.GetComponentsInChildren<BaseChair>( true ).FirstOrDefault( seat => seat.GameObject.Name == SeatName );
	PlayerController Occupant => Seat?.GetOccupant();

	/// <summary>Whether a gun drops bombs and is too close to the ground for that.</summary>
	bool IsTooLow( VehicleGun gun ) => gun.ShellSpeed <= 0 && gun.ShellModel is not null && gun.BlastRadius > 0
		&& Scene.Trace.Ray( WorldPosition, WorldPosition + Vector3.Down * MinDropHeight ).IgnoreGameObjectHierarchy( GameObject.Root )
			.WithoutTags( "trigger", "player", "projectile", "playerclip" ).Run().Hit;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var occupant = Occupant;
		if ( !occupant.IsValid() || occupant.IsProxy )
		{
			_sentTriggers = [];
			return;
		}
		var triggers = Guns.Select( gun => !Input.MouseCursorVisible && Input.Down( gun.Action ) ).ToArray();
		if ( _sentTriggers.Length != triggers.Length || !triggers.SequenceEqual( _sentTriggers ) )
			SetTriggers( occupant, _sentTriggers = triggers );
		DrawReadout();
	}

	[Rpc.Host]
	void SetTriggers( PlayerController player, bool[] triggers )
	{
		if ( !player.IsValid() || player != Occupant || Rpc.Caller != Connection.Local && player.Network.Owner != Rpc.Caller ) return;
		// A broken client could send no list at all.
		(_shooter, _triggers) = (player, triggers ?? []);
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( !_shooter.IsValid() || _shooter != Occupant ) (_shooter, _triggers) = (null, []);
		for ( var i = 0; i < Guns.Count; i++ ) Guns[i].Simulate( _shooter, i < _triggers.Length && _triggers[i] && !IsTooLow( Guns[i] ) );

		if ( WorldPosition.Distance( _lastPosition ) > MaxParkedSpeed * Time.Delta || _triggers.Any( isHeld => isHeld ) ) _sinceMoved = 0;
		_lastPosition = WorldPosition;
		if ( _sinceMoved < RearmTime ) return;
		_sinceMoved = 0;
		foreach ( var gun in Guns ) gun.Resupply();
	}

	/// <summary>Draws a ring where the guns point, and a line for each gun with its button and what it has left.</summary>
	void DrawReadout()
	{
		if ( !Scene.Camera.IsValid() || PlayerHud.IsHidden || Guns.Count == 0 ) return;
		using var painter = Scene.Camera.BeginHud();
		var screen = Scene.Camera.ScreenRect.Size;
		// The sizes below are for a screen that is 1080 pixels high.
		var scale = screen.y / 1080;
		var origin = WorldPosition;
		var hit = Scene.Trace.Ray( origin, origin + WorldRotation.Forward * AimRange ).IgnoreGameObjectHierarchy( GameObject.Root )
			.WithoutTags( TraceTags.NonTarget ).UseHitboxes().Run();
		var aimPoint = Scene.Camera.PointToScreenPixels( hit.EndPosition, out var isBehind );
		if ( !isBehind )
		{
			painter.Fill = Color.White.WithAlpha( 0.8f );
			painter.Ring( aimPoint, 10 * scale, 12 * scale );
		}
		for ( var i = 0; i < Guns.Count; i++ )
		{
			var gun = Guns[i];
			var isTooLow = IsTooLow( gun );
			painter.TextStyle = new TextStyle
			{
				Color = gun.IsReady && !isTooLow ? Color.White : new Color( 1, 0.55f, 0.2f ),
				FontSize = 20 * scale,
				Alignment = TextFlag.Center
			};
			var row = new Rect( screen.x * 0.5f - 400 * scale, screen.y * 0.82f + i * 27 * scale, 800 * scale, 27 * scale );
			var button = Input.GetButtonOrigin( gun.Action ) ?? gun.Action;
			painter.Text( $"{button}   {gun.Title}   {gun.AmmoText}{(isTooLow ? "   too low" : "")}", row );
		}
	}
}
