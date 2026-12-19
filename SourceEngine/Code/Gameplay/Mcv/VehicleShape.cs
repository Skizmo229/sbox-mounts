using System;

namespace Source1.Mcv;

/// <summary>
/// How a vehicle of the game goes together. Everything is in inches from the ground in the middle between the wheels, with x ahead
/// and y to the left.
/// </summary>
internal sealed record VehicleShape
{
	public readonly record struct Piece( string Path, float Yaw = 0, bool Solid = true );

	/// <summary>Something that is left of it when it blows up, and where that was.</summary>
	public readonly record struct Fragment( string Path, Vector3 Position = default );

	public readonly record struct Bone( string Name, string Parent, Transform Rest );

	/// <summary>The space that something round turns in.</summary>
	public readonly record struct Round( string Bone, Vector3 Center, Vector3 Axis, float Radius, float HalfWidth )
	{
		public bool Contains( Vector3 point )
		{
			var away = point - Center;
			var along = away.Dot( Axis );
			return MathF.Abs( along ) <= HalfWidth && (away - Axis * along).LengthSquared <= Radius * Radius;
		}
	}

	/// <summary>Where the finished model is in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>The models it is made of, which share one origin.</summary>
	public required Piece[] Pieces { get; init; }
	/// <summary>Moves that origin to the middle between the wheels.</summary>
	public Vector3 Offset { get; init; }
	/// <summary>All of it with nobody aboard, in kilograms.</summary>
	public required float Mass { get; init; }
	/// <summary>How much damage it takes before it blows up.</summary>
	public required float Health { get; init; }
	/// <summary>The biggest goes first, and burns.</summary>
	public Fragment[] Wreck { get; init; } = [];
	/// <summary>No collision reaches lower than this.</summary>
	public required float Clearance { get; init; }

	/// <summary>The middle of the left tyres. The right ones mirror them.</summary>
	public required Vector3 FrontWheel { get; init; }
	public required Vector3 RearWheel { get; init; }
	public required float WheelRadius { get; init; }
	public required float WheelWidth { get; init; }

	public required Vector3 SteeringWheel { get; init; }
	/// <summary>The way the steering column goes, away from the driver.</summary>
	public required Vector3 SteeringColumn { get; init; }
	public required float SteeringWheelRadius { get; init; }

	internal const string Body = "root", Steering = "steering_wheel";

	(string Name, Vector3 Center, bool Steers)[] Wheels =>
	[
		("wheel_fl", FrontWheel, true), ("wheel_fr", FrontWheel.WithY( -FrontWheel.y ), true),
		("wheel_rl", RearWheel, false), ("wheel_rr", RearWheel.WithY( -RearWheel.y ), false)
	];

	internal Transform SteeringRest => new( SteeringWheel, Rotation.LookAt( SteeringColumn, Vector3.Up ) );

	/// <summary>By the names that the Sandbox game's vehicles have for them. A wheel goes up and down, then steers, then rolls.</summary>
	public Bone[] Bones
	{
		get
		{
			var bones = new List<Bone> { new( Body, null, Transform.Zero ), new( Steering, Body, SteeringRest ) };
			foreach ( var (name, center, steers) in Wheels )
			{
				bones.Add( new( name, Body, new( center ) ) );
				if ( steers ) bones.Add( new( $"{name}_steer", name, new( center ) ) );
				bones.Add( new( $"{name}_spin", steers ? $"{name}_steer" : name, new( center ) ) );
			}
			return bones.ToArray();
		}
	}

	/// <summary>A wheel's rim, brake and hub reach further in and out than its tyre.</summary>
	public Round[] Rounds =>
	[
		.. Wheels.Select( wheel => new Round( $"{wheel.Name}_spin", wheel.Center, Vector3.Left, WheelRadius * 1.03f, WheelWidth / 2 + 5 ) ),
		new( Steering, SteeringWheel, SteeringColumn.Normal, SteeringWheelRadius * 1.03f, 2.5f )
	];
}
