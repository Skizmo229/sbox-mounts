using System;
using Sandbox.Movement;

namespace Source1.Mcv;

/// <summary>
/// Something on wheels that a vehicle tows. Whoever looks at its drawbar and presses use hitches it to the vehicle that is backed up to it, or lets it go. Its wheels
/// roll by themselves, and are braked while it stands alone. One with a drawbar that swings steers its front wheels with that, as a cart does.
/// </summary>
[Title( "Vehicle Trailer" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleTrailer : Component, Component.IPressable
{
	/// <summary>The middles of its left wheels, the first ones ahead. The right ones mirror them.</summary>
	[Property] public List<Vector3> Axles { get; set; } = [];
	/// <summary>The bones of those wheels, the left and the right one of each axle in turn.</summary>
	[Property] public List<string> Bones { get; set; } = [];
	[Property] public float Radius { get; set; }
	[Property] public float Width { get; set; }
	/// <summary>The ring at the end of its drawbar, or the pin under the front of a semi-trailer.</summary>
	[Property] public Vector3 Eye { get; set; }
	[Property] public bool IsSemi { get; set; }
	/// <summary>Where its weight is. The engine's prop puts that back to the middle of what is solid of it.</summary>
	[Property] public Vector3 MassCenter { get; set; }
	/// <summary>How high it is towed by that.</summary>
	[Property] public float TowHeight { get; set; }
	/// <summary>The legs of a gun, how each folds while it is towed, as an axis and degrees, and how far it goes up. They take so many seconds.</summary>
	[Property] public List<GameObject> Legs { get; set; } = [];
	[Property] public List<Vector4> Folds { get; set; } = [];
	[Property] public List<float> Raises { get; set; } = [];
	[Property] public float FoldTime { get; set; } = 1.5f;
	/// <summary>Where the legs stand on the ground while they are out.</summary>
	[Property] public List<Vector3> Feet { get; set; } = [];
	/// <summary>For a drawbar that swings: where it does so, and its own model.</summary>
	[Property] public GameObject Drawbar { get; set; }
	[Property] public SkinnedModelRenderer Body { get; set; }
	[Property] public string Title { get; set; }

	/// <summary>The vehicle that tows it.</summary>
	[Sync( SyncFlags.FromHost )] public GameObject Tower { get; private set; }

	/// <summary>How near to each other the two have to be, and somebody to the drawbar, in inches.</summary>
	const float Reach = 90, Near = 130, Beside = 34;
	/// <summary>How far its springs give under it, and how much further a wheel goes up, in inches.</summary>
	const float Sag = 2, Jounce = 5;
	const float Grip = 0.8f, Rolling = 0.015f, Gravity = 386.1f, MostSteer = 65;
	static readonly string[] NoGround = ["player", "npc", "trigger", "projectile", "playerclip"];

	GameObject _joint, _anchor, _parting;
	float[] _offsets = [], _drawn = [], _turned = [];
	Vector3? _last;
	float? _folded;
	Vector3[] _legs = [];
	/// <summary>Where it has stood for so long.</summary>
	Transform _rest;
	TimeSince _sinceMoved;
	bool _isParked;

	Vector3 Place( Vector3 local ) => WorldTransform.PointToWorld( local );
	float SideOf( int wheel ) => wheel % 2 == 0 ? 1 : -1;
	Vector3 Hub( int wheel ) => Axles[wheel / 2].WithY( Axles[wheel / 2].y * SideOf( wheel ) );
	int Count => Axles.Count * 2;

	/// <summary>Where a vehicle takes it: at the back of it, as high as the ring is, or on the plate of a tractor.</summary>
	static Vector3 HitchOf( VehicleCrew crew, VehicleTrailer trailer ) =>
		crew.WorldTransform.PointToWorld( trailer.IsSemi ? crew.FifthWheel ?? Vector3.Zero : crew.Hitch.WithZ( trailer.Drawbar.IsValid() ? 22 : trailer.TowHeight ) );

	VehicleCrew FindTower() => Scene.GetAll<VehicleCrew>().Where( crew => crew.GameObject != GameObject && crew.CanTow && (!IsSemi || crew.FifthWheel is not null)
		&& !Scene.GetAll<VehicleTrailer>().Any( other => other.Tower == crew.GameObject ) && (HitchOf( crew, this ) - Place( Eye )).WithZ( 0 ).Length < Reach )
		.OrderBy( crew => HitchOf( crew, this ).Distance( Place( Eye ) ) ).FirstOrDefault();

	// What somebody next to it can do.

	/// <summary>Whether somebody looks at its drawbar from next to that.</summary>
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
		return FindTower() is { } crew ? new( $"Hitch to {crew.GetComponent<VehicleDisplay>()?.Name ?? "the vehicle"}", "link", Title ) : new( "Back a vehicle up to this", "link", Title );
	}

	bool IPressable.Press( IPressable.Event e )
	{
		if ( !IsAtEye( e ) ) return false;
		Switch( e.Source as PlayerController );
		return true;
	}

	[Rpc.Host]
	void Switch( PlayerController player )
	{
		if ( !player.IsValid() || (player.Network.Owner ?? Connection.Host) != Rpc.Caller || player.WorldPosition.Distance( Place( Eye ) ) > Near * 2 ) return;
		if ( Tower.IsValid() ) Unhitch();
		else if ( FindTower() is { } crew ) Hitch( crew );
	}

	/// <summary>On the host.</summary>
	internal void Hitch( VehicleCrew crew )
	{
		if ( GetComponent<Rigidbody>() is not { } body ) return;
		Let();
		var at = HitchOf( crew, this );
		if ( !Drawbar.IsValid() )
		{
			// Whoever does it pulls it the last bit.
			WorldPosition += at - Place( Eye );
			Transform.ClearInterpolation();
		}
		Tower = crew.GameObject;
		_joint = new GameObject( GameObject, false, "hitch" ) { NetworkMode = NetworkMode.Never };
		if ( Drawbar.IsValid() )
		{
			// The drawbar holds the two at its own length. This only keeps them from bumping into each other.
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
			// It has some of its own, which is so much between two this heavy that they don't bend at all.
			ball.Friction = 0;
		}
		_joint.Enabled = true;
		if ( body.PhysicsBody is { } physics ) physics.Sleeping = false;
	}

	/// <summary>On the host. The two can be in each other then, so they only meet again once they are apart.</summary>
	internal void Unhitch()
	{
		var tower = Tower;
		Let();
		Tower = null;
		if ( !tower.IsValid() ) return;
		_parting = new GameObject( GameObject, false, "parting" ) { NetworkMode = NetworkMode.Never };
		_parting.AddComponent<PhysicsFilter>().Body = tower;
		_parting.Enabled = true;
		_partingFrom = tower;
	}

	GameObject _partingFrom;

	void Let()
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
		// Only the middle of a gun is solid, so by that alone it would turn over like something small. This is how hard a box as long and wide as it turns.
		var size = new Vector3( MathF.Abs( Eye.x ) * 1.2f, Axles[0].y * 2, 60 );
		body.InertiaTensor = body.Mass / 12 * new Vector3( size.y * size.y + size.z * size.z, size.x * size.x + size.z * size.z, size.x * size.x + size.y * size.y );
		body.InertiaTensorRotation = Rotation.Identity;
	}

	protected override void OnFixedUpdate()
	{
		if ( _offsets.Length != Count ) (_offsets, _drawn, _turned) = (new float[Count], new float[Count], new float[Count]);
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { PhysicsBody: { } body } ) 
		{
			for ( var i = 0; i < Count; i++ ) Feel( i );
			return;
		}
		if ( _joint is not null && !Tower.IsValid() ) Let();
		if ( _parting is not null && (!_partingFrom.IsValid() || !GameObject.GetBounds().Grow( 4 ).Overlaps( _partingFrom.GetBounds() )) ) Let();
		var isTowed = Tower.IsValid();
		if ( body.Sleeping )
		{
			_isParked = true;
			if ( !isTowed ) return;
			body.Sleeping = false;
		}
		// The engine never sees it as still, as its springs always push it, and one on two wheels and a prop shuffles about on those. Whatever wakes it up starts this over.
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
			return;
		}

		var dt = Time.Delta;
		var stands = isTowed ? 0 : Feet.Count;
		var carried = body.Mass * (IsSemi && isTowed ? 0.5f : 1) / (Count + stands);
		var stiffness = carried * Gravity / Sag;
		var damping = 2 * 0.35f * MathF.Sqrt( stiffness * carried );
		var up = WorldRotation.Up;
		for ( var i = 0; i < Count; i++ )
		{
			if ( Feel( i ) is not { } ground ) continue;
			var point = Place( Hub( i ) ) + up * (_offsets[i] - Radius);
			var speed = body.GetVelocityAtPoint( point ) - (ground.Body.IsValid() ? ground.Body.GetVelocityAtPoint( point ) : Vector3.Zero);
			var push = stiffness * (_offsets[i] + Sag) + (_offsets[i] > Jounce ? stiffness * 8 * (_offsets[i] - Jounce) : 0) - damping / (1 + damping * dt * Give( body, point, ground.Normal )) * speed.Dot( ground.Normal );
			// However hard it lands, that doesn't throw it.
			const float bounce = 60;
			var load = MathF.Min( MathF.Max( push, 0 ) * dt, MathF.Max( bounce - speed.Dot( ground.Normal ), 0 ) / (Give( body, point, ground.Normal ) * Axles.Count) );
			body.ApplyImpulseAt( point, ground.Normal * load );

			// It rolls ahead and holds on to the side.
			var ahead = WorldRotation * Rotation.FromYaw( i < 2 && Axles.Count > 1 ? Steering : 0 ).Forward;
			ahead = (ahead - ground.Normal * ahead.Dot( ground.Normal )).Normal;
			var across = ground.Normal.Cross( ahead );
			// All of them together stop it, and pushed down there it rocks as well, so each does its share of what that takes.
			var held = -speed.Dot( across ) * 0.7f / (Give( body, point, across ) * Count);
			var rolled = -speed.Dot( ahead ) * 0.7f / (Give( body, point, ahead ) * Count);
			rolled = isTowed ? rolled.Clamp( -load * Rolling, load * Rolling ) : rolled;
			var hold = across * held + ahead * rolled;
			body.ApplyImpulseAt( point, hold.ClampLength( load * Grip ) );
		}
		for ( var i = 0; i < stands; i++ )
		{
			// They are dug in, so they don't give like a wheel, and nothing slides them. One that is in the ground comes out slowly, or it would throw the gun.
			const float above = 12, give = 0.5f, climb = 20;
			var foot = Place( Feet[i] );
			var hit = Scene.Trace.Ray( foot + up * above, foot - up * give ).IgnoreGameObjectHierarchy( GameObject ).WithoutTags( NoGround ).Run();
			if ( !hit.Hit || hit.StartedSolid ) continue;
			var speed = body.GetVelocityAtPoint( hit.HitPosition );
			var wanted = MathF.Min( (above - hit.Distance) * 0.15f / dt, climb );
			// Above the ground it may come down as far as that is.
			if ( hit.Distance > above ) wanted = (above - hit.Distance) / dt;
			body.ApplyImpulseAt( hit.HitPosition, hit.Normal * MathF.Max( (wanted - speed.Dot( hit.Normal )) / (Give( body, hit.HitPosition, hit.Normal ) * stands), 0 ) );
			speed = body.GetVelocityAtPoint( hit.HitPosition );
			var slide = speed - hit.Normal * speed.Dot( hit.Normal );
			if ( slide.Length > 0.01f ) body.ApplyImpulseAt( hit.HitPosition, (-slide * 0.7f / (Give( body, hit.HitPosition, slide.Normal ) * (Count + stands))).ClampLength( carried * Gravity * dt * 3 ) );
		}
		if ( isTowed && Drawbar.IsValid() && Tower.GetComponent<VehicleCrew>() is { } crew ) Pull( body, crew );
	}

	/// <summary>The drawbar pulls and pushes along itself.</summary>
	void Pull( PhysicsBody body, VehicleCrew crew )
	{
		if ( Tower.GetComponent<Rigidbody>() is not { PhysicsBody: { } other } ) return;
		var (from, to) = (Place( Drawbar.LocalPosition ), HitchOf( crew, this ));
		var along = (to - from).Normal;
		var wrong = from.Distance( to ) - (Eye - Drawbar.LocalPosition).Length;
		var parting = (other.GetVelocityAtPoint( to ) - body.GetVelocityAtPoint( from )).Dot( along );
		var give = Give( body, from, along ) + Give( other, to, along );
		var impulse = along * ((parting + (wrong * 0.2f / Time.Delta).Clamp( -120, 120 )) / give);
		body.ApplyImpulseAt( from, impulse );
		other.ApplyImpulseAt( to, -impulse );
	}

	/// <summary>How much faster a point of a body gets from a push there of one.</summary>
	static float Give( PhysicsBody body, Vector3 point, Vector3 direction )
	{
		var axes = body.Rotation * body.InertiaRotation;
		var torque = axes.Inverse * (point - body.MassCenter).Cross( direction );
		var inertia = body.Inertia;
		return 1 / body.Mass + torque.x * torque.x / inertia.x + torque.y * torque.y / inertia.y + torque.z * torque.z / inertia.z;
	}

	/// <summary>How far its front wheels are turned, to the left. Those of one with a ring on its frame turn with the vehicle, by less than that does as they are nearer to its middle.</summary>
	float Steering
	{
		get
		{
			if ( !Tower.IsValid() || Tower.GetComponent<VehicleCrew>() is not { } crew ) return 0;
			if ( Drawbar.IsValid() ) return Rotation.LookAt( WorldRotation.Inverse * (HitchOf( crew, this ) - Place( Drawbar.LocalPosition )) ).Yaw().Clamp( -MostSteer, MostSteer );
			if ( Axles.Count < 2 ) return 0;
			var turned = MathX.DeltaDegrees( WorldRotation.Yaw(), crew.WorldRotation.Yaw() );
			return (turned * (Axles[0].x - Axles[^1].x) / (Eye.x - Axles[^1].x)).Clamp( -MostSteer / 2, MostSteer / 2 );
		}
	}

	/// <summary>What is under a wheel, which goes up and down with that.</summary>
	SceneTraceResult? Feel( int wheel )
	{
		var up = WorldRotation.Up;
		var hub = Place( Hub( wheel ) );
		_offsets[wheel] = -Sag;
		SceneTraceResult From( float above ) => Scene.Trace.Cylinder( Width, Radius, hub + up * above, hub - up * Sag ).Rotated( Rotation.LookAt( WorldRotation.Forward, WorldRotation.Left ) )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( NoGround ).Run();
		var from = Jounce + 4;
		var hit = From( from );
		// It landed so hard that it is in the ground.
		if ( hit.StartedSolid ) hit = From( from = Radius + Jounce );
		if ( !hit.Hit || hit.StartedSolid || hit.Normal.Dot( up ) < 0.4f ) return null;
		_offsets[wheel] = MathF.Min( from - hit.Distance, Jounce + 4 );
		return hit;
	}

	/// <summary>Turns the drawn wheels as far as it has gone, and points the drawbar at the vehicle.</summary>
	internal void Pose()
	{
		if ( Application.IsHeadless || !Body.IsValid() || _drawn.Length != Count ) return;
		var gone = _last is { } last ? WorldPosition - last : Vector3.Zero;
		_last = WorldPosition;
		var steering = Steering;
		var rolled = gone.Length > 200 ? 0 : (gone.Dot( WorldRotation.Forward ) / Radius).RadianToDegree();
		for ( var i = 0; i < Count && i < Bones.Count; i++ )
		{
			_drawn[i] += (_offsets[i] - _drawn[i]) * (1 - MathF.Exp( -30 * Time.Delta ));
			_turned[i] = (_turned[i] + rolled) % 360;
			if ( Body.GetBoneObject( Bones[i] ) is { IsValid: true } bone ) bone.LocalPosition = Hub( i ) + Vector3.Up * _drawn[i];
			if ( Body.GetBoneObject( Bones[i] + "_spin" ) is { IsValid: true } spin )
				spin.WorldRotation = WorldRotation * Rotation.FromYaw( i < 2 && Axles.Count > 1 ? steering : 0 ) * Rotation.FromPitch( _turned[i] );
		}
		var wanted = Tower.IsValid() ? 1f : 0;
		_folded = (_folded ?? wanted).Approach( wanted, Time.Delta / FoldTime );
		if ( _legs.Length != Legs.Count ) _legs = [.. Legs.Select( leg => leg.LocalPosition )];
		for ( var i = 0; i < Legs.Count && i < Folds.Count; i++ )
		{
			Legs[i].LocalRotation = Rotation.FromAxis( new( Folds[i].x, Folds[i].y, Folds[i].z ), Folds[i].w * _folded.Value );
			Legs[i].LocalPosition = _legs[i] + Vector3.Up * (i < Raises.Count ? Raises[i] : 0) * _folded.Value;
		}
		if ( !Drawbar.IsValid() ) return;
		var rest = Rotation.LookAt( Eye - Drawbar.LocalPosition );
		Drawbar.LocalRotation = Tower.IsValid() && Tower.GetComponent<VehicleCrew>() is { } crew
			? Rotation.LookAt( WorldRotation.Inverse * (HitchOf( crew, this ) - Place( Drawbar.LocalPosition )) ) * rest.Inverse : Rotation.Identity;
	}

	protected override void OnEnabled()
	{
		foreach ( var bone in Legs.Append( Drawbar ).Where( bone => bone.IsValid() ) ) bone.Flags |= GameObjectFlags.ProceduralBone;
	}
}

/// <summary>Turns their wheels before the engine puts the models together.</summary>
public sealed class VehicleTrailers : GameObjectSystem<VehicleTrailers>
{
	public VehicleTrailers( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -900, Pose, nameof( VehicleTrailers ) );

	void Pose()
	{
		foreach ( var trailer in Scene.GetAll<VehicleTrailer>() ) trailer.Pose();
	}
}
