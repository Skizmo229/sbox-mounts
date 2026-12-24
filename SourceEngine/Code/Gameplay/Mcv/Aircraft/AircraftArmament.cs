using System;

namespace Source1.Mcv;

/// <summary>
/// Guns, rockets and bombs that are fixed to an aircraft, for whoever sits in one of its seats. The aircraft can be anybody's: this
/// component only has to be somewhere on it. The guns fire where this object points, and are filled up again when the aircraft has stood
/// still for a while.
/// </summary>
[Title( "Aircraft Armament" ), Category( "Military Conflict: Vietnam" )]
public sealed class AircraftArmament : Component
{
	/// <summary>The name of the object with the seat. Whoever sits there fires the guns.</summary>
	[Property] public string SeatName { get; set; } = "pilot_seat";
	/// <summary>The guns, rockets and bombs. Each is fired by its own button.</summary>
	[Property] public List<VehicleGun> Guns { get; set; } = [];
	/// <summary>How many seconds the aircraft has to stand still before its guns are filled up.</summary>
	[Property] public float RearmTime { get; set; } = 15;

	/// <summary>How far ahead the readout looks for what the guns point at, in inches.</summary>
	const float Range = 20000;
	/// <summary>An aircraft that is slower than this counts as standing still, in inches per second.</summary>
	const float Still = 20;
	/// <summary>Bombs aren't let go any closer to the ground than this, in inches.</summary>
	const float LowestDrop = 600;

	BaseChair _seat;
	// The host's: who holds the triggers, and which of the guns' triggers they hold.
	PlayerController _shooter;
	bool[] _triggers = [];
	// What the shooter's own machine last told the host.
	bool[] _sent = [];
	TimeSince _sinceMoved;
	Vector3 _last;

	BaseChair Seat => _seat.IsValid() ? _seat
		: _seat = GameObject.Root.GetComponentsInChildren<BaseChair>( true ).FirstOrDefault( seat => seat.GameObject.Name == SeatName );
	PlayerController Shooter => Seat?.GetOccupant();

	/// <summary>
	/// Whether a gun drops bombs and is too close to the ground for that. A bomb that is let go on the ground, or just above it, takes the
	/// aircraft with it, so it stays where it is.
	/// </summary>
	bool IsTooLow( VehicleGun gun ) => gun.ShellSpeed <= 0 && gun.ShellModel is not null && gun.BlastRadius > 0
		&& Scene.Trace.Ray( WorldPosition, WorldPosition + Vector3.Down * LowestDrop ).IgnoreGameObjectHierarchy( GameObject.Root )
			.WithoutTags( "trigger", "player", "projectile", "playerclip" ).Run().Hit;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var shooter = Shooter;
		if ( !shooter.IsValid() || shooter.IsProxy )
		{
			_sent = [];
			return;
		}
		var triggers = Guns.Select( gun => !Input.MouseCursorVisible && Input.Down( gun.Action ) ).ToArray();
		if ( _sent.Length != triggers.Length || !triggers.SequenceEqual( _sent ) ) SetTriggers( shooter, _sent = triggers );
		DrawReadout();
	}

	[Rpc.Host]
	void SetTriggers( PlayerController player, bool[] down )
	{
		if ( !player.IsValid() || player != Shooter || Rpc.Caller != Connection.Local && player.Network.Owner != Rpc.Caller ) return;
		(_shooter, _triggers) = (player, down);
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( !_shooter.IsValid() || _shooter != Shooter ) (_shooter, _triggers) = (null, []);
		for ( var i = 0; i < Guns.Count; i++ ) Guns[i].Simulate( _shooter, i < _triggers.Length && _triggers[i] && !IsTooLow( Guns[i] ) );

		if ( WorldPosition.Distance( _last ) > Still * Time.Delta || _triggers.Any( down => down ) ) _sinceMoved = 0;
		_last = WorldPosition;
		if ( _sinceMoved < RearmTime ) return;
		_sinceMoved = 0;
		foreach ( var gun in Guns ) gun.Resupply();
	}

	/// <summary>Draws a ring where this object points, and a line for each gun with its button and what it has left.</summary>
	void DrawReadout()
	{
		if ( !Scene.Camera.IsValid() || VehicleDisplay.IsHudHidden || Guns.Count == 0 ) return;
		using var painter = Scene.Camera.BeginHud();
		var screen = Scene.Camera.ScreenRect.Size;
		// Sizes below are for a screen that is 1080 pixels high.
		var scale = screen.y / 1080;
		var from = WorldPosition;
		var hit = Scene.Trace.Ray( from, from + WorldRotation.Forward * Range ).IgnoreGameObjectHierarchy( GameObject.Root )
			.WithoutTags( "trigger", "projectile", "playerclip" ).UseHitboxes().Run();
		var point = Scene.Camera.PointToScreenPixels( hit.EndPosition, out var isBehind );
		if ( !isBehind )
		{
			painter.Fill = Color.White.WithAlpha( 0.8f );
			painter.Ring( point, 10 * scale, 12 * scale );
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
			painter.Text( $"{Input.GetButtonOrigin( gun.Action ) ?? gun.Action}   {gun.Title}   {gun.Note}{(isTooLow ? "   too low" : "")}",
				new Rect( screen.x * 0.5f - 400 * scale, screen.y * 0.82f + i * 27 * scale, 800 * scale, 27 * scale ) );
		}
	}
}
