namespace Source1.Mcv;

/// <summary>
/// The frame of a bike. Its wheels are in the middle, as far ahead and as high as the front and rear wheels of its <see
/// cref="VehicleShape"/>. Those are to the side by as much as the Sandbox game's vehicle touches the ground beside each of them.
/// </summary>
internal sealed record BikeShape
{
	/// <summary>A part that has to be turned to where it belongs for riding, such as a kickstand that is down.</summary>
	/// <param name="Box">Parts of the model that lie wholly in this box are turned.</param>
	public readonly record struct FoldedPart( BBox Box, Vector3 Pivot, Vector3 Axis, float Degrees );

	/// <summary>A point on the steering axis, which the handlebars, the fork and the front wheel turn about.</summary>
	public required Vector3 SteeringHead { get; init; }
	/// <summary>Direction of that axis, pointing up.</summary>
	public required Vector3 SteeringAxis { get; init; }
	/// <summary>Boxes of what turns with the handlebars: the fork, its fender and lamp, and the bars themselves.</summary>
	public required BBox[] Fork { get; init; }
	public required Vector3 LeftGrip { get; init; }
	public required Vector3 RightGrip { get; init; }
	/// <summary>How far a wheel's space reaches to either side, in inches: past the hub and sprocket, but not to the frame.</summary>
	public float WheelHalfWidth { get; init; } = 4.5f;
	/// <summary>Center of the pedal cranks, or null for a bike without pedals.</summary>
	public Vector3? CrankCenter { get; init; }
	/// <summary>Boxes of what turns with the cranks.</summary>
	public BBox[] Cranks { get; init; } = [];
	/// <summary>Boxes of the pedals, the left one first.</summary>
	public BBox[] Pedals { get; init; } = [];
	/// <summary>Degrees that the cranks are turned forward from their place in the game's model while nobody pedals.</summary>
	public float CrankRestAngle { get; init; }
	public FoldedPart[] FoldedParts { get; init; } = [];
	/// <summary>Boxes of tires that end where the body hides them in the game's model. The missing half is added.</summary>
	public BBox[] HalfTires { get; init; } = [];
	/// <summary>Damage of the explosion of the fuel.</summary>
	public float BlastDamage { get; init; }
	/// <summary>In inches.</summary>
	public float BlastRadius { get; init; }

	internal const string FrontWheelBone = "front_wheel";
	internal const string RearWheelBone = "rear_wheel";
	internal const string CrankBone = "crank";

	/// <summary>Name of a pedal's bone. Side 0 is left, and side 1 is right.</summary>
	internal static string PedalBone( int side ) => side == 0 ? "crank_pedal_l" : "crank_pedal_r";

	/// <summary>Center of a pedal in the game's model.</summary>
	public Vector3 PedalCenter( int side ) => Pedals[side].Center;

	/// <summary>The bones of the bike's model, with those of the four invisible wheels that the Sandbox game's vehicle needs.</summary>
	public VehicleShape.Bone[] BuildBones( VehicleShape shape )
	{
		const string Body = VehicleShape.BodyBone;
		var bones = new List<VehicleShape.Bone>
		{
			new( Body, null, Transform.Zero ),
			new( VehicleShape.SteeringWheelBone, Body, new( SteeringHead ) ),
			new( FrontWheelBone, VehicleShape.SteeringWheelBone, new( shape.FrontWheel.WithY( 0 ) ) ),
			new( RearWheelBone, Body, new( shape.RearWheel.WithY( 0 ) ) )
		};
		shape.AddWheelBones( bones );
		if ( CrankCenter is { } crank && Pedals.Length == 2 )
		{
			bones.Add( new( CrankBone, Body, new( crank ) ) );
			for ( var side = 0; side < 2; side++ )
				bones.Add( new( PedalBone( side ), CrankBone, new( PedalCenter( side ) ) ) );
		}
		return [.. bones];
	}

	public VehicleShape.Disc WheelSpace( VehicleShape shape, bool isFront ) => new(
		isFront ? FrontWheelBone : RearWheelBone,
		(isFront ? shape.FrontWheel : shape.RearWheel).WithY( 0 ),
		Vector3.Left,
		shape.WheelRadius + 0.25f,
		WheelHalfWidth );
}
