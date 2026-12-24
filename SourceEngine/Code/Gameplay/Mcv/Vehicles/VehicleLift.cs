namespace Source1.Mcv;

/// <summary>
/// The mast of a forklift. Its driver raises and lowers the forks with the mouse. The inner part of the mast goes half as fast as the forks do, as the chain over
/// it pulls them up. The forks are solid wherever they are, so that what stands on them goes along. The host moves them, and everybody sees where they are.
/// </summary>
[Title( "Vehicle Lift" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleLift : Component
{
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>The bones of its model, both of them straight on the vehicle.</summary>
	[Property] public GameObject Forks { get; set; }
	[Property] public GameObject Mast { get; set; }
	/// <summary>How far the forks go up, in inches, and how fast.</summary>
	[Property] public float Most { get; set; }
	[Property] public float Speed { get; set; } = 14;
	/// <summary>The space right over the forks when they are down, for what stands on them.</summary>
	[Property] public BBox Load { get; set; }

	[Sync( SyncFlags.FromHost )] public float Height { get; private set; }

	const string Up = "attack1", Down = "attack2";

	int _way, _sent;
	float _drawn;
	bool _wasMine;
	Vector3 _forks, _mast;

	protected override void OnEnabled()
	{
		foreach ( var bone in new[] { Forks, Mast }.Where( bone => bone.IsValid() ) ) bone.Flags |= GameObjectFlags.ProceduralBone;
		if ( Forks.IsValid() && Mast.IsValid() ) (_forks, _mast) = (Forks.LocalPosition, Mast.LocalPosition);
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var driver = Crew?.Driver?.GetOccupant();
		var isMine = driver.IsValid() && !driver.IsProxy;
		if ( isMine && !_wasMine ) Hint.Show( Scene, $"{Input.GetButtonOrigin( Up ) ?? Up} raises the forks, {Input.GetButtonOrigin( Down ) ?? Down} lowers them" );
		_wasMine = isMine;
		var way = !isMine || Input.MouseCursorVisible ? 0 : (Input.Down( Up ) ? 1 : 0) - (Input.Down( Down ) ? 1 : 0);
		if ( isMine && way != _sent ) Move( driver, way );
		_sent = isMine ? way : 0;
	}

	[Rpc.Host]
	void Move( PlayerController player, int way )
	{
		if ( player.IsValid() && player == Crew?.Driver?.GetOccupant() && (player.Network.Owner ?? Connection.Host) == Rpc.Caller ) _way = way.Clamp( -1, 1 );
	}

	/// <summary>
	/// What stands on the forks goes along. Asleep, it would hang in the air as they go down, and pushed up by them alone it would jump and slide off.
	/// </summary>
	void Carry( bool up )
	{
		if ( GetComponent<Rigidbody>() is not { PhysicsBody: { } own } body ) return;
		own.Sleeping = false;
		var place = WorldTransform.PointToWorld( Load.Center + Vector3.Up * Height );
		foreach ( var hit in Scene.Trace.Box( Load.Size, place, place + WorldRotation.Up ).Rotated( WorldRotation ).IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( "player", "trigger", "playerclip" ).RunAll() )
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
		// The others get there as smoothly. What is on the forks is held up by where they are here, so it is done in step with that.
		var drawn = Networking.IsHost ? Height : _drawn.Approach( Height, Speed * 1.5f * Time.Delta );
		if ( drawn == _drawn || !Forks.IsValid() || !Mast.IsValid() ) return;
		_drawn = drawn;
		Forks.LocalPosition = _forks + Vector3.Up * drawn;
		Mast.LocalPosition = _mast + Vector3.Up * drawn / 2;
	}
}
