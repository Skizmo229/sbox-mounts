namespace Source1.Mcv;

/// <summary>The recoil spade of a self-propelled gun, which two hydraulic cylinders press into the ground behind it.</summary>
/// <remarks>
/// The gunner or the driver moves it. The vehicle can't go until it is all the way up again, and a driver who steps on the gas raises it.
/// The host decides which way it goes, and every machine poses it.
/// </remarks>
[Title( "Vehicle Spade" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleSpade : Component
{
	internal const string ToggleAction = "attack2";
	/// <summary>Fraction of a shot's recoil that still moves the vehicle while the blade is dug in.</summary>
	internal const float RecoilFraction = 0.25f;
	/// <summary>The spade can't be lowered above this speed, in inches per second, as it would plow.</summary>
	const float MaxLowerSpeed = 18;
	const string MoveSound = "Doors.Metal_Old_Move";
	const string StopSound = "Doors.Metal_Old_FullStop";

	/// <summary>Name of the mount that has the game's sounds.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>The Sandbox game's component that drives the vehicle.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>Who is aboard. The driver can move the spade.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>The turret whose gunner can move the spade.</summary>
	[Property] public VehicleTurret Turret { get; set; }

	/// <summary>Bone of the blade. This and the bones below rest with the vehicle's rotation.</summary>
	[Property] public GameObject Blade { get; set; }
	/// <summary>Bones of the cylinders, the left one first.</summary>
	[Property] public List<GameObject> Cylinders { get; set; } = [];
	/// <summary>Bones of the rods that slide out of the cylinders, the left one first.</summary>
	[Property] public List<GameObject> Rods { get; set; } = [];
	/// <summary>Collision of the raised spade. It is off while the spade is lowered, as it would lift the vehicle.</summary>
	[Property] public List<Collider> Solids { get; set; } = [];

	/// <summary>Point that the blade turns about.</summary>
	[Property] public Vector3 Hinge { get; set; }
	/// <summary>Point that the left cylinder turns about.</summary>
	[Property] public Vector3 CylinderPivot { get; set; }
	/// <summary>Point that joins the left rod to the raised blade.</summary>
	[Property] public Vector3 RodPin { get; set; }
	/// <summary>Degrees that the blade turns down.</summary>
	[Property] public float LoweredAngle { get; set; }
	/// <summary>Edge of the lowered blade.</summary>
	[Property] public Vector3 LoweredEdge { get; set; }
	/// <summary>Time that lowering or raising takes, in seconds.</summary>
	[Property] public float Duration { get; set; } = 3;

	/// <summary>Whether the spade is lowered, or on its way there.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsLowered { get; private set; }

	/// <summary>From 0 (raised) to 1 (lowered).</summary>
	float _loweredFraction;
	/// <summary>Whether <see cref="_loweredFraction"/> has been set from the synced state, for players who join.</summary>
	bool _hasStarted;

	/// <summary>Whether the spade keeps the vehicle from moving.</summary>
	internal bool IsHolding => IsLowered || _loweredFraction > 0;

	/// <summary>Whether the spade is lowered all the way, with ground under it.</summary>
	internal bool IsDugIn => _loweredFraction >= 1
		&& Scene.Trace.Ray( WorldTransform.PointToWorld( LoweredEdge.WithZ( 25 ) ), WorldTransform.PointToWorld( LoweredEdge ) )
			.IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( TraceTags.NonGround ).Run().Hit;

	/// <summary>What the button does, as text for the gunner.</summary>
	internal string ToggleHint => IsLowered ? "raise the spade" : "lower the spade";

	protected override void OnEnabled() => VehiclePoseSystem.TakeOverBones( Cylinders.Concat( Rods ).Append( Blade ) );

	protected override void OnUpdate()
	{
		if ( !_hasStarted ) (_hasStarted, _loweredFraction) = (true, IsLowered ? 1 : 0);
		var before = _loweredFraction;
		_loweredFraction = _loweredFraction.Approach( IsLowered ? 1 : 0, Time.Delta / Duration );
		Pose();
		if ( Application.IsDedicatedServer ) return;
		if ( before != _loweredFraction && _loweredFraction is 0 or 1 && before is > 0 and < 1 ) PlayAtBlade( StopSound );
		if ( Input.MouseCursorVisible || !Input.Pressed( ToggleAction ) ) return;
		if ( Crew?.LocalSeat is { } seat && CanOperate( seat ) ) Toggle( seat.GetOccupant() );
	}

	/// <summary>Raises the spade when the driver wants to go.</summary>
	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !IsLowered || !Vehicle.Read<bool>( "ThrottleDown" ) ) return;
		Hint.ShowTo( Crew?.Driver?.GetOccupant(), "Raising the spade" );
		SetLowered( false );
	}

	/// <summary>Places the bones, and turns the collision on only while the spade is raised.</summary>
	void Pose()
	{
		foreach ( var solid in Solids.Where( solid => solid.IsValid() ) ) solid.Enabled = _loweredFraction <= 0;
		if ( !Blade.IsValid() ) return;
		// Eases in and out.
		var bladeRotation = Rotation.FromPitch( -LoweredAngle * _loweredFraction * _loweredFraction * (3 - 2 * _loweredFraction) );
		Blade.LocalRotation = bladeRotation;
		for ( var i = 0; i < Cylinders.Count; i++ )
		{
			var side = i == 0 ? 1 : -1;
			var pin = Hinge + bladeRotation * (RodPin - Hinge);
			var cylinderRotation = VehicleTracks.PitchToward( pin - CylinderPivot )
				* VehicleTracks.PitchToward( RodPin - CylinderPivot ).Inverse;
			Cylinders[i].LocalRotation = cylinderRotation;
			Rods[i].LocalPosition = pin.WithY( RodPin.y * side );
			Rods[i].LocalRotation = cylinderRotation;
		}
	}

	/// <summary>Whether whoever sits there can move the spade.</summary>
	bool CanOperate( VehicleSeat seat ) => seat == Crew.Driver || seat.Turret.IsValid() && seat.Turret == Turret;

	[Rpc.Host]
	void Toggle( PlayerController player )
	{
		if ( !VehicleCrew.IsSender( player ) ) return;
		if ( !Crew.Seats.Any( seat => seat.GetOccupant() == player && CanOperate( seat ) ) ) return;
		if ( !IsLowered && GetComponent<Rigidbody>() is { } body && body.Velocity.Length > MaxLowerSpeed )
		{
			Hint.ShowTo( player, "Stop before you lower the spade" );
			return;
		}
		SetLowered( !IsLowered );
	}

	/// <summary>Only for the host.</summary>
	void SetLowered( bool down )
	{
		IsLowered = down;
		PlayMoveSound();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void PlayMoveSound() => PlayAtBlade( MoveSound );

	void PlayAtBlade( string name )
	{
		if ( !Application.IsDedicatedServer && Blade.IsValid() && Sounds.Sound( name, MountName ) is { } sound ) Blade.PlaySound( sound );
	}
}
