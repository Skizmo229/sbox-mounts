using System;

namespace Source1.Mcv;

/// <summary>
/// What the Sandbox game's vehicles do without and real ones don't: air that holds them back, axles that are tied together, and a second
/// set of gears for steep ground. A driver would pull a lever for those gears. Here they are in as soon as the first of the usual gears
/// might not be enough.
/// </summary>
[Title( "Vehicle Running Gear" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleRunningGear : Component
{
	/// <summary>The component of the Sandbox game that drives the vehicle and has its gears.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>Size of the vehicle seen from ahead, times how badly the air flows around it, in square meters.</summary>
	[Property] public float DragArea { get; set; }
	/// <summary>Ratios of the usual forward gears, the lowest gear first.</summary>
	[Property] public List<float> Gears { get; set; } = [];
	/// <summary>How many times slower and stronger the low gears are. 1 for a vehicle without them.</summary>
	[Property] public float LowRange { get; set; } = 1;
	/// <summary>How hard the engine pulls the vehicle in a gear of 1 to 1, in meters per second squared.</summary>
	[Property] public float Pull { get; set; }
	/// <summary>Whether the front wheels pull too.</summary>
	[Property] public bool FrontDrive { get; set; } = true;
	/// <summary>The share of the vehicle's weight that is on the front wheels when it stands level.</summary>
	[Property] public float FrontLoad { get; set; } = 0.5f;
	/// <summary>Height of the vehicle's center of mass, as a share of the distance between the axles.</summary>
	[Property] public float Height { get; set; }

	/// <summary>
	/// How steep the ground has to be for the low gears to go in and to stay in, in degrees. They stay until the ground is nearly flat, so
	/// that they don't go in and out on a bumpy slope.
	/// </summary>
	const float Steep = 12, NearlyFlat = 6;
	/// <summary>The low gears only go in below this speed, in meters per second.</summary>
	const float Crawling = 5;
	const float AirDensity = 1.2f, Gravity = 9.81f, InchesPerMeter = 39.37f;

	/// <summary>How many of the low gears are in, from the lowest up. 0 for the usual gears.</summary>
	int _low;
	/// <summary>The share of the engine's pull that the front axle was last given, or -1 before that.</summary>
	float _front = -1;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body ) return;
		var speed = body.Velocity.Length / InchesPerMeter;
		if ( speed > 1 )
			body.ApplyForce( body.Velocity * (-0.5f * AirDensity * DragArea * speed) );

		if ( Vehicle is null ) return;
		// How steep the vehicle stands, in radians.
		var climb = MathF.Asin( WorldRotation.Forward.z.Clamp( -1, 1 ) );
		ShareDrive( climb );
		var slope = MathF.Abs( climb ).RadianToDegree();
		var low = 0;
		// Only low gears that can pull the vehicle up here go in. Otherwise, wheels that spin would have it shift up and roll back down.
		if ( LowRange > 1 && (_low > 0 ? slope > NearlyFlat : slope > Steep && speed < Crawling) )
			low = Math.Max( 1, Gears.Count( gear => gear * LowRange * Pull > Gravity * MathF.Sin( slope.DegreeToRadian() ) ) );
		if ( low == _low || Game.TypeLibrary.GetPropertyValue( Vehicle, "Engine" ) is not { } engine ) return;
		_low = low;
		var gears = low > 0 ? Gears.Take( low ).Select( gear => gear * LowRange ) : Gears;
		Game.TypeLibrary.SetProperty( engine, "GearRatios", gears.ToList() );
	}

	/// <summary>
	/// Shares the engine's pull between the axles. Axles that are tied together turn as one, so each pulls as hard as the weight on it lets
	/// it. The Sandbox game's axles would have the front wheels spin on a steep climb, where little weight is on them, and the rear ones
	/// stand still.
	/// </summary>
	void ShareDrive( float climb )
	{
		var front = FrontDrive ? (FrontLoad - Height * MathF.Tan( climb.Clamp( -1, 1 ) )).Clamp( 0.1f, 0.9f ) : 0;
		if ( MathF.Abs( front - _front ) < 0.02f ) return;
		_front = front;
		foreach ( var (axle, share) in new[] { ("FrontAxle", front), ("RearAxle", 1 - front) } )
			if ( Game.TypeLibrary.GetPropertyValue( Vehicle, axle ) is { } tuning )
				Game.TypeLibrary.SetProperty( tuning, "TorqueFactor", share );
	}
}
