using System;
using Sandbox.Movement;

namespace Source1.Mcv;

/// <summary>
/// Something on wheels that a vehicle tows. Whoever looks at its drawbar and presses use hitches it to the vehicle that is backed up to it,
/// or lets it go. Its wheels roll by themselves, and are braked while it stands alone. A trailer whose drawbar swings steers its front
/// wheels with that, as a cart does. Wheels are counted from the front axle back, on each axle the left one first.
/// </summary>
[Title( "Vehicle Trailer" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleTrailer : Component, Component.IPressable
{
	/// <summary>Centers of the left wheels, from the front to the back. The right ones mirror them.</summary>
	[Property] public List<Vector3> Axles { get; set; } = [];
	/// <summary>Names of the wheels' bones, the left and the right one of each axle in turn.</summary>
	[Property] public List<string> Bones { get; set; } = [];
	/// <summary>Radius of a wheel in inches.</summary>
	[Property] public float Radius { get; set; }
	/// <summary>Width of a wheel in inches.</summary>
	[Property] public float Width { get; set; }
	/// <summary>The ring at the end of the drawbar, or the pin under the front of a semi-trailer.</summary>
	[Property] public Vector3 Eye { get; set; }
	/// <summary>Whether the front of the trailer lies on a tractor.</summary>
	[Property] public bool IsSemi { get; set; }
	/// <summary>
	/// The trailer's center of mass. It has to be set again when the trailer starts, because the engine's prop puts it in the middle of
	/// what is solid of the trailer.
	/// </summary>
	[Property] public Vector3 MassCenter { get; set; }
	/// <summary>Height of the ring or the pin above the ground while the trailer is towed, in inches.</summary>
	[Property] public float TowHeight { get; set; }
	/// <summary>The legs of a gun, which fold while it is towed.</summary>
	[Property] public List<GameObject> Legs { get; set; } = [];
	/// <summary>How each leg folds: x, y and z are the axis that it turns about, and w is how many degrees it turns.</summary>
	[Property] public List<Vector4> Folds { get; set; } = [];
	/// <summary>How far each leg goes up as it folds, in inches.</summary>
	[Property] public List<float> Raises { get; set; } = [];
	/// <summary>How long the legs take to fold, in seconds.</summary>
	[Property] public float FoldTime { get; set; } = 1.5f;
	/// <summary>Points where the legs stand on the ground while they are out.</summary>
	[Property] public List<Vector3> Feet { get; set; } = [];
	/// <summary>The bone of a drawbar that swings, or nothing for one that is part of the frame.</summary>
	[Property] public GameObject Drawbar { get; set; }
	/// <summary>The trailer's model, whose bones are moved.</summary>
	[Property] public SkinnedModelRenderer Body { get; set; }
	/// <summary>Name that players see.</summary>
	[Property] public string Title { get; set; }

	/// <summary>The vehicle that tows the trailer.</summary>
	[Sync( SyncFlags.FromHost )] public GameObject Tower { get; private set; }

	/// <summary>
	/// How near the ring and the vehicle's hitch have to be to each other, how near somebody has to be to the ring to see it, and how far
	/// beside it they can look, in inches.
	/// </summary>
	const float Reach = 90, Near = 130, Beside = 34;
	/// <summary>How far the springs give under the trailer's weight, and how much further up a wheel goes, in inches.</summary>
	const float Sag = 2, Jounce = 5;
	/// <summary>
	/// How hard the wheels hold on to the ground and how much they are held back as they roll, as shares of the weight on them.
	/// </summary>
	const float Grip = 0.8f, Rolling = 0.015f;
	/// <summary>Gravity in inches per second squared.</summary>
	const float Gravity = 386.1f;
	/// <summary>
	/// The furthest that a drawbar that swings turns the front wheels, in degrees. Those of other trailers turn half as far.
	/// </summary>
	const float MostSteer = 65;
	/// <summary>Height that a drawbar that swings is towed at, in inches.</summary>
	const float DrawbarHeight = 22;

	/// <summary>
	/// What ties the trailer to the vehicle, the object that this is tied to on the vehicle, and what keeps the two from bumping into each
	/// other after they are unhitched.
	/// </summary>
	GameObject _joint, _anchor, _parting;
	/// <summary>The vehicle that the trailer was just unhitched from, while the two can still be in each other.</summary>
	GameObject _partingFrom;
	/// <summary>
	/// For each wheel, how far up it is from where it rests and how far up it is drawn, in inches, and how far it has turned, in degrees.
	/// </summary>
	float[] _offsets = [], _drawn = [], _turned = [];
	/// <summary>Where the trailer was in the last frame.</summary>
	Vector3? _last;
	/// <summary>How far the legs are folded, from 0 to 1.</summary>
	float? _folded;
	/// <summary>Where the legs are while they are out.</summary>
	Vector3[] _legs = [];
	/// <summary>Where the trailer has been since <see cref="_sinceMoved"/>.</summary>
	Transform _rest;
	TimeSince _sinceMoved;
	/// <summary>Whether the trailer was asleep in the last tick.</summary>
	bool _isParked;

	/// <summary>The place in the world of a point on the trailer.</summary>
	Vector3 Place( Vector3 local ) => WorldTransform.PointToWorld( local );
	/// <summary>1 for a wheel on the left, and -1 for one on the right.</summary>
	float SideOf( int wheel ) => wheel % 2 == 0 ? 1 : -1;
	/// <summary>Center of a wheel on the trailer.</summary>
	Vector3 Hub( int wheel ) => Axles[wheel / 2].WithY( Axles[wheel / 2].y * SideOf( wheel ) );
	/// <summary>How many wheels there are.</summary>
	int Count => Axles.Count * 2;

	/// <summary>
	/// The place in the world where a vehicle holds a trailer: at the vehicle's back, as high as the trailer is towed, or on the plate of a
	/// tractor.
	/// </summary>
	static Vector3 HitchOf( VehicleCrew crew, VehicleTrailer trailer )
	{
		var height = trailer.Drawbar.IsValid() ? DrawbarHeight : trailer.TowHeight;
		var place = trailer.IsSemi ? crew.FifthWheel ?? Vector3.Zero : crew.Hitch.WithZ( height );
		return crew.WorldTransform.PointToWorld( place );
	}

	/// <summary>The nearest vehicle that can tow the trailer from where it is, or null.</summary>
	VehicleCrew FindTower() => Scene.GetAll<VehicleCrew>()
		.Where( crew => crew.GameObject != GameObject && crew.CanTow && (!IsSemi || crew.FifthWheel is not null)
			&& !Scene.GetAll<VehicleTrailer>().Any( other => other.Tower == crew.GameObject )
			&& (HitchOf( crew, this ) - Place( Eye )).WithZ( 0 ).Length < Reach )
		.OrderBy( crew => HitchOf( crew, this ).Distance( Place( Eye ) ) )
		.FirstOrDefault();

	// What somebody next to the trailer can do.

	/// <summary>
	/// Whether a player on foot looks at the ring from next to it. On a trailer whose drawbar swings, it is the drawbar that counts.
	/// </summary>
	internal bool IsAtEye( IPressable.Event e )
	{
		if ( e.Source is not PlayerController player || player.GetComponentInParent<ISitTarget>() is not null ) return false;
		var look = e.Ray ?? player.EyeTransform.ForwardRay;
		var eye = Place( Drawbar.IsValid() && Tower.IsValid() ? Drawbar.LocalPosition : Eye );
		var along = (eye - look.Position).Dot( look.Forward );
		return along is > 0 and < Near && (look.Position + look.Forward * along).Distance( eye ) < Beside;
	}

	bool IPressable.CanPress( IPressable.Event e ) => IsAtEye( e ) && (Tower.IsValid() || FindTower().IsValid());

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		if ( !IsAtEye( e ) ) return null;
		if ( Tower.IsValid() ) return new( "Unhitch", "link_off", Title );
		if ( FindTower() is not { } crew ) return new( "Back a vehicle up to this", "link", Title );
		return new( $"Hitch to {crew.GetComponent<VehicleDisplay>()?.Name ?? "the vehicle"}", "link", Title );
	}

	bool IPressable.Press( IPressable.Event e )
	{
		if ( !IsAtEye( e ) ) return false;
		Switch( e.Source as PlayerController );
		return true;
	}

	/// <summary>Hitches or unhitches the trailer for a player who asks the host.</summary>
	[Rpc.Host]
	void Switch( PlayerController player )
	{
		if ( !player.IsValid() || (player.Network.Owner ?? Connection.Host) != Rpc.Caller ) return;
		if ( player.WorldPosition.Distance( Place( Eye ) ) > Near * 2 ) return;
		if ( Tower.IsValid() ) Unhitch();
		else if ( FindTower() is { } crew ) Hitch( crew );
	}

	/// <summary>Hitches the trailer to a vehicle. Only the host does this.</summary>
	internal void Hitch( VehicleCrew crew )
	{
		if ( GetComponent<Rigidbody>() is not { } body ) return;
		Release();
		var at = HitchOf( crew, this );
		if ( !Drawbar.IsValid() )
		{
			// Whoever hitches the trailer pulls it the last bit.
			WorldPosition += at - Place( Eye );
			Transform.ClearInterpolation();
		}
		Tower = crew.GameObject;
		_joint = new GameObject( GameObject, false, "hitch" ) { NetworkMode = NetworkMode.Never };
		if ( Drawbar.IsValid() )
		{
			// The drawbar holds the trailer and the vehicle at its own length. The filter only keeps them from bumping into each other.
			_joint.AddComponent<PhysicsFilter>().Body = crew.GameObject;
		}
		else
		{
			_joint.LocalPosition = Eye;
			// Each side of the joint is where its object is.
			_anchor = new GameObject( crew.GameObject, true, "hitch" ) { NetworkMode = NetworkMode.Never, WorldPosition = at };
			var ball = _joint.AddComponent<BallJoint>();
			ball.Body = _anchor;
			ball.EnableCollision = false;
			// A joint has friction of its own, which is so much between two bodies this heavy that they don't bend at all.
			ball.Friction = 0;
		}
		_joint.Enabled = true;
		if ( body.PhysicsBody is { } physics ) physics.Sleeping = false;
	}

	/// <summary>
	/// Unhitches the trailer. Only the host does this. The trailer and the vehicle can be in each other then, so they only bump into each
	/// other again once they are apart.
	/// </summary>
	internal void Unhitch()
	{
		var tower = Tower;
		Release();
		Tower = null;
		if ( !tower.IsValid() ) return;
		_parting = new GameObject( GameObject, false, "parting" ) { NetworkMode = NetworkMode.Never };
		_parting.AddComponent<PhysicsFilter>().Body = tower;
		_parting.Enabled = true;
		_partingFrom = tower;
	}

	/// <summary>Takes away what ties the trailer to a vehicle, and what keeps the two from bumping into each other.</summary>
	void Release()
	{
		_joint?.Destroy();
		if ( _anchor.IsValid() ) _anchor.Destroy();
		_parting?.Destroy();
		_joint = _anchor = _parting = _partingFrom = null;
	}

	protected override void OnStart()
	{
		_sinceMoved = 0;
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body ) return;
		body.GravityScale = Gravity / MathF.Max( Scene.PhysicsWorld.Gravity.Length, 1 );
		body.OverrideMassCenter = true;
		body.MassCenterOverride = MassCenter;
		if ( Legs.Count == 0 || Axles.Count == 0 ) return;
		// Only the middle of a gun is solid, so by that alone the gun would turn over like something small. This is how hard a box as long
		// and wide as the gun turns.
		var size = new Vector3( MathF.Abs( Eye.x ) * 1.2f, Axles[0].y * 2, 60 );
		var (x, y, z) = (size.x * size.x, size.y * size.y, size.z * size.z);
		body.InertiaTensor = body.Mass / 12 * new Vector3( y + z, x + z, x + y );
		body.InertiaTensorRotation = Rotation.Identity;
	}

	protected override void OnFixedUpdate()
	{
		if ( _offsets.Length != Count ) (_offsets, _drawn, _turned) = (new float[Count], new float[Count], new float[Count]);
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { PhysicsBody: { } body } )
		{
			// The other players' machines only need to know where the wheels are.
			for ( var i = 0; i < Count; i++ ) FindGround( i );
			return;
		}
		if ( _joint is not null && !Tower.IsValid() ) Release();
		if ( _parting is not null && !IsStillParting() ) Release();
		var isTowed = Tower.IsValid();
		if ( IsAsleep( body, isTowed ) ) return;

		var dt = Time.Delta;
		// Wheels and legs share the weight. A tractor takes half of a semi-trailer's.
		var legs = isTowed ? 0 : Feet.Count;
		var carried = body.Mass * (IsSemi && isTowed ? 0.5f : 1) / (Count + legs);
		for ( var i = 0; i < Count; i++ ) PushWheel( body, i, carried, isTowed, dt );
		for ( var i = 0; i < legs; i++ ) PushLeg( body, i, carried, dt );
		if ( isTowed && Drawbar.IsValid() && Tower.GetComponent<VehicleCrew>() is { } crew ) Pull( body, crew );
	}

	/// <summary>Whether the trailer can still be in the vehicle that it was unhitched from.</summary>
	bool IsStillParting() =>
		_partingFrom.IsValid() && GameObject.GetBounds().Grow( 4 ).Overlaps( _partingFrom.GetBounds() );

	/// <summary>
	/// Puts a trailer that stands alone to sleep once it hasn't moved for a while. The engine never sees it as still, because its springs
	/// always push it, and a trailer on two wheels and a prop shuffles about on those. Whatever wakes the trailer up starts this over.
	/// </summary>
	/// <returns>Whether the trailer sleeps.</returns>
	bool IsAsleep( PhysicsBody body, bool isTowed )
	{
		if ( body.Sleeping )
		{
			_isParked = true;
			if ( !isTowed ) return true;
			body.Sleeping = false;
		}
		if ( _isParked || isTowed || WorldPosition.Distance( _rest.Position ) > 3 || WorldRotation.Distance( _rest.Rotation ) > 2.5f )
		{
			_isParked = false;
			_rest = WorldTransform;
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

	/// <summary>Pushes the trailer up with the spring of a wheel, and has the wheel roll ahead and hold on to the side.</summary>
	/// <param name="body">The trailer's body.</param>
	/// <param name="wheel">Number of the wheel.</param>
	/// <param name="carried">Mass that the wheel carries, in kilograms.</param>
	/// <param name="isTowed">Whether the wheel rolls freely. The wheels of a trailer that stands alone are braked.</param>
	/// <param name="dt">Length of the tick in seconds.</param>
	void PushWheel( PhysicsBody body, int wheel, float carried, bool isTowed, float dt )
	{
		// The fastest that a wheel's push can throw the trailer up, in inches per second, however hard it lands.
		const float Bounce = 60;
		if ( FindGround( wheel ) is not { } ground ) return;
		var stiffness = carried * Gravity / Sag;
		var damping = 2 * 0.35f * MathF.Sqrt( stiffness * carried );
		var offset = _offsets[wheel];
		var point = Place( Hub( wheel ) ) + WorldRotation.Up * (offset - Radius);
		var speed = body.GetVelocityAtPoint( point )
			- (ground.Body.IsValid() ? ground.Body.GetVelocityAtPoint( point ) : Vector3.Zero);
		var give = Give( body, point, ground.Normal );
		// Past where the wheel can go, it is much harder to push up.
		var push = stiffness * (offset + Sag) + (offset > Jounce ? stiffness * 8 * (offset - Jounce) : 0)
			- damping / (1 + damping * dt * give) * speed.Dot( ground.Normal );
		var load = MathF.Min( MathF.Max( push, 0 ) * dt, MathF.Max( Bounce - speed.Dot( ground.Normal ), 0 ) / (give * Axles.Count) );
		body.ApplyImpulseAt( point, ground.Normal * load );

		var ahead = WorldRotation * Rotation.FromYaw( wheel < 2 && Axles.Count > 1 ? Steering : 0 ).Forward;
		ahead = (ahead - ground.Normal * ahead.Dot( ground.Normal )).Normal;
		var across = ground.Normal.Cross( ahead );
		// All wheels together stop the trailer, and as they push it at the bottom, it rocks as well. So each does its share of what that
		// takes.
		var held = -speed.Dot( across ) * 0.7f / (Give( body, point, across ) * Count);
		var rolled = -speed.Dot( ahead ) * 0.7f / (Give( body, point, ahead ) * Count);
		if ( isTowed ) rolled = rolled.Clamp( -load * Rolling, load * Rolling );
		var hold = across * held + ahead * rolled;
		body.ApplyImpulseAt( point, hold.ClampLength( load * Grip ) );
	}

	/// <summary>Has a leg of a gun stand on the ground. It is dug in, so it doesn't give as a wheel does, and nothing slides it.</summary>
	/// <param name="body">The gun's body.</param>
	/// <param name="leg">Number of the leg.</param>
	/// <param name="carried">Mass that the leg carries, in kilograms.</param>
	/// <param name="dt">Length of the tick in seconds.</param>
	void PushLeg( PhysicsBody body, int leg, float carried, float dt )
	{
		// How far above the foot the ground is looked for and how far below it, in inches.
		const float Above = 12, Below = 0.5f;
		// The fastest that a leg comes out of the ground that it is in, in inches per second. Any faster, and it would throw the gun.
		const float Climb = 20;
		var up = WorldRotation.Up;
		var foot = Place( Feet[leg] );
		var hit = Scene.Trace.Ray( foot + up * Above, foot - up * Below )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( SandboxVehicle.NoGround ).Run();
		if ( !hit.Hit || hit.StartedSolid ) return;
		var speed = body.GetVelocityAtPoint( hit.HitPosition );
		var wanted = MathF.Min( (Above - hit.Distance) * 0.15f / dt, Climb );
		// A foot above the ground may come down as far as that is.
		if ( hit.Distance > Above ) wanted = (Above - hit.Distance) / dt;
		var push = (wanted - speed.Dot( hit.Normal )) / (Give( body, hit.HitPosition, hit.Normal ) * Feet.Count);
		body.ApplyImpulseAt( hit.HitPosition, hit.Normal * MathF.Max( push, 0 ) );

		speed = body.GetVelocityAtPoint( hit.HitPosition );
		var slide = speed - hit.Normal * speed.Dot( hit.Normal );
		if ( slide.Length <= 0.01f ) return;
		var hold = -slide * 0.7f / (Give( body, hit.HitPosition, slide.Normal ) * (Count + Feet.Count));
		body.ApplyImpulseAt( hit.HitPosition, hold.ClampLength( carried * Gravity * dt * 3 ) );
	}

	/// <summary>Has a drawbar that swings pull and push the trailer and the vehicle along itself, to keep them at its length.</summary>
	void Pull( PhysicsBody body, VehicleCrew crew )
	{
		if ( Tower.GetComponent<Rigidbody>() is not { PhysicsBody: { } other } ) return;
		var (from, to) = (Place( Drawbar.LocalPosition ), HitchOf( crew, this ));
		var along = (to - from).Normal;
		// How much longer than the drawbar the way between its ends is.
		var wrong = from.Distance( to ) - (Eye - Drawbar.LocalPosition).Length;
		var parting = (other.GetVelocityAtPoint( to ) - body.GetVelocityAtPoint( from )).Dot( along );
		var give = Give( body, from, along ) + Give( other, to, along );
		var impulse = along * ((parting + (wrong * 0.2f / Time.Delta).Clamp( -120, 120 )) / give);
		body.ApplyImpulseAt( from, impulse );
		other.ApplyImpulseAt( to, -impulse );
	}

	/// <summary>How much faster a point of a body gets in a direction from a push of one there in that direction.</summary>
	static float Give( PhysicsBody body, Vector3 point, Vector3 direction )
	{
		var axes = body.Rotation * body.InertiaRotation;
		var torque = axes.Inverse * (point - body.MassCenter).Cross( direction );
		var inertia = body.Inertia;
		return 1 / body.Mass + torque.x * torque.x / inertia.x + torque.y * torque.y / inertia.y + torque.z * torque.z / inertia.z;
	}

	/// <summary>Rotation on the trailer from the hinge of its drawbar to the vehicle that tows it.</summary>
	Rotation TowardHitch( VehicleCrew crew ) =>
		Rotation.LookAt( WorldRotation.Inverse * (HitchOf( crew, this ) - Place( Drawbar.LocalPosition )) );

	/// <summary>
	/// Degrees to the left that the front wheels are turned. Without a drawbar that swings, they turn with the vehicle, but by less than it
	/// does, as they are nearer to the trailer's middle.
	/// </summary>
	float Steering
	{
		get
		{
			if ( !Tower.IsValid() || Tower.GetComponent<VehicleCrew>() is not { } crew ) return 0;
			if ( Drawbar.IsValid() ) return TowardHitch( crew ).Yaw().Clamp( -MostSteer, MostSteer );
			if ( Axles.Count < 2 ) return 0;
			var turned = MathX.DeltaDegrees( WorldRotation.Yaw(), crew.WorldRotation.Yaw() );
			return (turned * (Axles[0].x - Axles[^1].x) / (Eye.x - Axles[^1].x)).Clamp( -MostSteer / 2, MostSteer / 2 );
		}
	}

	/// <summary>Finds the ground under a wheel, and moves the wheel up or down to it.</summary>
	/// <returns>The ground, or null if the wheel is in the air.</returns>
	SceneTraceResult? FindGround( int wheel )
	{
		var up = WorldRotation.Up;
		var hub = Place( Hub( wheel ) );
		_offsets[wheel] = -Sag;
		SceneTraceResult From( float above ) => Scene.Trace.Cylinder( Width, Radius, hub + up * above, hub - up * Sag )
			.Rotated( Rotation.LookAt( WorldRotation.Forward, WorldRotation.Left ) )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( SandboxVehicle.NoGround ).Run();
		var from = Jounce + 4;
		var hit = From( from );
		// The trailer landed so hard that the wheel is in the ground, so it is looked for from higher up.
		if ( hit.StartedSolid ) hit = From( from = Radius + Jounce );
		if ( !hit.Hit || hit.StartedSolid || hit.Normal.Dot( up ) < 0.4f ) return null;
		_offsets[wheel] = MathF.Min( from - hit.Distance, Jounce + 4 );
		return hit;
	}

	/// <summary>Turns the drawn wheels as far as the trailer has gone, folds the legs, and points the drawbar at the vehicle.</summary>
	internal void Pose()
	{
		if ( Application.IsHeadless || !Body.IsValid() || _drawn.Length != Count ) return;
		PoseWheels();
		PoseLegs();
		if ( !Drawbar.IsValid() ) return;
		var rest = Rotation.LookAt( Eye - Drawbar.LocalPosition );
		Drawbar.LocalRotation = Tower.IsValid() && Tower.GetComponent<VehicleCrew>() is { } crew
			? TowardHitch( crew ) * rest.Inverse : Rotation.Identity;
	}

	/// <summary>Moves the bones of the wheels.</summary>
	void PoseWheels()
	{
		var gone = _last is { } last ? WorldPosition - last : Vector3.Zero;
		_last = WorldPosition;
		var steering = Steering;
		// If the trailer has gone this far at once, something has put it somewhere else.
		var rolled = gone.Length > 200 ? 0 : (gone.Dot( WorldRotation.Forward ) / Radius).RadianToDegree();
		for ( var i = 0; i < Count && i < Bones.Count; i++ )
		{
			_drawn[i] += (_offsets[i] - _drawn[i]) * (1 - MathF.Exp( -30 * Time.Delta ));
			_turned[i] = (_turned[i] + rolled) % 360;
			if ( Body.GetBoneObject( Bones[i] ) is { IsValid: true } bone ) bone.LocalPosition = Hub( i ) + Vector3.Up * _drawn[i];
			if ( Body.GetBoneObject( Bones[i] + "_spin" ) is { IsValid: true } spin )
			{
				var turn = Rotation.FromYaw( i < 2 && Axles.Count > 1 ? steering : 0 );
				spin.WorldRotation = WorldRotation * turn * Rotation.FromPitch( _turned[i] );
			}
		}
	}

	/// <summary>Moves the bones of the legs.</summary>
	void PoseLegs()
	{
		var wanted = Tower.IsValid() ? 1f : 0;
		_folded = (_folded ?? wanted).Approach( wanted, Time.Delta / FoldTime );
		if ( _legs.Length != Legs.Count ) _legs = [.. Legs.Select( leg => leg.LocalPosition )];
		for ( var i = 0; i < Legs.Count && i < Folds.Count; i++ )
		{
			Legs[i].LocalRotation = Rotation.FromAxis( new( Folds[i].x, Folds[i].y, Folds[i].z ), Folds[i].w * _folded.Value );
			Legs[i].LocalPosition = _legs[i] + Vector3.Up * (i < Raises.Count ? Raises[i] : 0) * _folded.Value;
		}
	}

	protected override void OnEnabled()
	{
		foreach ( var bone in Legs.Append( Drawbar ).Where( bone => bone.IsValid() ) ) bone.Flags |= GameObjectFlags.ProceduralBone;
	}
}

/// <summary>Turns the wheels of trailers before the engine puts their models together.</summary>
public sealed class VehicleTrailers : GameObjectSystem<VehicleTrailers>
{
	public VehicleTrailers( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -900, Pose, nameof( VehicleTrailers ) );

	void Pose()
	{
		foreach ( var trailer in Scene.GetAll<VehicleTrailer>() ) trailer.Pose();
	}
}
