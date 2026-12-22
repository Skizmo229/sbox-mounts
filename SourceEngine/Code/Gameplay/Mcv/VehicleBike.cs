using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// The frame of a vehicle with two wheels in a line. Everything is where it is on the vehicle, as in <see cref="VehicleShape"/>. The wheels are at the
/// shape's front and rear wheel, in the middle, and the Sandbox game's vehicle has two contacts on the ground for each, that far to either side.
/// </summary>
internal sealed record BikeShape
{
	/// <summary>A piece that the model has somewhere else than it should be for riding, such as a stand that is down: what lies wholly in the box turns about the axis.</summary>
	public readonly record struct Fold( BBox Box, Vector3 Pivot, Vector3 Axis, float Degrees );

	/// <summary>A point on the axis that the handlebars, fork and front wheel turn about, and which way that goes up.</summary>
	public required Vector3 Head { get; init; }
	public required Vector3 HeadAxis { get; init; }
	/// <summary>What lies wholly in one of these turns with the handlebars: the fork, its mudguard and lamp, and the bars themselves.</summary>
	public required BBox[] Fork { get; init; }
	/// <summary>Where the hands go on the handlebars, the left one first.</summary>
	public required Vector3 LeftGrip { get; init; }
	public required Vector3 RightGrip { get; init; }
	/// <summary>How far each tyre's space reaches to either side, which takes in its hub and sprocket but not the frame beside it.</summary>
	public float HalfWidth { get; init; } = 4.5f;
	/// <summary>The middle of the pedal cranks, and what turns with them. The pedals themselves stay level.</summary>
	public Vector3? Crank { get; init; }
	public BBox[] Cranks { get; init; } = [];
	/// <summary>The left pedal and the right one.</summary>
	public BBox[] Pedals { get; init; } = [];
	/// <summary>How far the cranks are turned from where the model has them, with nobody pedalling, in degrees forward.</summary>
	public float CrankTurn { get; init; }
	public Fold[] Folded { get; init; } = [];
	/// <summary>For a tyre of which only the lower part is there, as one hidden in a body: what lies wholly in one of these is made whole, so that it can turn.</summary>
	public BBox[] Halves { get; init; } = [];
	/// <summary>What its fuel does when it goes up, and how far that reaches.</summary>
	public float Blast { get; init; }
	public float BlastRadius { get; init; }

	internal const string FrontWheel = "front_wheel", RearWheel = "rear_wheel", CrankBone = "crank";

	internal static string PedalBone( int side ) => side == 0 ? "crank_pedal_l" : "crank_pedal_r";

	/// <summary>Where a pedal is in the model.</summary>
	public Vector3 Pedal( int side ) => Pedals[side].Center;

	/// <summary>The wheels, the fork and the cranks, and the four that the Sandbox game's vehicle needs, which carry nothing to see.</summary>
	public VehicleShape.Bone[] Bones( VehicleShape shape )
	{
		const string Body = VehicleShape.Body;
		var (front, rear) = (shape.FrontWheel, shape.RearWheel);
		var bones = new List<VehicleShape.Bone>
		{
			new( Body, null, Transform.Zero ), new( VehicleShape.Steering, Body, new( Head ) ),
			new( FrontWheel, VehicleShape.Steering, new( front.WithY( 0 ) ) ), new( RearWheel, Body, new( rear.WithY( 0 ) ) )
		};
		foreach ( var (name, center, steers) in new[] { ("wheel_fl", front, true), ("wheel_fr", front.WithY( -front.y ), true), ("wheel_rl", rear, false), ("wheel_rr", rear.WithY( -rear.y ), false) } )
		{
			bones.Add( new( name, Body, new( center ) ) );
			if ( steers ) bones.Add( new( $"{name}_steer", name, new( center ) ) );
			bones.Add( new( $"{name}_spin", steers ? $"{name}_steer" : name, new( center ) ) );
		}
		if ( Crank is { } crank && Pedals.Length == 2 )
		{
			bones.Add( new( CrankBone, Body, new( crank ) ) );
			for ( var side = 0; side < 2; side++ ) bones.Add( new( PedalBone( side ), CrankBone, new( Pedal( side ) ) ) );
		}
		return [.. bones];
	}

