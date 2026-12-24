namespace Source1.Mcv;

/// <summary>
/// The spade at the back of a self-propelled gun, which two cylinders push down into the ground so that a shot doesn't shove all of it back. The gunner or the
/// driver lowers and raises it. The vehicle stays where it is until it is up again, and a driver who wants to go has it come up first.
/// The host says which way it goes, and every machine moves it.
/// </summary>
[Title( "Vehicle Spade" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleSpade : Component
{
	[Property] public string MountName { get; set; }
	/// <summary>The part of the Sandbox game that drives.</summary>
	[Property] public Component Vehicle { get; set; }
	[Property] public VehicleCrew Crew { get; set; }
	[Property] public VehicleTurret Turret { get; set; }

	// The bones of its model, all of them straight on the vehicle.
	[Property] public GameObject Blade { get; set; }
	/// <summary>The cylinders, and the rods that slide out of them.</summary>
	[Property] public List<GameObject> Tubes { get; set; } = [];
	[Property] public List<GameObject> Rods { get; set; } = [];
	/// <summary>What of it things run into while it is up. In the ground it would lift the vehicle.</summary>
	[Property] public List<Collider> Solids { get; set; } = [];

	/// <summary>Where the blade turns, where a cylinder does, and where its rod is held on the blade when that is up.</summary>
	[Property] public Vector3 Hinge { get; set; }
	[Property] public Vector3 Cylinder { get; set; }
	[Property] public Vector3 Pin { get; set; }
	/// <summary>How far it goes down, in degrees, and where the edge of the blade is then.</summary>
	[Property] public float Angle { get; set; }
	[Property] public Vector3 Edge { get; set; }
	/// <summary>How long that takes, in seconds.</summary>
	[Property] public float Duration { get; set; } = 3;

	[Sync( SyncFlags.FromHost )] public bool IsDown { get; private set; }

	internal const string Action = "attack2";
	/// <summary>The share of a shot's push that is left with the blade in the ground.</summary>
	internal const float Shove = 0.25f;
	/// <summary>In inches a second. Any faster and it would plough.</summary>
	const float Still = 18;
	const string Moving = "Doors.Metal_Old_Move", Stopping = "Doors.Metal_Old_FullStop";

	/// <summary>From 0 when it is up to 1 when it is down.</summary>
	float _share;
	bool _started;

	/// <summary>Whether it keeps the vehicle where it is.</summary>
	internal bool IsHolding => IsDown || _share > 0;

	/// <summary>Whether it is down and there is ground for it.</summary>
	internal bool IsDug => _share >= 1 && Scene.Trace.Ray( WorldTransform.PointToWorld( Edge.WithZ( 25 ) ), WorldTransform.PointToWorld( Edge ) )
		.IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( "player", "npc", "trigger", "projectile", "playerclip" ).Run().Hit;

	internal string Note => IsDown ? "raise the spade" : "lower the spade";

	protected override void OnEnabled()
	{
		foreach ( var bone in Tubes.Concat( Rods ).Append( Blade ).Where( bone => bone.IsValid() ) ) bone.Flags |= GameObjectFlags.ProceduralBone;
	}

	protected override void OnUpdate()
	{
		// Whoever joins finds it as it is.
		if ( !_started ) (_started, _share) = (true, IsDown ? 1 : 0);
		var before = _share;
		_share = _share.Approach( IsDown ? 1 : 0, Time.Delta / Duration );
		Pose();
		if ( Application.IsDedicatedServer ) return;
		if ( before != _share && _share is 0 or 1 && before is > 0 and < 1 ) Cue( Stopping );
		if ( !Input.MouseCursorVisible && Input.Pressed( Action ) && Crew?.LocalSeat is { } seat && IsForIt( seat ) ) Switch( seat.GetOccupant() );
	}

	void Pose()
	{
		foreach ( var solid in Solids.Where( solid => solid.IsValid() ) ) solid.Enabled = _share <= 0;
		if ( !Blade.IsValid() ) return;
		// It starts and stops gently.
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

	bool IsForIt( VehicleSeat seat ) => seat == Crew.Driver || seat.Aims.IsValid() && seat.Aims == Turret;

	[Rpc.Host]
	void Switch( PlayerController player )
	{
		if ( !player.IsValid() || (player.Network.Owner ?? Connection.Host) != Rpc.Caller || !Crew.Seats.Any( seat => seat.GetOccupant() == player && IsForIt( seat ) ) ) return;
		if ( !IsDown && GetComponent<Rigidbody>() is { } body && body.Velocity.Length > Still )
		{
			Hint.Tell( player, "Stop before you lower the spade" );
			return;
		}
		Move( !IsDown );
	}

	void Move( bool down )
	{
		IsDown = down;
		ShowMove();
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !IsDown || !Vehicle.IsValid() || Game.TypeLibrary.GetPropertyValue( Vehicle, "ThrottleDown" ) is not true ) return;
		Hint.Tell( Crew?.Driver?.GetOccupant(), "Raising the spade" );
		Move( false );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void ShowMove() => Cue( Moving );

	void Cue( string name )
	{
		if ( !Application.IsDedicatedServer && Blade.IsValid() && Sounds.Sound( name, MountName ) is { } sound ) Blade.PlaySound( sound );
	}
}
