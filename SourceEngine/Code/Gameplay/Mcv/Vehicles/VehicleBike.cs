using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Rides a vehicle with two wheels in a line on the Sandbox game's vehicle, which has four, as that game's port of FUEL does with
/// motorcycles. The four-wheeled vehicle touches the ground at two points for each wheel of the bike, a little apart, which hold the bike
/// up and grip. While anybody is aboard, the rider keeps the bike's body upright, and what can be seen of it leans into turns as far as a
/// real one would have to. Nobody holds up a bike that is left, so it falls over, and a crash or a blast knocks it over with whoever is on
/// it. This component also turns what the Sandbox game doesn't: the wheels, which hang from the fork and the frame, and the pedals, with
/// the rider's feet on them.
/// </summary>
[Title( "Vehicle Bike" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleBike : Component
{
	/// <summary>The component of the Sandbox game that drives the bike.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>Who sits where on the bike.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>The bike's model, whose bones are moved.</summary>
	[Property] public SkinnedModelRenderer Body { get; set; }
	/// <summary>Direction of the axis that the fork turns about, going up.</summary>
	[Property] public Vector3 HeadAxis { get; set; } = Vector3.Up;
	/// <summary>Height of the center of mass above the ground with nobody aboard, in inches.</summary>
	[Property] public float Height { get; set; } = 20;
	/// <summary>The most that the bike leans in a turn, in degrees.</summary>
	[Property] public float MaxLean { get; set; } = 40;
	/// <summary>How far the bike leans onto the rider's foot when it stands, in degrees.</summary>
	[Property] public float RestLean { get; set; } = 5;
	/// <summary>Distance between the centers of the wheels, in inches.</summary>
	[Property] public float Wheelbase { get; set; }
	/// <summary>The sideways pull that the tires hold in a turn, as a share of gravity.</summary>
	[Property] public float Cornering { get; set; } = 0.45f;

	/// <summary>
	/// Mass that the bike's body has in the Sandbox game's vehicle with nobody aboard, in kilograms. The wheels aren't part of it.
	/// </summary>
	[Property] public float Mass { get; set; }
	/// <summary>Center of this mass on the bike.</summary>
	[Property] public Vector3 MassCenter { get; set; }
	/// <summary>Mass that each rider adds, in kilograms.</summary>
	[Property] public float RiderMass { get; set; } = 75;

	/// <summary>Whether the rider turns the pedals to drive the bike.</summary>
	[Property] public bool IsPedalled { get; set; }
	/// <summary>How many times the cranks go around for each turn of the rear wheel.</summary>
	[Property] public float CrankRatio { get; set; } = 1;
	/// <summary>
	/// Power that the rider's legs add to the engine of a moped, in watts. Its pedals and its engine turn the same wheel, so both can at
	/// once, and a rider helps a small engine along that way as it pulls away and uphill.
	/// </summary>
	[Property] public float PedalPower { get; set; }
	/// <summary>Radius of the wheels in inches. The speed of the pedals depends on it.</summary>
	[Property] public float WheelRadius { get; set; } = 15;
	/// <summary>Whether the rider is helping the engine along with the pedals.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsPedalling { get; private set; }
	/// <summary>Degrees that the cranks are turned forward from where the game's model has them while nobody pedals.</summary>
	[Property] public float CrankTurn { get; set; }
	/// <summary>Center of the pedal cranks on the bike.</summary>
	[Property] public Vector3 Crank { get; set; }
	/// <summary>Centers of the pedals in the game's model, the left one first.</summary>
	[Property] public List<Vector3> Pedals { get; set; } = [];
	/// <summary>Where the rider's left ankle is: on the pedal, or on a floor or a peg that doesn't move.</summary>
	[Property] public GameObject LeftFoot { get; set; }
	/// <summary>Where the rider's right ankle is: on the pedal, or on a floor or a peg that doesn't move.</summary>
	[Property] public GameObject RightFoot { get; set; }
	/// <summary>Where the left ankle goes when the rider puts a foot on the ground.</summary>
	[Property] public Vector3 FootDown { get; set; }

	/// <summary>Whether the bike has been knocked over. Nobody holds it up then until somebody gets on again.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsDown { get; set; }
	/// <summary>The lean that can be seen, in degrees, positive to the right.</summary>
	public float Lean { get; private set; }

	/// <summary>Gravity in inches per second squared, and one mile per hour in inches per second.</summary>
	const float Gravity = 386.1f, Mph = 17.6f;
	/// <summary>
	/// The share of the bike's roll that the rider takes away in a second, and the fastest that they lift up a bike that lies, in radians
	/// per second.
	/// </summary>
	const float UprightRate = 10, LiftRate = 1.6f;
	/// <summary>
	/// The share of the way to the lean of a turn that the bike goes in a second, and the fastest that its lean changes, in degrees per
	/// second.
	/// </summary>
	const float LeanRate = 6, LeanSpeed = 80;
	/// <summary>
	/// What throws the rider off: a sideways speed that changes by this much at once, in inches per second, or a blast of this much damage.
	/// </summary>
	const float Throw = 12 * Mph, BlastThrow = 10;
	/// <summary>The most roll that the rider can hold, and the roll of a bike that lies on the ground, in degrees.</summary>
	const float MostRoll = 55, Lying = 70;
	/// <summary>How long the bike lies before somebody can lift it up again, in seconds.</summary>
	const float DownTime = 1.5f;
	/// <summary>The push at the wheel of a rider who stands on the pedals, in newtons.</summary>
	const float HardestPedalling = 110;
	/// <summary>
	/// Turns of the cranks per minute from which the rider's legs begin to be too slow for the pedals, and at which they are too slow.
	/// </summary>
	const float EasyCadence = 80, MostCadence = 110;
	const float InchesPerMeter = 39.37f;
	/// <summary>Speed below which the rider has a foot on the ground, in miles per hour.</summary>
	const float Standing = 2;

	/// <summary>Which seats were taken when the masses were last set, as one bit for each seat. -1 before the first time.</summary>
	int _riders = -1;
	/// <summary>Speed that the steering was last set for, in miles per hour.</summary>
	float _steeringSpeed;
	/// <summary>Velocity in the last tick.</summary>
	Vector3 _velocity;
	TimeSince _sinceDown;
	/// <summary>Side that the bike falls to: 1 for the right, and -1 for the left.</summary>
	int _fallSide = -1;
	/// <summary>Whether the rider has got the bike upright since they got on.</summary>
	bool _isUp;

	/// <summary>All that leans with the bike, and where it is while the bike is upright.</summary>
	List<(GameObject Child, Vector3 Position, Rotation Rotation)> _leaners;
	Rotation _lastRotation;
	Vector3 _lastPosition;
	bool _haveLast;
	/// <summary>How far the front and the rear wheel have turned, in degrees.</summary>
	readonly float[] _spin = new float[2];
	/// <summary>How far the front and the rear wheel are up, in inches.</summary>
	readonly float[] _travel = new float[2];
	/// <summary>How far the pedals have turned the cranks, in degrees.</summary>
	float _crank;
	/// <summary>How far the left foot is on its way to the ground, from 0 to 1.</summary>
	float _footDown;
	/// <summary>Where the feet rest on a bike without pedals.</summary>
	(Vector3 Left, Vector3 Right)? _feet;

	bool IsAboard => Crew.IsValid() && Crew.IsAnybodyAboard;

	protected override void OnStart()
	{
		if ( GetComponent<Prop>() is not { } prop ) return;
		// A blast that hurts the bike throws off whoever is on it.
		prop.OnPropTakeDamage += hit =>
		{
			if ( Networking.IsHost && hit.Tags.Has( DamageTags.Explosion ) && hit.Damage >= BlastThrow ) KnockDown( hit.Position );
		};
	}

	/// <summary>The bike's roll in degrees, positive to the right.</summary>
	float Roll => -MathF.Asin( Vector3.Cross( WorldRotation.Up, Vector3.Up ).Dot( WorldRotation.Forward ).Clamp( -1, 1 ) ).RadianToDegree();

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body ) return;
		Carry();
		LimitSteering( body );
		var velocity = body.Velocity;
		var jolt = (velocity - _velocity).WithZ( 0 );
		_velocity = velocity;

		var aboard = IsAboard;
		// Whoever gets on picks the bike up. Only then can they lose it again.
		if ( IsDown && aboard && _sinceDown > DownTime ) IsDown = false;
		var roll = MathF.Abs( Roll );
		_isUp = aboard && !IsDown && (_isUp || roll < MostRoll / 2);
		if ( _isUp && (jolt.Length > Throw || roll > MostRoll) )
		{
			// The bike goes over away from what pushed it.
			KnockDown( WorldPosition - (jolt.Length > Throw ? jolt : WorldRotation.Right * Roll) );
			return;
		}
		IsPedalling = aboard && !IsDown && PedalPower > 0
			&& Vehicle.Read<bool>( "ThrottleDown" ) && !Vehicle.Read<bool>( "Reversing" ) && Pedal( body );
		if ( aboard && !IsDown ) Hold( body );
		else if ( !aboard ) Fall( body );
	}

	/// <summary>Takes the bike's roll away, as its rider does, and lifts it up again if it lies on the ground.</summary>
	void Hold( Rigidbody body )
	{
		var forward = WorldRotation.Forward;
		var fix = Vector3.Cross( WorldRotation.Up, Vector3.Up ).Dot( forward );
		if ( WorldRotation.Up.z < 0 ) fix = MathF.Sign( fix ) is 0 ? 1 : MathF.Sign( fix );
		var spin = body.AngularVelocity;
		// While it is ridden, the bike stays nearly upright, though in a turn the tires pull its bottom out from under its weight. One that
		// lies on the ground comes up slowly.
		var rate = fix * UprightRate;
		if ( MathF.Abs( Roll ) > MostRoll / 2 ) rate = rate.Clamp( -LiftRate, LiftRate );
		body.AngularVelocity = spin + forward * (rate - spin.Dot( forward ));
	}

	/// <summary>
	/// Pushes the bike along as hard as its rider can at this speed. The pedals of a moped are geared to pull away, so above some 15 miles
	/// per hour nobody's legs keep up with them.
	/// </summary>
	/// <returns>Whether the rider can push at this speed, with the rear wheel on the ground.</returns>
	bool Pedal( Rigidbody body )
	{
		var speed = MathF.Max( body.Velocity.Dot( WorldRotation.Forward ) / InchesPerMeter, 0 );
		var cadence = speed * InchesPerMeter / (WheelRadius * MathF.Tau) * 60 * CrankRatio;
		if ( cadence >= MostCadence ) return false;
		var hub = WorldTransform.PointToWorld( new Vector3( -Wheelbase / 2, 0, WheelRadius ) );
		var isOnGround = Scene.Trace.Ray( hub, hub - WorldRotation.Up * (WheelRadius + 5) )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "playerclip" ).Run().Hit;
		if ( !isOnGround ) return false;
		var force = MathF.Min( HardestPedalling, PedalPower / MathF.Max( speed, 0.1f ) ) * cadence.Remap( EasyCadence, MostCadence, 1, 0 );
		body.ApplyForce( WorldRotation.Forward * (force * InchesPerMeter) );
		return true;
	}

	/// <summary>
	/// With nobody to hold the bike, it goes over to the side that it leans to, as something balanced on two wheels in a line does. The
	/// Sandbox game's vehicle would hold it up, as it touches the ground a little to either side.
	/// </summary>
	void Fall( Rigidbody body )
	{
		if ( WorldRotation.Up.z < MathF.Cos( Lying.DegreeToRadian() ) ) return;
		var roll = Roll;
		if ( MathF.Abs( roll ) > 0.5f ) _fallSide = MathF.Sign( roll );
		if ( body.PhysicsBody is { Sleeping: true } physics ) physics.Sleeping = false;
		var pull = Gravity / MathF.Max( Height, 1 ) * MathF.Sin( (MathF.Abs( roll ) + 4).DegreeToRadian() );
		body.AngularVelocity += WorldRotation.Forward * (_fallSide * pull * Time.Delta);
	}

	/// <summary>Throws everybody off the bike, and has it fall over away from the point that it was hit from.</summary>
	void KnockDown( Vector3 from )
	{
		if ( IsDown ) return;
		IsDown = true;
		_sinceDown = 0;
		_fallSide = (from - WorldPosition).Dot( WorldRotation.Right ) > 0 ? -1 : 1;
		if ( !Crew.IsValid() ) return;
		foreach ( var seat in Crew.Seats )
		{
			if ( seat.GetOccupant() is { IsValid: true } player ) seat.Eject( player );
			else if ( seat.GetOccupant<BaseNpc>() is { IsValid: true } soldier ) soldier.ExitSeat();
		}
	}

	/// <summary>
	/// A rider turns the bars no further than the tires hold at the bike's speed. The Sandbox game's vehicle steers all the way at its slow
	/// speed, the least at its fast speed, and in a straight line between the two. That line is above what a bike's tires hold, so the bike
	/// would slide around. This moves the fast end of the line to the speed that the bike has.
	/// </summary>
	void LimitSteering( Rigidbody body )
	{
		if ( Wheelbase <= 0 || !Vehicle.IsValid() ) return;
		if ( Game.TypeLibrary.GetPropertyValue( Vehicle, "Steering" ) is not { } steering ) return;
		if ( Game.TypeLibrary.GetPropertyValue( steering, "SpeedSlow" ) is not float slow ) return;
		if ( Game.TypeLibrary.GetPropertyValue( steering, "DegreesSlow" ) is not float most ) return;
		var speed = MathF.Max( MathF.Abs( body.Velocity.Dot( WorldRotation.Forward ) ) / Mph, slow + 0.5f );
		if ( MathF.Abs( speed - _steeringSpeed ) < 0.25f ) return;
		_steeringSpeed = speed;
		var inches = speed * Mph;
		var degrees = MathF.Min( MathF.Atan( Wheelbase * Cornering * Gravity / (inches * inches) ).RadianToDegree(), most );
		Game.TypeLibrary.SetProperty( steering, "SpeedFast", speed );
		Game.TypeLibrary.SetProperty( steering, "DegreesFast", degrees );
		Game.TypeLibrary.SetProperty( steering, "DegreesBoost", degrees );
	}

	/// <summary>
	/// Adds the mass of the riders, who weigh as much as the bike or more, to the Sandbox game's vehicle, and has it set itself up again.
	/// </summary>
	void Carry()
	{
		if ( !Vehicle.IsValid() || !Crew.IsValid() || Mass <= 0 ) return;
		var seats = Crew.Seats.Where( seat => seat.IsOccupied ).ToArray();
		var riders = Crew.Seats.Select( ( seat, i ) => seat.IsOccupied ? 1 << i : 0 ).Sum();
		if ( riders == _riders ) return;
		_riders = riders;
		var tuning = Game.TypeLibrary.GetPropertyValue( Vehicle, "Body" );
		if ( tuning is null ) return;
		var mass = Mass + seats.Length * RiderMass;
		// Somebody's center of mass is a little above their hips. But the bike's body stays upright, so with their mass that high, the pull
		// of the tires in a turn would roll it over, where a real bike leans into the turn. What can be seen of the bike leans instead, and
		// the center of mass is no higher than the bike's own.
		var center = seats.Aggregate( MassCenter * Mass, ( sum, seat ) => sum + (seat.Hips + Vector3.Up * 8) * RiderMass ) / mass;
		center.z = MathF.Min( center.z, MassCenter.z );
		Game.TypeLibrary.SetProperty( tuning, "MassOverride", mass );
		Game.TypeLibrary.SetProperty( tuning, "MassCenterOverride", center );
		// The vehicle reads all of its settings again when one of those that players can change is set.
		if ( Game.TypeLibrary.GetPropertyValue( Vehicle, "TopSpeed" ) is float top )
			Game.TypeLibrary.SetProperty( Vehicle, "TopSpeed", top );
	}

	/// <summary>
	/// Moves the bones and leans the bike. It is called after the Sandbox game's vehicle has put its bones where they rest, and before it
	/// poses the rider, who then reaches for where the grips and pedals are.
	/// </summary>
	internal void Pose()
	{
		var dt = Time.Delta;
		if ( dt <= 0 || !Body.IsValid() || Body.Model is not { IsError: false } model ) return;
		_leaners ??= [.. GameObject.Children.Select( child => (child, child.LocalPosition, child.LocalRotation) )];
		PoseWheels( model, dt );
		PoseCranks( model, dt );
		UpdateLean( dt );
		PoseFeet();

		// The bike leans about the line on the ground through its middle.
		var lean = Rotation.FromAxis( Vector3.Forward, Lean );
		foreach ( var (child, position, rotation) in _leaners )
		{
			if ( !child.IsValid() ) continue;
			child.LocalPosition = lean * position;
			child.LocalRotation = lean * rotation;
		}
	}

	/// <summary>
	/// Has the lean follow the turn, and the left foot go to the ground when the bike stands. How fast the bike turns and goes comes from
	/// how it has moved since the last frame, so that everybody sees the same.
	/// </summary>
	void UpdateLean( float dt )
	{
		var target = 0f;
		var speed = 0f;
		if ( _haveLast )
		{
			var turn = (WorldRotation * _lastRotation.Inverse).Angles().yaw.DegreeToRadian() / dt;
			speed = (WorldPosition - _lastPosition).Dot( WorldRotation.Forward ) / dt;
			// Turning to the left leans it to the left, which is negative here.
			target = -MathF.Atan2( turn * speed, Gravity ).RadianToDegree();
		}
		(_lastRotation, _lastPosition, _haveLast) = (WorldRotation, WorldPosition, true);
		var ridden = IsAboard && !IsDown;
		var standing = ridden && MathF.Abs( speed ) < Standing * Mph;
		_footDown = _footDown.Approach( standing ? 1 : 0, dt * 3 );
		target = ridden ? target.Clamp( -MaxLean, MaxLean ) - RestLean * _footDown : 0;
		var step = (target - Lean) * MathF.Min( 1, LeanRate * dt );
		Lean += step.Clamp( -LeanSpeed * dt, LeanSpeed * dt );
	}

	GameObject Bone( Model model, string name ) =>
		model.Bones.HasBone( name ) ? Body.GetBoneObject( model.Bones.GetBone( name ).Index ) : null;

	/// <summary>Where a bone rests on the bone that it hangs from. The model has it from the root.</summary>
	static Transform Rest( Model model, string name )
	{
		var bone = model.Bones.GetBone( name );
		return bone.Parent is { } parent ? parent.LocalTransform.ToLocal( bone.LocalTransform ) : bone.LocalTransform;
	}

	/// <summary>
	/// Rolls both wheels as fast as the Sandbox game's, and moves them up and down with those. The front wheel moves along the fork.
	/// </summary>
	void PoseWheels( Model model, float dt )
	{
		var spins = Vehicle.Read<Vector4>( "WheelAngularVelocity" );
		var travels = Vehicle.Read<Vector4>( "SuspensionTravel" );
		var fork = HeadAxis.Normal;
		// The last number is that of the Sandbox game's wheel that this one goes by.
		foreach ( var (i, name, contact) in new[] { (0, BikeShape.FrontWheel, 0), (1, BikeShape.RearWheel, 2) } )
		{
			if ( Bone( model, name ) is not { IsValid: true } wheel ) continue;
			_spin[i] = (_spin[i] + spins[contact].RadianToDegree() * dt) % 360;
			_travel[i] += (travels[contact] - _travel[i]) * (1 - MathF.Exp( -30 * dt ));
			var rest = Rest( model, name );
			wheel.Flags |= GameObjectFlags.ProceduralBone;
			wheel.LocalPosition = rest.Position + (i == 0 ? -fork / MathF.Max( fork.z, 0.5f ) : Vector3.Down) * _travel[i];
			wheel.LocalRotation = rest.Rotation * Rotation.FromAxis( Vector3.Left, _spin[i] );
		}
	}

	/// <summary>
	/// Turns the cranks with the rear wheel while the rider pedals. They stand still while the bike rolls on. The pedals stay level.
	/// </summary>
	void PoseCranks( Model model, float dt )
	{
		if ( IsPedalling || IsPedalled && Vehicle.Read<bool>( "ThrottleDown" ) && !Vehicle.Read<bool>( "Reversing" ) )
			_crank = (_crank + Vehicle.Read<Vector4>( "WheelAngularVelocity" ).z.RadianToDegree() * CrankRatio * dt) % 360;
		if ( Bone( model, BikeShape.CrankBone ) is not { IsValid: true } crank ) return;
		var turn = Rotation.FromAxis( Vector3.Left, CrankTurn + _crank );
		crank.Flags |= GameObjectFlags.ProceduralBone;
		crank.LocalRotation = turn;
		for ( var side = 0; side < 2; side++ )
		{
			if ( Bone( model, BikeShape.PedalBone( side ) ) is not { IsValid: true } pedal ) continue;
			pedal.Flags |= GameObjectFlags.ProceduralBone;
			pedal.LocalRotation = turn.Inverse;
		}
	}

	/// <summary>
	/// Moves the feet around with the pedals, or keeps them on the floor of the bike. The left foot goes to the ground when the bike
	/// stands.
	/// </summary>
	void PoseFeet()
	{
		if ( !LeftFoot.IsValid() || !RightFoot.IsValid() ) return;
		_feet ??= (LeftFoot.LocalPosition, RightFoot.LocalPosition);
		var turn = Rotation.FromAxis( Vector3.Left, CrankTurn + _crank );
		Vector3 OnBike( int side )
		{
			if ( Pedals.Count < 2 ) return side == 0 ? _feet.Value.Left : _feet.Value.Right;
			return Crank + turn * (Pedals[side] - Crank) + Vector3.Up * 3;
		}
		RightFoot.LocalPosition = OnBike( 1 );
		var down = _footDown * _footDown * (3 - 2 * _footDown);
		LeftFoot.LocalPosition = Vector3.Lerp( OnBike( 0 ), FootDown, down ) + Vector3.Up * (MathF.Sin( down * MathF.PI ) * 4);
	}
}

/// <summary>
/// Leans the bikes and turns their wheels and pedals at the start of the stage in which bones are posed: after the Sandbox game's vehicles
/// have put their bones where they rest, and before they pose their riders.
/// </summary>
public sealed class VehicleBikePoses : GameObjectSystem<VehicleBikePoses>
{
	public VehicleBikePoses( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -1100, Pose, nameof( VehicleBikePoses ) );

	void Pose()
	{
		foreach ( var bike in Scene.GetAll<VehicleBike>() ) bike.Pose();
	}
}