	/// <summary>The space that a tyre turns in, with its hub.</summary>
	public VehicleShape.Round Wheel( VehicleShape shape, bool isFront ) =>
		new( isFront ? FrontWheel : RearWheel, (isFront ? shape.FrontWheel : shape.RearWheel).WithY( 0 ), Vector3.Left, shape.WheelRadius + 0.25f, HalfWidth );
}

/// <summary>
/// Rides a vehicle with two wheels in a line on the Sandbox game's four-wheeled one, as its port of FUEL does with motorcycles. That one has two
/// contacts on the ground for each wheel, a little apart, which hold it up and grip. While anybody is aboard, its rider keeps its body upright,
/// and what can be seen of it leans into turns as far as a real one would have to. Nobody holds up one that is left, so it falls over, and a crash
/// or a blast knocks it over with whoever is on it. It also turns what the Sandbox game doesn't: the wheels, which hang off its fork and frame, and
/// the pedals, with the rider's feet on them.
/// </summary>
[Title( "Vehicle Bike" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleBike : Component
{
	/// <summary>The part of the Sandbox game that drives.</summary>
	[Property] public Component Vehicle { get; set; }
	[Property] public VehicleCrew Crew { get; set; }
	[Property] public SkinnedModelRenderer Body { get; set; }
	/// <summary>The axis that the fork turns about, going up.</summary>
	[Property] public Vector3 HeadAxis { get; set; } = Vector3.Up;
	/// <summary>How high its weight is with nobody aboard, in inches.</summary>
	[Property] public float Height { get; set; } = 20;
	/// <summary>The most that it leans in a turn, and the little that it leans onto the rider's foot when it stands, in degrees.</summary>
	[Property] public float MaxLean { get; set; } = 40;
	[Property] public float RestLean { get; set; } = 5;
	/// <summary>How far apart its wheels are, and the sideways pull that its tyres hold in a turn, as a share of gravity.</summary>
	[Property] public float Wheelbase { get; set; }
	[Property] public float Cornering { get; set; } = 0.45f;

	/// <summary>What it weighs on the Sandbox game's vehicle with nobody aboard, without its wheels, and where that weight is.</summary>
	[Property] public float Mass { get; set; }
	[Property] public Vector3 MassCenter { get; set; }
	/// <summary>What each rider adds, in kilograms.</summary>
	[Property] public float RiderMass { get; set; } = 75;

	/// <summary>Whether its rider turns the pedals, and how many times the cranks go round for each time that the rear wheel does.</summary>
	[Property] public bool IsPedalled { get; set; }
	[Property] public float CrankRatio { get; set; } = 1;
	/// <summary>
	/// What its rider's legs add to an engine, in watts, for a moped. Its pedals and its engine turn the same wheel, so both can at once, and a rider
	/// helps a small engine along that way as it pulls away and uphill.
	/// </summary>
	[Property] public float PedalPower { get; set; }
	/// <summary>In inches, for how fast the pedals go round.</summary>
	[Property] public float WheelRadius { get; set; } = 15;
	/// <summary>Whether its rider helps the engine along just now.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsPedalling { get; private set; }
	/// <summary>How far the cranks are turned from where the model has them, in degrees forward, with nobody pedalling.</summary>
	[Property] public float CrankTurn { get; set; }
	[Property] public Vector3 Crank { get; set; }
	/// <summary>Where the pedals are in the model, the left one first, and the rider's feet: on them, or on a floor or pegs that don't move.</summary>
	[Property] public List<Vector3> Pedals { get; set; } = [];
	[Property] public GameObject LeftFoot { get; set; }
	[Property] public GameObject RightFoot { get; set; }
	/// <summary>Where the left foot goes on the ground when it stands, as high as an ankle.</summary>
	[Property] public Vector3 FootDown { get; set; }

	/// <summary>Knocked over: nobody holds it up until somebody gets on again.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsDown { get; set; }
	/// <summary>The lean that can be seen, in degrees, positive to the right.</summary>
	public float Lean { get; private set; }

	const float Gravity = 386.1f, Mph = 17.6f;
	/// <summary>How fast the rider takes away its roll, per second, and how fast they lift it up again, in radians a second.</summary>
	const float UprightRate = 10, LiftRate = 1.6f;
	/// <summary>How fast the lean follows the turn, per second, and the fastest that it changes, in degrees a second.</summary>
	const float LeanRate = 6, LeanSpeed = 80;
	/// <summary>A sideways speed that changes by this much at once is a crash that throws the rider off, in inches a second, as is a blast of this much damage.</summary>
	const float Throw = 12 * Mph, BlastThrow = 10;
	/// <summary>More roll than this, in degrees, and the rider can't hold it any more. Lying, it is that far over.</summary>
	const float MostRoll = 55, Lying = 70;
	/// <summary>In seconds: how long it lies before somebody can lift it up again.</summary>
	const float DownTime = 1.5f;
	/// <summary>In newtons at the wheel: a rider who stands on the pedals. In turns a minute: where their legs begin to be too slow for the pedals, and where they are.</summary>
	const float HardestPedalling = 110, EasyCadence = 80, MostCadence = 110;
	const float InchesPerMeter = 39.37f;
	/// <summary>Slower than this, in miles per hour, the rider has a foot down.</summary>
	const float Standing = 2;

	int _riders = -1;
	float _steeringSpeed;
	Vector3 _velocity;
	TimeSince _sinceDown;
	int _fallSide = -1;
	/// <summary>Whether its rider has it upright, since they got on.</summary>
	bool _isUp;

	List<(GameObject Child, Vector3 Position, Rotation Rotation)> _leaners;
	Rotation _lastRotation;
	Vector3 _lastPosition;
	bool _haveLast;
	readonly float[] _spin = new float[2];
	readonly float[] _travel = new float[2];
	float _crank, _footDown;
	/// <summary>Where the feet are on a floor, for one without pedals.</summary>
	(Vector3 Left, Vector3 Right)? _feet;

	bool IsAboard => Crew.IsValid() && Crew.IsAnybodyAboard;

	protected override void OnStart()
	{
		if ( GetComponent<Prop>() is not { } prop ) return;
		// A blast that hurts it throws whoever is on it off, and it with them.
		prop.OnPropTakeDamage += hit =>
		{
			if ( Networking.IsHost && hit.Tags.Has( DamageTags.Explosion ) && hit.Damage >= BlastThrow ) KnockDown( hit.Position );
		};
	}

	/// <summary>Its roll, in degrees, positive to the right, and how fast a turn about its length puts it back upright.</summary>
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
		// Whoever gets on picks it up, and only then can they lose it again.
		if ( IsDown && aboard && _sinceDown > DownTime ) IsDown = false;
		var roll = MathF.Abs( Roll );
		_isUp = aboard && !IsDown && (_isUp || roll < MostRoll / 2);
		if ( _isUp && (jolt.Length > Throw || roll > MostRoll) )
		{
			// It goes over away from what pushed it.
			KnockDown( WorldPosition - (jolt.Length > Throw ? jolt : WorldRotation.Right * Roll) );
			return;
		}
		IsPedalling = aboard && !IsDown && PedalPower > 0 && Read<bool>( "ThrottleDown" ) && !Read<bool>( "Reversing" ) && Pedal( body );
		if ( aboard && !IsDown ) Hold( body );
		else if ( !aboard ) Fall( body );
	}

	/// <summary>Turns its roll away, as its rider does, and lifts it up again if it lies.</summary>
	void Hold( Rigidbody body )
	{
		var forward = WorldRotation.Forward;
		var fix = Vector3.Cross( WorldRotation.Up, Vector3.Up ).Dot( forward );
		if ( WorldRotation.Up.z < 0 ) fix = MathF.Sign( fix ) is 0 ? 1 : MathF.Sign( fix );
		var spin = body.AngularVelocity;
		// Riding, it stays as good as upright, though the tyres pull its feet out from under its weight in a turn. Lying, it comes up slowly.
		var rate = fix * UprightRate;
		if ( MathF.Abs( Roll ) > MostRoll / 2 ) rate = rate.Clamp( -LiftRate, LiftRate );
		body.AngularVelocity = spin + forward * (rate - spin.Dot( forward ));
	}

	/// <summary>
	/// Pushes it along as hard as its rider can at the speed that it goes, and says whether they can. The pedals of a moped are geared to pull away, so
	/// above some 15 miles an hour nobody's legs keep up with them.
	/// </summary>
	bool Pedal( Rigidbody body )
	{
		var speed = MathF.Max( body.Velocity.Dot( WorldRotation.Forward ) / InchesPerMeter, 0 );
		var cadence = speed * InchesPerMeter / (WheelRadius * MathF.Tau) * 60 * CrankRatio;
		if ( cadence >= MostCadence ) return false;
		var hub = WorldTransform.PointToWorld( new Vector3( -Wheelbase / 2, 0, WheelRadius ) );
		if ( !Scene.Trace.Ray( hub, hub - WorldRotation.Up * (WheelRadius + 5) ).IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "playerclip" ).Run().Hit ) return false;
		var force = MathF.Min( HardestPedalling, PedalPower / MathF.Max( speed, 0.1f ) ) * cadence.Remap( EasyCadence, MostCadence, 1, 0 );
		body.ApplyForce( WorldRotation.Forward * (force * InchesPerMeter) );
		return true;
	}

	/// <summary>
	/// With nobody to hold it, it goes over to the side that it leans to, as one balanced on a line of two wheels does. The Sandbox game's contacts, a
	/// little to either side, would hold it up.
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

	/// <summary>Everybody comes off, and it goes over away from what hit it.</summary>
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
	/// A rider turns the bars no further than the tyres hold at the speed they go. The Sandbox game's vehicle goes in a straight line from all the way
	/// round when slow to the least when fast, which is more in between than a bike's tyres hold, and it would slide round. So the fast end is where it
	/// is now.
	/// </summary>
	void LimitSteering( Rigidbody body )
	{
		if ( Wheelbase <= 0 || !Vehicle.IsValid() || Game.TypeLibrary.GetPropertyValue( Vehicle, "Steering" ) is not { } steering ) return;
		if ( Game.TypeLibrary.GetPropertyValue( steering, "SpeedSlow" ) is not float slow || Game.TypeLibrary.GetPropertyValue( steering, "DegreesSlow" ) is not float most ) return;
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
	/// Riders weigh as much as the bike and more, so the Sandbox game's vehicle carries them: it is told of its new weight, and sets itself up
	/// again with that.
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
		// Somebody's weight is a little above their hips. But it stays upright, so that high up the tyres' pull in a turn would roll it over, where a
		// real one leans into the turn. What can be seen of it leans instead, and the weight is as low as its own.
		var center = seats.Aggregate( MassCenter * Mass, ( sum, seat ) => sum + (seat.Hips + Vector3.Up * 8) * RiderMass ) / mass;
		center.z = MathF.Min( center.z, MassCenter.z );
		Game.TypeLibrary.SetProperty( tuning, "MassOverride", mass );
		Game.TypeLibrary.SetProperty( tuning, "MassCenterOverride", center );
		// Changing one of the settings that players can change has it read all of them again.
		if ( Game.TypeLibrary.GetPropertyValue( Vehicle, "TopSpeed" ) is float top ) Game.TypeLibrary.SetProperty( Vehicle, "TopSpeed", top );
	}

	T Read<T>( string name ) => Vehicle.IsValid() && Game.TypeLibrary.GetPropertyValue( Vehicle, name ) is T value ? value : default;

	/// <summary>
	/// Called after the Sandbox game's vehicle has put its bones where they rest, and before the rider is posed on it, who reaches for where the
	/// grips and pedals are then.
	/// </summary>
	internal void Pose()
	{
		var dt = Time.Delta;
		if ( dt <= 0 || !Body.IsValid() || Body.Model is not { IsError: false } model ) return;
		_leaners ??= [.. GameObject.Children.Select( child => (child, child.LocalPosition, child.LocalRotation) )];
		PoseWheels( model, dt );
		PoseCranks( model, dt );

		// How fast it turns and goes, from how it moved since the last frame, so that everybody sees the same.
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
		PoseFeet();

		// About its length, on the ground in the middle.
		var lean = Rotation.FromAxis( Vector3.Forward, Lean );
		foreach ( var (child, position, rotation) in _leaners )
		{
			if ( !child.IsValid() ) continue;
			child.LocalPosition = lean * position;
			child.LocalRotation = lean * rotation;
		}
	}

	GameObject Bone( Model model, string name ) => model.Bones.HasBone( name ) ? Body.GetBoneObject( model.Bones.GetBone( name ).Index ) : null;

	/// <summary>Where a bone rests on the one that it hangs from. The model has it from its root.</summary>
	static Transform Rest( Model model, string name )
	{
		var bone = model.Bones.GetBone( name );
		return bone.Parent is { } parent ? parent.LocalTransform.ToLocal( bone.LocalTransform ) : bone.LocalTransform;
	}

	/// <summary>Both wheels roll as fast as the Sandbox game's do, and go up and down with them: the front one along the fork.</summary>
	void PoseWheels( Model model, float dt )
	{
		var spins = Read<Vector4>( "WheelAngularVelocity" );
		var travels = Read<Vector4>( "SuspensionTravel" );
		var fork = HeadAxis.Normal;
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

	/// <summary>The cranks go round with the rear wheel while the rider pedals, and stand still while it rolls on. The pedals stay level.</summary>
	void PoseCranks( Model model, float dt )
	{
		if ( IsPedalling || IsPedalled && Read<bool>( "ThrottleDown" ) && !Read<bool>( "Reversing" ) )
			_crank = (_crank + Read<Vector4>( "WheelAngularVelocity" ).z.RadianToDegree() * CrankRatio * dt) % 360;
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

	/// <summary>The feet go round on the pedals, or stay on the floor, and the left one goes down to the ground while it stands.</summary>
	void PoseFeet()
	{
		if ( !LeftFoot.IsValid() || !RightFoot.IsValid() ) return;
		_feet ??= (LeftFoot.LocalPosition, RightFoot.LocalPosition);
		var turn = Rotation.FromAxis( Vector3.Left, CrankTurn + _crank );
		Vector3 On( int side ) => Pedals.Count < 2 ? side == 0 ? _feet.Value.Left : _feet.Value.Right : Crank + turn * (Pedals[side] - Crank) + Vector3.Up * 3;
		RightFoot.LocalPosition = On( 1 );
		var down = _footDown * _footDown * (3 - 2 * _footDown);
		LeftFoot.LocalPosition = Vector3.Lerp( On( 0 ), FootDown, down ) + Vector3.Up * (MathF.Sin( down * MathF.PI ) * 4);
	}
}

/// <summary>
/// Leans the bikes and turns their wheels and pedals first thing in the stage in which bones are posed: after the Sandbox game's vehicles have put
/// their bones where they rest, and before they pose their riders.
/// </summary>
public sealed class VehicleBikePoses : GameObjectSystem<VehicleBikePoses>
{
	public VehicleBikePoses( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -1100, Pose, nameof( VehicleBikePoses ) );

	void Pose()
	{
		foreach ( var bike in Scene.GetAll<VehicleBike>() ) bike.Pose();
	}
}
