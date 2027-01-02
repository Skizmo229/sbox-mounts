namespace Source1.Mcv;

/// <summary>The mast of a forklift, whose driver raises and lowers the forks with the mouse buttons.</summary>
/// <remarks>
/// The forks have collision and carry what stands on them. The inner mast moves half as fast. The host moves the forks, and everybody else
/// follows smoothly.
/// </remarks>
[Title( "Vehicle Lift" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleLift : Component
{
	const string RaiseAction = "attack1";
	const string LowerAction = "attack2";

	/// <summary>Who is aboard. The driver moves the forks.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>Bone of the forks.</summary>
	[Property] public GameObject Forks { get; set; }
	/// <summary>Bone of the inner mast.</summary>
	[Property] public GameObject Mast { get; set; }
	/// <summary>How far the forks go up, in inches.</summary>
	[Property] public float MaxHeight { get; set; }
	/// <summary>Speed of the forks in inches per second.</summary>
	[Property] public float Speed { get; set; } = 14;
	/// <summary>The space right above the lowered forks, where a load stands.</summary>
	[Property] public BBox LoadSpace { get; set; }

	/// <summary>How far up the forks are, in inches.</summary>
	[Sync( SyncFlags.FromHost )] public float Height { get; private set; }

	/// <summary>On the host: 1 for up, -1 for down, and 0 for neither.</summary>
	int _direction;
	/// <summary>The direction that this machine last sent to the host.</summary>
	int _sentDirection;
	/// <summary>Height of the forks on this machine, in inches.</summary>
	float _drawnHeight;
	/// <summary>Whether this machine's player drove the forklift in the last frame.</summary>
	bool _wasLocalDriver;
	Vector3 _forksRestPosition, _mastRestPosition;

	protected override void OnEnabled()
	{
		VehiclePoseSystem.TakeOverBones( [Forks, Mast] );
		if ( Forks.IsValid() && Mast.IsValid() ) (_forksRestPosition, _mastRestPosition) = (Forks.LocalPosition, Mast.LocalPosition);
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var driver = Crew?.Driver?.GetOccupant();
		var isLocalDriver = driver.IsValid() && !driver.IsProxy;
		if ( isLocalDriver && !_wasLocalDriver )
		{
			static string KeyFor( string action ) => Input.GetButtonOrigin( action ) ?? action;
			Hint.Show( Scene, $"{KeyFor( RaiseAction )} raises the forks, {KeyFor( LowerAction )} lowers them, "
				+ $"{KeyFor( VehicleBuilder.HornAction )} sounds the horn" );
		}
		_wasLocalDriver = isLocalDriver;
		var direction = !isLocalDriver || Input.MouseCursorVisible
			? 0
			: (Input.Down( RaiseAction ) ? 1 : 0) - (Input.Down( LowerAction ) ? 1 : 0);
		if ( isLocalDriver && direction != _sentDirection ) SetDirection( driver, direction );
		_sentDirection = isLocalDriver ? direction : 0;
	}

	protected override void OnFixedUpdate()
	{
		if ( Networking.IsHost )
		{
			if ( Crew?.Driver?.GetOccupant().IsValid() != true ) _direction = 0;
			var height = (Height + _direction * Speed * Time.Delta).Clamp( 0, MaxHeight );
			if ( height != Height ) CarryLoad( height > Height );
			Height = height;
		}
		// This is done in ticks, because a load rests on the forks where they are on this machine.
		var drawn = Networking.IsHost ? Height : _drawnHeight.Approach( Height, Speed * 1.5f * Time.Delta );
		if ( drawn == _drawnHeight || !Forks.IsValid() || !Mast.IsValid() ) return;
		_drawnHeight = drawn;
		Forks.LocalPosition = _forksRestPosition + Vector3.Up * drawn;
		Mast.LocalPosition = _mastRestPosition + Vector3.Up * drawn / 2;
	}

	[Rpc.Host]
	void SetDirection( PlayerController player, int direction )
	{
		if ( VehicleCrew.IsSender( player ) && player == Crew?.Driver?.GetOccupant() ) _direction = direction.Clamp( -1, 1 );
	}

	/// <summary>
	/// Moves what stands on the forks along. Otherwise, a sleeping load would hang in the air on the way down, and one that is only pushed
	/// up by collision would jump and slide off.
	/// </summary>
	void CarryLoad( bool isRising )
	{
		if ( GetComponent<Rigidbody>() is not { PhysicsBody: { } vehicleBody } body ) return;
		vehicleBody.Sleeping = false;
		var place = WorldTransform.PointToWorld( LoadSpace.Center + Vector3.Up * Height );
		var loads = Scene.Trace.Box( LoadSpace.Size, place, place + WorldRotation.Up )
			.Rotated( WorldRotation )
			.IgnoreGameObjectHierarchy( GameObject.Root )
			.WithoutTags( "player", "trigger", "playerclip" )
			.RunAll();
		foreach ( var hit in loads )
		{
			if ( hit.Body is not { BodyType: PhysicsBodyType.Dynamic } load ) continue;
			load.Sleeping = false;
			if ( !isRising ) continue;
			var velocity = body.GetVelocityAtPoint( load.Position ) + WorldRotation.Up * Speed;
			load.Velocity = velocity;
			load.AngularVelocity = vehicleBody.AngularVelocity;
		}
	}
}
