using System;

namespace Source1.Mcv;

/// <summary>
/// The bones of the finished model, and the spaces of its wheels, by which their triangles are told from the rest of the body.
/// </summary>
internal sealed partial record VehicleShape
{
	/// <summary>The space that a wheel or another round part turns in: a flat cylinder.</summary>
	/// <param name="Bone">The bone that turns with the part.</param>
	/// <param name="Axis">Direction of the axle.</param>
	/// <param name="HalfWidth">How far the disc reaches to either side of its center.</param>
	public readonly record struct Disc( string Bone, Vector3 Center, Vector3 Axis, float Radius, float HalfWidth )
	{
		public bool Contains( Vector3 point )
		{
			var away = point - Center;
			var along = away.Dot( Axis );
			return MathF.Abs( along ) <= HalfWidth && (away - Axis * along).LengthSquared <= Radius * Radius;
		}
	}

	/// <summary>A wheel of the Sandbox game's vehicle.</summary>
	readonly record struct Wheel( string Bone, Vector3 Center, bool Steers );

	/// <summary>A wheel of two rear axles.</summary>
	/// <param name="SandboxWheel">The bone of the Sandbox game's wheel that it goes by.</param>
	internal readonly record struct TandemWheel( string Bone, string SandboxWheel, Vector3 Center );

	/// <summary>A vehicle without a steering wheel has one as small as a pinhead.</summary>
	bool HasSteeringWheel => SteeringWheelRadius > 1;

	/// <summary>The four wheels that the Sandbox game's vehicles have.</summary>
	Wheel[] Wheels =>
	[
		new( "wheel_fl", FrontWheel, true ),
		new( "wheel_fr", FrontWheel.WithY( -FrontWheel.y ), true ),
		new( "wheel_rl", RearWheel, false ),
		new( "wheel_rr", RearWheel.WithY( -RearWheel.y ), false )
	];

	/// <summary>
	/// The wheels of two rear axles. The Sandbox game only has four wheels, so its rear ones are where the weight on both axles is, with
	/// nothing to see there. <see cref="VehicleTandemAxles"/> moves the visible ones.
	/// </summary>
	internal TandemWheel[] TandemWheels => TandemSpacing <= 0 ? [] :
	[
		.. Wheels.Where( wheel => !wheel.Steers ).SelectMany( wheel => new[] { 1, -1 }.Select( end => new TandemWheel(
			$"{wheel.Bone}_{(end > 0 ? "ahead" : "behind")}",
			wheel.Bone,
			wheel.Center + Vector3.Forward * (TandemSpacing / 2 * end) ) ) )
	];

	/// <summary>Where the bone of the steering wheel rests. It points along the steering column.</summary>
	internal Transform SteeringWheelTransform =>
		new( HasSteeringWheel ? SteeringWheel : Vector3.Zero, Rotation.LookAt( SteeringColumn, Vector3.Up ) );

	/// <summary>
	/// The bones of the vehicle's model, by the names that the Sandbox game's vehicles have for them. A wheel's bone goes up and down, its
	/// "_steer" bone steers, and its "_spin" bone rolls.
	/// </summary>
	public Bone[] Bones
	{
		get
		{
			var bones = new List<Bone>
			{
				new( BodyBone, null, Transform.Zero ),
				new( SteeringWheelBone, BodyBone, SteeringWheelTransform )
			};
			AddWheelBones( bones );
			foreach ( var (name, _, center) in TandemWheels ) bones.Add( new( name, BodyBone, new( center ) ) );
			return bones.ToArray();
		}
	}

	/// <summary>Adds the bones of the four wheels that the Sandbox game's vehicles need.</summary>
	internal void AddWheelBones( List<Bone> bones )
	{
		foreach ( var (name, center, steers) in Wheels )
		{
			bones.Add( new( name, BodyBone, new( center ) ) );
			if ( steers ) bones.Add( new( $"{name}_steer", name, new( center ) ) );
			bones.Add( new( $"{name}_spin", steers ? $"{name}_steer" : name, new( center ) ) );
		}
	}

	/// <summary>The spaces of the steering wheel and the wheels.</summary>
	public Disc[] Discs
	{
		get
		{
			if ( Tracks is not null ) return ShowsSteeringWheel ? [GetSteeringWheelDisc()] : [];
			if ( Hull is not null ) return Oars is null ? [GetSteeringWheelDisc()] : [];
			return
			[
				.. Wheels.Where( wheel => wheel.Steers || TandemSpacing <= 0 ).Select( wheel => GetWheelDisc(
					$"{wheel.Bone}_spin",
					wheel.Center,
					wheel.Steers ? WheelWidth : RearWheelWidth,
					wheel.Steers ? FrontWheelRadius : WheelRadius ) ),
				.. TandemWheels.Select( wheel => GetWheelDisc( wheel.Bone, wheel.Center, RearWheelWidth, WheelRadius ) ),
				GetSteeringWheelDisc()
			];
		}
	}

	Disc GetSteeringWheelDisc() => new( SteeringWheelBone, SteeringWheel, SteeringColumn.Normal, SteeringWheelRadius * 1.03f, 2.5f );

	/// <summary>The space of a wheel. Its rim, brake and hub reach farther in and out than its tire.</summary>
	Disc GetWheelDisc( string bone, Vector3 center, float width, float radius ) =>
		new( bone, center, Vector3.Left, radius * 1.03f, width / 2 + 5 );

	/// <summary>
	/// Height that no collision reaches below at some x. It rises past the first and last road wheels of a tracked vehicle, because the
	/// tracks have to meet a wall before anything above them does.
	/// </summary>
	public float GetCollisionFloor( float x )
	{
		if ( Tracks is null ) return GroundClearance;
		var distancePastWheels = MathF.Max( 0, MathF.Max( x - FrontWheel.x, RearWheel.x - x ) );
		return GroundClearance + TrackShape.UndersideSlope * distancePastWheels;
	}

	/// <summary>Name of the bone of a round on a gun's belt. Guns and rounds are counted from 0.</summary>
	internal static string GetBeltBoneName( int gun, int link ) => $"belt_{gun + 1}_{link + 1}";

	/// <summary>A bone for every round on the belts of some guns. They rest at the trunnion.</summary>
	internal static IEnumerable<Bone> GetBeltBones( Piece[] guns, string parent, Vector3 trunnion ) =>
		guns.SelectMany( ( gun, i ) =>
			(gun.BeltBones ?? []).Select( ( _, link ) => new Bone( GetBeltBoneName( i, link ), parent, new( trunnion ) ) ) );
}
