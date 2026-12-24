using System;

namespace Source1.Mcv;

/// <summary>
/// What the Sandbox game's vehicles do without and real ones don't: air that holds them back, axles that are tied together, and a second set of
/// gears for steep ground. A driver would pull a lever for those. Here they are in as soon as the first of the usual gears might not be enough.
/// </summary>
[Title( "Vehicle Running Gear" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleRunningGear : Component
{
	/// <summary>The part of the Sandbox game that drives, which has the gears.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>In square meters: the size of the vehicle from ahead, times how badly the air goes round it.</summary>
	[Property] public float DragArea { get; set; }
	[Property] public List<float> Gears { get; set; } = [];
	/// <summary>How much slower and stronger the low gears are.</summary>
	[Property] public float LowRange { get; set; } = 1;
	/// <summary>How hard the engine pulls the vehicle in a gear of 1 to 1, in meters per second squared.</summary>
	[Property] public float Pull { get; set; }
	/// <summary>Whether the front wheels pull too.</summary>
	[Property] public bool FrontDrive { get; set; } = true;
	/// <summary>The share of its weight that is on the front wheels when it stands level.</summary>
	[Property] public float FrontLoad { get; set; } = 0.5f;
	/// <summary>How high its weight is, as a share of the distance between the axles.</summary>
	[Property] public float Height { get; set; }

	/// <summary>In degrees. The low gears stay in until the ground is nearly flat, so that they don't go in and out on a bumpy slope.</summary>
	const float Steep = 12, NearlyFlat = 6;
	/// <summary>In meters a second. The low gears go in below this speed only.</summary>
	const float Crawling = 5;
	const float AirDensity = 1.2f, Gravity = 9.81f, InchesPerMeter = 39.37f;

	/// <summary>How many of the low gears are in, from the lowest up. None is the usual ones.</summary>
	int _low;
	float _front = -1;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body ) return;
		var speed = body.Velocity.Length / InchesPerMeter;
		if ( speed > 1 )
			body.ApplyForce( body.Velocity * (-0.5f * AirDensity * DragArea * speed) );

		if ( Vehicle is null ) return;
		var climb = MathF.Asin( WorldRotation.Forward.z.Clamp( -1, 1 ) );
		ShareDrive( climb );
		var slope = MathF.Abs( climb ).RadianToDegree();
		var low = 0;
		// Only those that can pull it up here. Wheels that spin would otherwise have it change up and roll back down.
		if ( LowRange > 1 && (_low > 0 ? slope > NearlyFlat : slope > Steep && speed < Crawling) )
			low = Math.Max( 1, Gears.Count( gear => gear * LowRange * Pull > Gravity * MathF.Sin( slope.DegreeToRadian() ) ) );
		if ( low == _low || Game.TypeLibrary.GetPropertyValue( Vehicle, "Engine" ) is not { } engine ) return;
		_low = low;
		Game.TypeLibrary.SetProperty( engine, "GearRatios", low > 0 ? Gears.Take( low ).Select( gear => gear * LowRange ).ToList() : Gears.ToList() );
	}

	/// <summary>
	/// Axles that are tied together turn as one, so each pulls as hard as the weight on it lets it. The game's would have the front wheels spin on
	/// a steep climb, where little weight is on them, and the rear ones stand still.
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
