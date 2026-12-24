namespace Source1.Mcv;

/// <summary>
/// The spade at the back of a self-propelled gun, which two cylinders push down into the ground so that a shot doesn't shove all of the
/// vehicle back. The gunner or the driver lowers and raises it. The vehicle stays where it is until the spade is up again, and a driver who
/// wants to go has it come up first. The host says which way it goes, and every machine moves it.
/// </summary>
[Title( "Vehicle Spade" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleSpade : Component
{
	/// <summary>Name of the mount that has the game's sounds.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>The component of the Sandbox game that drives the vehicle.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>Who is aboard.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>The turret whose gunner can move the spade.</summary>
	[Property] public VehicleTurret Turret { get; set; }

	// The bones of the spade's model. All of them are turned as the vehicle is.

	/// <summary>The bone of the blade.</summary>
	[Property] public GameObject Blade { get; set; }
	/// <summary>The bones of the cylinders, the left one first.</summary>
	[Property] public List<GameObject> Tubes { get; set; } = [];
	/// <summary>The bones of the rods that slide out of the cylinders, the left one first.</summary>
	[Property] public List<GameObject> Rods { get; set; } = [];
	/// <summary>What things run into while the spade is up. In the ground these would lift the vehicle.</summary>
	[Property] public List<Collider> Solids { get; set; } = [];

	/// <summary>Point that the blade turns about.</summary>
	[Property] public Vector3 Hinge { get; set; }
	/// <summary>Point that the left cylinder turns about.</summary>
	[Property] public Vector3 Cylinder { get; set; }
	/// <summary>Point where the rod of the left cylinder is held on the raised blade.</summary>
	[Property] public Vector3 Pin { get; set; }
	/// <summary>Degrees that the blade goes down.</summary>
	[Property] public float Angle { get; set; }
	/// <summary>Where the edge of the blade is once it is down.</summary>
	[Property] public Vector3 Edge { get; set; }
	/// <summary>How long the spade takes to go down or up, in seconds.</summary>
	[Property] public float Duration { get; set; } = 3;

	/// <summary>Whether the spade is down, or on its way there.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsDown { get; private set; }

	/// <summary>The button that lowers and raises the spade.</summary>
	internal const string Action = "attack2";
	/// <summary>The share of a shot's push that is left with the blade in the ground.</summary>
	internal const float Shove = 0.25f;
	/// <summary>
	/// The fastest that the vehicle may go for the spade to be lowered, in inches per second. Any faster, and the spade would plow.
	/// </summary>
	const float Still = 18;
	/// <summary>Sounds of the game for a spade that moves, and for one that stops.</summary>
	const string Moving = "Doors.Metal_Old_Move", Stopping = "Doors.Metal_Old_FullStop";

	/// <summary>How far down the spade is, from 0 when it is up to 1 when it is down.</summary>
	float _share;
	/// <summary>Whether this machine has had a frame with the spade.</summary>
	bool _started;

	/// <summary>Whether the spade keeps the vehicle where it is.</summary>
	internal bool IsHolding => IsDown || _share > 0;

	/// <summary>Whether the spade is down and there is ground for it.</summary>
	internal bool IsDug => _share >= 1
		&& Scene.Trace.Ray( WorldTransform.PointToWorld( Edge.WithZ( 25 ) ), WorldTransform.PointToWorld( Edge ) )
			.IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( SandboxVehicle.NoGround ).Run().Hit;

	/// <summary>What the button does, for the gunner to read.</summary>
	internal string Note => IsDown ? "raise the spade" : "lower the spade";

	protected override void OnEnabled()
	{
		foreach ( var bone in Tubes.Concat( Rods ).Append( Blade ).Where( bone => bone.IsValid() ) )
			bone.Flags |= GameObjectFlags.ProceduralBone;
	}

	protected override void OnUpdate()
	{
		// Whoever joins finds the spade as it is.
		if ( !_started ) (_started, _share) = (true, IsDown ? 1 : 0);
		var before = _share;
		_share = _share.Approach( IsDown ? 1 : 0, Time.Delta / Duration );
		Pose();
		if ( Application.IsDedicatedServer ) return;
		if ( before != _share && _share is 0 or 1 && before is > 0 and < 1 ) Cue( Stopping );
		if ( Input.MouseCursorVisible || !Input.Pressed( Action ) ) return;
		if ( Crew?.LocalSeat is { } seat && IsForIt( seat ) ) Switch( seat.GetOccupant() );
	}

	/// <summary>Moves the bones to where the spade is, and makes it solid only while it is up.</summary>
	void Pose()
	{
		foreach ( var solid in Solids.Where( solid => solid.IsValid() ) ) solid.Enabled = _share <= 0;
		if ( !Blade.IsValid() ) return;
		// The spade starts and stops gently.
		var turned = Rotation.FromPitch( -Angle * _share * _share * (3 - 2 * _share) );
		Blade.LocalRotation = turned;
		for ( var i = 0; i < Tubes.Count; i++ )
		{
			var side = i == 0 ? 1 : -1;
			var pin = Hinge + turned * (Pin - Hinge);
			var along = VehicleTracks.Facing( pin - Cylinder ) * VehicleTracks.Facing( Pin - Cylinder ).Inverse;
			Tubes[i].LocalRotation = along;
			Rods[i].LocalPosition = pin.WithY( Pin.y * side );
			Rods[i].LocalRotation = along;
		}
	}

	/// <summary>Whether whoever sits there can move the spade.</summary>
	bool IsForIt( VehicleSeat seat ) => seat == Crew.Driver || seat.Aims.IsValid() && seat.Aims == Turret;

	/// <summary>Lowers or raises the spade for a player who asks the host.</summary>
	[Rpc.Host]
	void Switch( PlayerController player )
	{
		if ( !player.IsValid() || (player.Network.Owner ?? Connection.Host) != Rpc.Caller ) return;
		if ( !Crew.Seats.Any( seat => seat.GetOccupant() == player && IsForIt( seat ) ) ) return;
		if ( !IsDown && GetComponent<Rigidbody>() is { } body && body.Velocity.Length > Still )
		{
			Hint.Tell( player, "Stop before you lower the spade" );
			return;
		}
		Move( !IsDown );
	}

	/// <summary>Has the spade go down or up. Only the host does this.</summary>
	void Move( bool down )
	{
		IsDown = down;
		ShowMove();
	}

	/// <summary>Raises the spade when the driver wants to go.</summary>
	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !IsDown || !Vehicle.Read<bool>( "ThrottleDown" ) ) return;
		Hint.Tell( Crew?.Driver?.GetOccupant(), "Raising the spade" );
		Move( false );
	}

	/// <summary>Plays the sound of the spade for everybody.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	void ShowMove() => Cue( Moving );

	/// <summary>Plays one of the game's sounds at the blade.</summary>
	void Cue( string name )
	{
		if ( !Application.IsDedicatedServer && Blade.IsValid() && Sounds.Sound( name, MountName ) is { } sound ) Blade.PlaySound( sound );
	}
}
