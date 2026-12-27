using System;
using Sandbox.Movement;

namespace Source1.Mcv;

/// <summary>A trailer or a towed gun. A player who looks at its tow eye can hitch it to a vehicle that is backed up to it.</summary>
/// <remarks>
/// The host simulates sprung wheels, which roll freely while towed and are braked while parked, and the spread legs of a gun. A drawbar
/// that swings steers the front wheels, as on a cart. Wheels are counted from the front axle back, the left one of each axle first.
/// </remarks>
[Title( "Vehicle Trailer" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class VehicleTrailer : Component, Component.IPressable
{
	/// <summary>Horizontal distance between the tow eye and a vehicle's hitch up to which the two can be hitched, in inches.</summary>
	const float HitchRange = 90;
	/// <summary>Distance from the tow eye up to which a player can use it, in inches.</summary>
	const float UseRange = 130;
	/// <summary>How far beside the tow eye a player can look, in inches.</summary>
	const float LookTolerance = 34;
	/// <summary>Height at which a drawbar that swings is towed, in inches.</summary>
	const float DrawbarHeight = 22;

	/// <summary>Centers of the left wheels, from front to back. The right ones mirror them.</summary>
	[Property] public List<Vector3> Axles { get; set; } = [];
	/// <summary>Names of the wheels' bones, the left and the right one of each axle in turn.</summary>
	[Property] public List<string> WheelBones { get; set; } = [];
	/// <summary>In inches.</summary>
	[Property] public float WheelRadius { get; set; }
	/// <summary>In inches.</summary>
	[Property] public float WheelWidth { get; set; }
	/// <summary>The ring at the end of the drawbar, or the kingpin of a semi-trailer.</summary>
	[Property] public Vector3 TowEye { get; set; }
	/// <summary>Whether the front of the trailer rests on a tractor.</summary>
	[Property] public bool IsSemi { get; set; }
	/// <summary>Center of mass. It is set again on start, because the engine's Prop moves it to the middle of the collision.</summary>
	[Property] public Vector3 MassCenter { get; set; }
	/// <summary>Height of the tow eye above the ground while towed, in inches.</summary>
	[Property] public float TowHeight { get; set; }
	/// <summary>Bones of a gun's legs, which fold while it is towed.</summary>
	[Property] public List<GameObject> Legs { get; set; } = [];
	/// <summary>How each leg folds: x, y and z are the axis, and w is the angle in degrees.</summary>
	[Property] public List<Vector4> LegFolds { get; set; } = [];
	/// <summary>How far each leg goes up as it folds, in inches.</summary>
	[Property] public List<float> LegRaises { get; set; } = [];
	/// <summary>Time that the legs take to fold, in seconds.</summary>
	[Property] public float FoldTime { get; set; } = 1.5f;
	/// <summary>Points where the spread legs stand on the ground.</summary>
	[Property] public List<Vector3> LegFeet { get; set; } = [];
	/// <summary>Bone of a drawbar that swings. Null if the drawbar is part of the frame.</summary>
	[Property] public GameObject Drawbar { get; set; }
	/// <summary>Draws the trailer.</summary>
	[Property] public SkinnedModelRenderer Renderer { get; set; }
	/// <summary>Name that players see.</summary>
	[Property] public string Title { get; set; }

	/// <summary>The vehicle that tows the trailer, or null.</summary>
	[Sync( SyncFlags.FromHost )] public GameObject TowVehicle { get; private set; }

	/// <summary>The joint to the tow vehicle, or for a drawbar that swings, the filter that stops the two from colliding.</summary>
	GameObject _joint;
	/// <summary>The other end of the joint, on the tow vehicle.</summary>
	GameObject _anchor;
	/// <summary>Stops the trailer from colliding with the vehicle that it was unhitched from while they still overlap.</summary>
	GameObject _separationFilter;
	/// <summary>That vehicle.</summary>
	GameObject _separatingFrom;
	/// <summary>How far each wheel is above its place in the model, in inches.</summary>
	float[] _wheelOffsets = [];
	/// <summary>Where the trailer has been for as long as <see cref="_sinceMoved"/> says.</summary>
	Transform _restTransform;
	TimeSince _sinceMoved;
	/// <summary>Whether the body was asleep in the last tick.</summary>
	bool _wasAsleep;

	protected override void OnEnabled() => VehiclePoseSystem.TakeOverBones( Legs.Append( Drawbar ) );

	protected override void OnStart()
	{
		_sinceMoved = 0;
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body ) return;
		body.GravityScale = Units.Gravity / MathF.Max( Scene.PhysicsWorld.Gravity.Length, 1 );
		body.OverrideMassCenter = true;
		body.MassCenterOverride = MassCenter;
		if ( Legs.Count == 0 || Axles.Count == 0 ) return;
		// Only the middle of a gun has collision, which would give it the inertia of something small. This is that of a box around the gun.
		var size = new Vector3( MathF.Abs( TowEye.x ) * 1.2f, Axles[0].y * 2, 60 );
		var (x, y, z) = (size.x * size.x, size.y * size.y, size.z * size.z);
		body.InertiaTensor = body.Mass / 12 * new Vector3( y + z, x + z, x + y );
		body.InertiaTensorRotation = Rotation.Identity;
	}

	protected override void OnFixedUpdate()
	{
		if ( _wheelOffsets.Length != WheelCount )
			(_wheelOffsets, _drawnOffsets, _wheelAngles) = (new float[WheelCount], new float[WheelCount], new float[WheelCount]);
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { PhysicsBody: { } body } )
		{
			// Everybody else only needs the wheels' offsets.
			for ( var i = 0; i < WheelCount; i++ ) FindGround( i );
			return;
		}
		if ( _joint is not null && !TowVehicle.IsValid() ) DestroyLinks();
		if ( _separationFilter is not null && !IsStillOverlapping() ) DestroyLinks();
		var isTowed = TowVehicle.IsValid();
		if ( UpdateSleep( body, isTowed ) ) return;

		var dt = Time.Delta;
		// Wheels and legs share the weight. A tractor carries half of a semi-trailer's.
		var legs = isTowed ? 0 : LegFeet.Count;
		var carried = body.Mass * (IsSemi && isTowed ? 0.5f : 1) / (WheelCount + legs);
		for ( var i = 0; i < WheelCount; i++ ) ApplyWheelForces( body, i, carried, isTowed, dt );
		for ( var i = 0; i < legs; i++ ) ApplyLegForces( body, i, carried, dt );
		if ( isTowed && Drawbar.IsValid() && TowVehicle.GetComponent<VehicleCrew>() is { } crew ) ApplyDrawbarForces( body, crew );
	}

	/// <summary>
	/// Puts a parked trailer to sleep once it hasn't moved for a while. The engine never does, because the springs push the body in every
	/// tick, and one on a single axle and a prop keeps shuffling.
	/// </summary>
	/// <returns>Whether the trailer sleeps.</returns>
	bool UpdateSleep( PhysicsBody body, bool isTowed )
	{
		if ( body.Sleeping )
		{
			_wasAsleep = true;
			if ( !isTowed ) return true;
			body.Sleeping = false;
		}
		if ( _wasAsleep || isTowed
			|| WorldPosition.Distance( _restTransform.Position ) > 3 || WorldRotation.Distance( _restTransform.Rotation ) > 2.5f )
		{
			_wasAsleep = false;
			_restTransform = WorldTransform;
			_sinceMoved = 0;
		}
		else if ( _sinceMoved > 0.7f )
		{
			body.Velocity = body.AngularVelocity = Vector3.Zero;
			body.Sleeping = true;
			return true;
		}
		return false;
	}

	/// <summary>World position where a vehicle holds a trailer: at its rear at tow height, or on a tractor's fifth wheel.</summary>
	static Vector3 FindHitchPoint( VehicleCrew crew, VehicleTrailer trailer )
	{
		var height = trailer.Drawbar.IsValid() ? DrawbarHeight : trailer.TowHeight;
		var place = trailer.IsSemi ? crew.FifthWheel ?? Vector3.Zero : crew.Hitch.WithZ( height );
		return crew.WorldTransform.PointToWorld( place );
	}

	/// <summary>The nearest vehicle that can tow the trailer from where it is, or null.</summary>
	VehicleCrew FindTowVehicle() => Scene.GetAll<VehicleCrew>()
		.Where( crew => crew.GameObject != GameObject && crew.CanTow && (!IsSemi || crew.FifthWheel is not null)
			&& !Scene.GetAll<VehicleTrailer>().Any( other => other.TowVehicle == crew.GameObject )
			&& (FindHitchPoint( crew, this ) - ToWorld( TowEye )).WithZ( 0 ).Length < HitchRange )
		.OrderBy( crew => FindHitchPoint( crew, this ).Distance( ToWorld( TowEye ) ) )
		.FirstOrDefault();

	/// <summary>Whether a player on foot looks at the tow eye from nearby, or at the hinge of a hitched swinging drawbar.</summary>
	internal bool IsAtTowEye( IPressable.Event e )
	{
		if ( e.Source is not PlayerController player || player.GetComponentInParent<ISitTarget>() is not null ) return false;
		var look = e.Ray ?? player.EyeTransform.ForwardRay;
		var eye = ToWorld( Drawbar.IsValid() && TowVehicle.IsValid() ? Drawbar.LocalPosition : TowEye );
		var along = (eye - look.Position).Dot( look.Forward );
		return along is > 0 and < UseRange && (look.Position + look.Forward * along).Distance( eye ) < LookTolerance;
	}

	bool IPressable.CanPress( IPressable.Event e ) => IsAtTowEye( e ) && (TowVehicle.IsValid() || FindTowVehicle().IsValid());

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		if ( !IsAtTowEye( e ) ) return null;
		if ( TowVehicle.IsValid() ) return new( "Unhitch", "link_off", Title );
		if ( FindTowVehicle() is not { } crew ) return new( "Back a vehicle up to this", "link", Title );
		return new( $"Hitch to {crew.GetComponent<VehicleDisplay>()?.VehicleName ?? "the vehicle"}", "link", Title );
	}

	bool IPressable.Press( IPressable.Event e )
	{
		if ( !IsAtTowEye( e ) ) return false;
		ToggleHitch( e.Source as PlayerController );
		return true;
	}

	[Rpc.Host]
	void ToggleHitch( PlayerController player )
	{
		if ( !VehicleCrew.IsSender( player ) ) return;
		if ( player.WorldPosition.Distance( ToWorld( TowEye ) ) > UseRange * 2 ) return;
		if ( TowVehicle.IsValid() ) Unhitch();
		else if ( FindTowVehicle() is { } crew ) Hitch( crew );
	}

	/// <summary>Only for the host.</summary>
	internal void Hitch( VehicleCrew crew )
	{
		if ( GetComponent<Rigidbody>() is not { } body ) return;
		DestroyLinks();
		var at = FindHitchPoint( crew, this );
		if ( !Drawbar.IsValid() )
		{
			// The player is assumed to pull it the last bit.
			WorldPosition += at - ToWorld( TowEye );
			Transform.ClearInterpolation();
		}
		TowVehicle = crew.GameObject;
		_joint = new GameObject( GameObject, false, "hitch" ) { NetworkMode = NetworkMode.Never };
		if ( Drawbar.IsValid() )
		{
			// ApplyDrawbarForces holds the two together. This only stops them from colliding.
			_joint.AddComponent<PhysicsFilter>().Body = crew.GameObject;
		}
		else
		{
			_joint.LocalPosition = TowEye;
			_anchor = new GameObject( crew.GameObject, true, "hitch" ) { NetworkMode = NetworkMode.Never, WorldPosition = at };
			var ball = _joint.AddComponent<BallJoint>();
			ball.Body = _anchor;
			ball.EnableCollision = false;
			// The default friction locks a joint between bodies this heavy.
			ball.Friction = 0;
		}
		_joint.Enabled = true;
		if ( body.PhysicsBody is { } physics ) physics.Sleeping = false;
	}

	/// <summary>Only for the host. The two can overlap at first, so they only collide again once they are apart.</summary>
	internal void Unhitch()
	{
		var vehicle = TowVehicle;
		DestroyLinks();
		TowVehicle = null;
		if ( !vehicle.IsValid() ) return;
		_separationFilter = new GameObject( GameObject, false, "parting" ) { NetworkMode = NetworkMode.Never };
		_separationFilter.AddComponent<PhysicsFilter>().Body = vehicle;
		_separationFilter.Enabled = true;
		_separatingFrom = vehicle;
	}

	/// <summary>Removes the joint and the collision filters.</summary>
	void DestroyLinks()
	{
		_joint?.Destroy();
		if ( _anchor.IsValid() ) _anchor.Destroy();
		_separationFilter?.Destroy();
		_joint = _anchor = _separationFilter = _separatingFrom = null;
	}

	bool IsStillOverlapping() =>
		_separatingFrom.IsValid() && GameObject.GetBounds().Grow( 4 ).Overlaps( _separatingFrom.GetBounds() );

	Vector3 ToWorld( Vector3 local ) => WorldTransform.PointToWorld( local );

	int WheelCount => Axles.Count * 2;
}
