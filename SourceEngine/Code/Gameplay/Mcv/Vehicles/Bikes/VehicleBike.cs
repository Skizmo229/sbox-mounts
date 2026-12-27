using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>Keeps a bike upright on the Sandbox game's four-wheeled vehicle, leans it into turns and has it fall over.</summary>
/// <remarks>
/// That vehicle touches the ground at two points for each wheel of the bike, a little to either side, as in the Sandbox game's port of
/// FUEL. While anybody is aboard, the physics body is held upright, and only what is drawn leans, by as much as a real bike would. A bike
/// that nobody holds falls over, and a crash or a blast throws its riders. The host simulates this, and every machine poses the bike.
/// </remarks>
[Title( "Vehicle Bike" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class VehicleBike : Component
{
	/// <summary>Rate at which the riders take roll away, per second.</summary>
	const float UprightRate = 10;
	/// <summary>Highest speed at which they lift up a bike that lies, in radians per second.</summary>
	const float MaxLiftRate = 1.6f;
	/// <summary>Change of horizontal speed within a tick that throws the riders, in inches per second.</summary>
	const float ThrowSpeedChange = 12 * Units.InchesPerSecondPerMph;
	/// <summary>Damage of a blast that throws them.</summary>
	const float ThrowBlastDamage = 10;
	/// <summary>Largest roll that the riders can hold, in degrees.</summary>
	const float MaxHeldRoll = 55;
	/// <summary>Roll of a bike that lies on the ground, in degrees.</summary>
	const float FallenRoll = 70;
	/// <summary>Time before a bike that was knocked over can be lifted up again, in seconds.</summary>
	const float MinDownTime = 1.5f;
	/// <summary>Force at the wheel of a rider who stands on the pedals, in newtons.</summary>
	const float MaxPedalForce = 110;
	/// <summary>Turns of the cranks per minute up to which the rider's legs give their full force.</summary>
	const float FullForceCadence = 80;
	/// <summary>Turns of the cranks per minute at which they give none.</summary>
	const float MaxCadence = 110;

	/// <summary>The Sandbox game's component that drives the bike.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>Who sits where on the bike.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>Draws the bike.</summary>
	[Property] public SkinnedModelRenderer Renderer { get; set; }
	/// <summary>Direction of the axis that the fork turns about, pointing up.</summary>
	[Property] public Vector3 SteeringAxis { get; set; } = Vector3.Up;
	/// <summary>Height of the center of mass above the ground without riders, in inches.</summary>
	[Property] public float MassCenterHeight { get; set; } = 20;
	/// <summary>Largest lean in a turn, in degrees.</summary>
	[Property] public float MaxLean { get; set; } = 40;
	/// <summary>Lean onto the rider's foot when the bike stands, in degrees.</summary>
	[Property] public float RestLean { get; set; } = 5;
	/// <summary>Distance between the axles, in inches.</summary>
	[Property] public float Wheelbase { get; set; }
	/// <summary>Highest lateral acceleration that the rider turns with, in g. The tires hold a little more.</summary>
	[Property] public float MaxCorneringG { get; set; } = 0.45f;

	/// <summary>Mass of the Sandbox game's physics body without riders, in kilograms. The wheels aren't part of it.</summary>
	[Property] public float Mass { get; set; }
	/// <summary>Center of that mass on the bike.</summary>
	[Property] public Vector3 MassCenter { get; set; }
	/// <summary>Mass of each rider, in kilograms.</summary>
	[Property] public float RiderMass { get; set; } = 75;

	/// <summary>Whether the bike only goes by its pedals.</summary>
	[Property] public bool IsPedalDriven { get; set; }
	/// <summary>Turns of the cranks for each turn of the rear wheel.</summary>
	[Property] public float CrankRatio { get; set; } = 1;
	/// <summary>Power that the rider's legs add to a moped's engine, in watts. It helps pulling away and climbing.</summary>
	[Property] public float PedalPower { get; set; }
	/// <summary>Radius of the wheels in inches. The speed of the pedals depends on it.</summary>
	[Property] public float WheelRadius { get; set; } = 15;
	/// <summary>Degrees that the cranks are turned forward from their place in the game's model while nobody pedals.</summary>
	[Property] public float CrankRestAngle { get; set; }
	/// <summary>Center of the cranks on the bike.</summary>
	[Property] public Vector3 CrankCenter { get; set; }
	/// <summary>Centers of the pedals in the game's model, the left one first.</summary>
	[Property] public List<Vector3> Pedals { get; set; } = [];
	/// <summary>Where the rider's left ankle is: on the pedal, or on a floor or a peg.</summary>
	[Property] public GameObject LeftFoot { get; set; }
	/// <summary>Where the rider's right ankle is: on the pedal, or on a floor or a peg.</summary>
	[Property] public GameObject RightFoot { get; set; }
	/// <summary>Where the left ankle goes when the rider puts a foot on the ground.</summary>
	[Property] public Vector3 FootDown { get; set; }
	/// <summary>Whether the rider is helping the engine with the pedals.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsPedaling { get; private set; }

	/// <summary>Whether the bike has been knocked over. It lies until somebody gets on again.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsKnockedOver { get; set; }
	/// <summary>Lean of what is drawn, in degrees. Right is positive.</summary>
	public float Lean { get; private set; }

	/// <summary>The seats that were taken when the masses were last set, one bit each. -1 before the first time.</summary>
	int _occupiedSeats = -1;
	/// <summary>Speed that the steering was last limited for.</summary>
	float _steeringSpeedMph;
	/// <summary>Velocity in the last tick.</summary>
	Vector3 _lastVelocity;
	TimeSince _sinceKnockDown;
	/// <summary>Side that the bike falls to: 1 for right, and -1 for left.</summary>
	int _fallSide = -1;
	/// <summary>Whether the riders have got the bike upright since they got on.</summary>
	bool _isHeldUp;

	bool IsAboard => Crew.IsValid() && Crew.IsAnybodyAboard;

	protected override void OnStart()
	{
		if ( GetComponent<Prop>() is not { } prop ) return;
		prop.OnPropTakeDamage += hit =>
		{
			if ( Networking.IsHost && hit.Tags.Has( DamageTags.Explosion ) && hit.Damage >= ThrowBlastDamage ) KnockDown( hit.Position );
		};
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body ) return;
		UpdateRiderMass();
		LimitSteering( body );
		var velocity = body.Velocity;
		var jolt = (velocity - _lastVelocity).WithZ( 0 );
		_lastVelocity = velocity;

		var aboard = IsAboard;
		// Whoever gets on picks the bike up. They can't be thrown before it is upright.
		if ( IsKnockedOver && aboard && _sinceKnockDown > MinDownTime ) IsKnockedOver = false;
		var roll = MathF.Abs( Roll );
		_isHeldUp = aboard && !IsKnockedOver && (_isHeldUp || roll < MaxHeldRoll / 2);
		if ( _isHeldUp && (jolt.Length > ThrowSpeedChange || roll > MaxHeldRoll) )
		{
			// It falls away from what pushed it.
			KnockDown( WorldPosition - (jolt.Length > ThrowSpeedChange ? jolt : WorldRotation.Right * Roll) );
			return;
		}
		IsPedaling = aboard && !IsKnockedOver && PedalPower > 0 && Vehicle.IsDrivingAhead() && TryPedal( body );
		if ( aboard && !IsKnockedOver ) HoldUpright( body );
		else if ( !aboard ) FallOver( body );
	}

	/// <summary>Takes the body's roll away, or lifts it up if it lies on the ground.</summary>
	void HoldUpright( Rigidbody body )
	{
		var forward = WorldRotation.Forward;
		var rollError = Vector3.Cross( WorldRotation.Up, Vector3.Up ).Dot( forward );
		if ( WorldRotation.Up.z < 0 ) rollError = MathF.Sign( rollError ) is 0 ? 1 : MathF.Sign( rollError );
		var spin = body.AngularVelocity;
		// In a turn, the tires pull the bike's bottom out from under its weight, so this has to be fast. A bike that lies comes up slowly.
		var rate = rollError * UprightRate;
		if ( MathF.Abs( Roll ) > MaxHeldRoll / 2 ) rate = rate.Clamp( -MaxLiftRate, MaxLiftRate );
		body.AngularVelocity = spin + forward * (rate - spin.Dot( forward ));
	}

	/// <summary>
	/// Pushes the bike with the rider's legs. With the moped's gearing they begin to be too slow at 13.5 mph, and give nothing from 18.5
	/// mph.
	/// </summary>
	/// <returns>Whether the rider could push: not too fast, and with the rear wheel on the ground.</returns>
	bool TryPedal( Rigidbody body )
	{
		var speed = MathF.Max( body.Velocity.Dot( WorldRotation.Forward ) / Units.InchesPerMeter, 0 );
		var cadence = speed * Units.InchesPerMeter / (WheelRadius * MathF.Tau) * 60 * CrankRatio;
		if ( cadence >= MaxCadence ) return false;
		var hub = WorldTransform.PointToWorld( new Vector3( -Wheelbase / 2, 0, WheelRadius ) );
		var isOnGround = Scene.Trace.Ray( hub, hub - WorldRotation.Up * (WheelRadius + 5) )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "playerclip" ).Run().Hit;
		if ( !isOnGround ) return false;
		var force = MathF.Min( MaxPedalForce, PedalPower / MathF.Max( speed, 0.1f ) ) * cadence.Remap( FullForceCadence, MaxCadence, 1, 0 );
		body.ApplyForce( WorldRotation.Forward * (force * Units.InchesPerMeter) );
		return true;
	}

	/// <summary>
	/// Tips over a bike that nobody holds. The Sandbox game's vehicle would hold it up, as it stands on both sides of it.
	/// </summary>
	void FallOver( Rigidbody body )
	{
		if ( WorldRotation.Up.z < MathF.Cos( FallenRoll.DegreeToRadian() ) ) return;
		var roll = Roll;
		if ( MathF.Abs( roll ) > 0.5f ) _fallSide = MathF.Sign( roll );
		if ( body.PhysicsBody is { Sleeping: true } physics ) physics.Sleeping = false;
		// That of an inverted pendulum, which is always a little off balance.
		var angularAcceleration = Units.Gravity / MathF.Max( MassCenterHeight, 1 )
			* MathF.Sin( (MathF.Abs( roll ) + 4).DegreeToRadian() );
		body.AngularVelocity += WorldRotation.Forward * (_fallSide * angularAcceleration * Time.Delta);
	}

	/// <summary>Throws everybody off and has the bike fall away from the point that it was hit from.</summary>
	void KnockDown( Vector3 from )
	{
		if ( IsKnockedOver ) return;
		IsKnockedOver = true;
		_sinceKnockDown = 0;
		_fallSide = (from - WorldPosition).Dot( WorldRotation.Right ) > 0 ? -1 : 1;
		if ( !Crew.IsValid() ) return;
		foreach ( var seat in Crew.Seats )
		{
			if ( seat.GetOccupant() is { IsValid: true } player ) seat.Eject( player );
			else if ( seat.GetOccupant<BaseNpc>() is { IsValid: true } soldier ) soldier.ExitSeat();
		}
	}

	/// <summary>Roll of the physics body in degrees. Right is positive.</summary>
	float Roll => -MathF.Asin( Vector3.Cross( WorldRotation.Up, Vector3.Up ).Dot( WorldRotation.Forward ).Clamp( -1, 1 ) ).RadianToDegree();

	/// <summary>Turns the bars no further than <see cref="MaxCorneringG"/> allows at the current speed.</summary>
	/// <remarks>
	/// The Sandbox game's vehicle steers less the faster it goes, in a straight line between a slow and a fast speed. That line lies above
	/// what a bike can do, so this keeps moving its fast end to the current speed.
	/// </remarks>
	void LimitSteering( Rigidbody body )
	{
		if ( Wheelbase <= 0 || !Vehicle.IsValid() ) return;
		if ( Game.TypeLibrary.GetPropertyValue( Vehicle, "Steering" ) is not { } steering ) return;
		if ( Game.TypeLibrary.GetPropertyValue( steering, "SpeedSlow" ) is not float slow ) return;
		if ( Game.TypeLibrary.GetPropertyValue( steering, "DegreesSlow" ) is not float maxDegrees ) return;
		var speed = MathF.Max( MathF.Abs( body.Velocity.Dot( WorldRotation.Forward ) ) / Units.InchesPerSecondPerMph, slow + 0.5f );
		if ( MathF.Abs( speed - _steeringSpeedMph ) < 0.25f ) return;
		_steeringSpeedMph = speed;
		var inches = speed * Units.InchesPerSecondPerMph;
		var angle = MathF.Atan( Wheelbase * MaxCorneringG * Units.Gravity / (inches * inches) );
		var degrees = MathF.Min( angle.RadianToDegree(), maxDegrees );
		Game.TypeLibrary.SetProperty( steering, "SpeedFast", speed );
		Game.TypeLibrary.SetProperty( steering, "DegreesFast", degrees );
		Game.TypeLibrary.SetProperty( steering, "DegreesBoost", degrees );
	}

	/// <summary>Adds the riders' mass, which can be more than the bike's, when somebody gets on or off.</summary>
	void UpdateRiderMass()
	{
		if ( !Vehicle.IsValid() || !Crew.IsValid() || Mass <= 0 ) return;
		var seats = Crew.Seats.Where( seat => seat.IsOccupied ).ToArray();
		var riders = Crew.Seats.Select( ( seat, i ) => seat.IsOccupied ? 1 << i : 0 ).Sum();
		if ( riders == _occupiedSeats ) return;
		_occupiedSeats = riders;
		var tuning = Game.TypeLibrary.GetPropertyValue( Vehicle, "Body" );
		if ( tuning is null ) return;
		var mass = Mass + seats.Length * RiderMass;
		// A rider's center of mass is a little above their hips. A real bike leans into a turn to balance that, but this body stays upright
		// and would roll over, so the common center of mass is kept no higher than the bike's own.
		var center = seats.Aggregate( MassCenter * Mass, ( sum, seat ) => sum + (seat.Hips + Vector3.Up * 8) * RiderMass ) / mass;
		center.z = MathF.Min( center.z, MassCenter.z );
		Game.TypeLibrary.SetProperty( tuning, "MassOverride", mass );
		Game.TypeLibrary.SetProperty( tuning, "MassCenterOverride", center );
		// Setting any of the settings that players can change makes the vehicle read all of them again.
		if ( Game.TypeLibrary.GetPropertyValue( Vehicle, "TopSpeed" ) is float top )
			Game.TypeLibrary.SetProperty( Vehicle, "TopSpeed", top );
	}
}
