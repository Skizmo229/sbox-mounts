namespace Source1.Mcv;

/// <summary>
/// The mast of a forklift. Its driver raises and lowers the forks with the mouse. The inner part of the mast goes half as fast as the forks
/// do, as the chain over it pulls them up. The forks are solid wherever they are, so that what stands on them goes along. The host moves
/// them, and everybody sees where they are.
/// </summary>
[Title( "Vehicle Lift" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleLift : Component
{
	/// <summary>Who is aboard. The driver moves the forks.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>The bone of the forks.</summary>
	[Property] public GameObject Forks { get; set; }
	/// <summary>The bone of the inner part of the mast.</summary>
	[Property] public GameObject Mast { get; set; }
	/// <summary>How far the forks go up, in inches.</summary>
	[Property] public float Most { get; set; }
	/// <summary>How fast the forks go up and down, in inches per second.</summary>
	[Property] public float Speed { get; set; } = 14;
	/// <summary>The space right over the forks when they are down, where a load stands on them.</summary>
	[Property] public BBox Load { get; set; }

	/// <summary>How far up the forks are, in inches.</summary>
	[Sync( SyncFlags.FromHost )] public float Height { get; private set; }

	/// <summary>The buttons that raise and lower the forks.</summary>
	const string Up = "attack1", Down = "attack2";

	/// <summary>Which way the forks go on the host, and what this machine last told it: 1 for up, -1 for down, and 0 for neither.</summary>
	int _way, _sent;
	/// <summary>How far up the forks are here, in inches.</summary>
	float _drawn;
	/// <summary>Whether the player at this screen drove the forklift in the last frame.</summary>
	bool _wasMine;
	/// <summary>Where the forks and the mast are while they are down.</summary>
	Vector3 _forks, _mast;

	protected override void OnEnabled()
	{
		foreach ( var bone in new[] { Forks, Mast }.Where( bone => bone.IsValid() ) )
			bone.Flags |= GameObjectFlags.ProceduralBone;
		if ( Forks.IsValid() && Mast.IsValid() ) (_forks, _mast) = (Forks.LocalPosition, Mast.LocalPosition);
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var driver = Crew?.Driver?.GetOccupant();
		var isMine = driver.IsValid() && !driver.IsProxy;
		if ( isMine && !_wasMine )
		{
			var (up, down) = (Input.GetButtonOrigin( Up ) ?? Up, Input.GetButtonOrigin( Down ) ?? Down);
			Hint.Show( Scene, $"{up} raises the forks, {down} lowers them" );
		}
		_wasMine = isMine;
		var way = !isMine || Input.MouseCursorVisible ? 0 : (Input.Down( Up ) ? 1 : 0) - (Input.Down( Down ) ? 1 : 0);
		if ( isMine && way != _sent ) Move( driver, way );
		_sent = isMine ? way : 0;
	}

	/// <summary>Tells the host which way the driver moves the forks.</summary>
	[Rpc.Host]
	void Move( PlayerController player, int way )
	{
		if ( !player.IsValid() || player != Crew?.Driver?.GetOccupant() ) return;
		if ( (player.Network.Owner ?? Connection.Host) == Rpc.Caller ) _way = way.Clamp( -1, 1 );
	}

	/// <summary>
	/// Has what stands on the forks go along with them. Asleep, it would hang in the air as they go down, and pushed up by them alone it
	/// would jump and slide off.
	/// </summary>
	void Carry( bool up )
	{
		if ( GetComponent<Rigidbody>() is not { PhysicsBody: { } own } body ) return;
		own.Sleeping = false;
		var place = WorldTransform.PointToWorld( Load.Center + Vector3.Up * Height );
		var loads = Scene.Trace.Box( Load.Size, place, place + WorldRotation.Up )
			.Rotated( WorldRotation )
			.IgnoreGameObjectHierarchy( GameObject.Root )
			.WithoutTags( "player", "trigger", "playerclip" )
			.RunAll();
		foreach ( var hit in loads )
		{
			if ( hit.Body is not { BodyType: PhysicsBodyType.Dynamic } load ) continue;
			load.Sleeping = false;
			if ( !up ) continue;
			var along = body.GetVelocityAtPoint( load.Position ) + WorldRotation.Up * Speed;
			load.Velocity = along;
			load.AngularVelocity = own.AngularVelocity;
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( Networking.IsHost )
		{
			if ( Crew?.Driver?.GetOccupant().IsValid() != true ) _way = 0;
			var height = (Height + _way * Speed * Time.Delta).Clamp( 0, Most );
			if ( height != Height ) Carry( height > Height );
			Height = height;
		}
		// On the other players' machines the forks follow the host's smoothly. A load is held up by where they are here, so this is done in
		// ticks too.
		var drawn = Networking.IsHost ? Height : _drawn.Approach( Height, Speed * 1.5f * Time.Delta );
		if ( drawn == _drawn || !Forks.IsValid() || !Mast.IsValid() ) return;
		_drawn = drawn;
		Forks.LocalPosition = _forks + Vector3.Up * drawn;
		Mast.LocalPosition = _mast + Vector3.Up * drawn / 2;
	}
}
