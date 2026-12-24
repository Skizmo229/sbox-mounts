namespace Source1.Mcv;

/// <summary>
/// The frame of a vehicle with two wheels in a line. All places are those on the vehicle, as in <see cref="VehicleShape"/>. The wheels are
/// in the middle, as far ahead and as high as the shape's front and rear wheel. How far to the side those are is how far to either side of
/// the bike's wheels the Sandbox game's vehicle touches the ground, which it does at two points for each of them.
/// </summary>
internal sealed record BikeShape
{
	/// <summary>A part that the game's model has somewhere else than it should be for riding, such as a stand that is down.</summary>
	/// <param name="Box">Parts that lie wholly in this box are turned.</param>
	/// <param name="Pivot">Point that they are turned about.</param>
	/// <param name="Axis">Direction of the axis through the pivot.</param>
	/// <param name="Degrees">Degrees that they are turned.</param>
	public readonly record struct Fold( BBox Box, Vector3 Pivot, Vector3 Axis, float Degrees );

	/// <summary>A point on the steering axis, which the handlebars, the fork and the front wheel turn about.</summary>
	public required Vector3 Head { get; init; }
	/// <summary>Direction of the steering axis, going up.</summary>
	public required Vector3 HeadAxis { get; init; }
	/// <summary>
	/// Boxes of what turns with the handlebars: the fork, its mudguard and lamp, and the bars themselves. A part has to lie wholly in one.
	/// </summary>
	public required BBox[] Fork { get; init; }
	/// <summary>Where the left hand holds the handlebars.</summary>
	public required Vector3 LeftGrip { get; init; }
	/// <summary>Where the right hand holds the handlebars.</summary>
	public required Vector3 RightGrip { get; init; }
	/// <summary>
	/// How far the space of a tire reaches to either side, in inches. It takes in the hub and the sprocket, but not the frame beside them.
	/// </summary>
	public float HalfWidth { get; init; } = 4.5f;
	/// <summary>Center of the pedal cranks, for a bike that has them.</summary>
	public Vector3? Crank { get; init; }
	/// <summary>Boxes of what turns with the cranks. The pedals stay level.</summary>
	public BBox[] Cranks { get; init; } = [];
	/// <summary>Boxes of the left pedal and the right one.</summary>
	public BBox[] Pedals { get; init; } = [];
	/// <summary>Degrees that the cranks are turned forward from where the game's model has them while nobody pedals.</summary>
	public float CrankTurn { get; init; }
	/// <summary>The parts that have to be put where they belong for riding.</summary>
	public Fold[] Folded { get; init; } = [];
	/// <summary>
	/// Boxes of tires that the game's model only has the lower part of, because the rest is hidden in the body. The upper part is added, so
	/// that the tire can turn.
	/// </summary>
	public BBox[] Halves { get; init; } = [];
	/// <summary>Damage of the blast when the fuel blows up.</summary>
	public float Blast { get; init; }
	/// <summary>How far that blast reaches, in inches.</summary>
	public float BlastRadius { get; init; }

	/// <summary>Names of the bones of the wheels and the cranks.</summary>
	internal const string FrontWheel = "front_wheel", RearWheel = "rear_wheel", CrankBone = "crank";

	/// <summary>Name of a pedal's bone. Side 0 is the left one, and side 1 the right one.</summary>
	internal static string PedalBone( int side ) => side == 0 ? "crank_pedal_l" : "crank_pedal_r";

	/// <summary>Center of a pedal in the game's model.</summary>
	public Vector3 Pedal( int side ) => Pedals[side].Center;

	/// <summary>
	/// The bones of the bike's model: the wheels, the fork and the cranks, and those of the four wheels that the Sandbox game's vehicle
	/// needs, which carry nothing to see.
	/// </summary>
	public VehicleShape.Bone[] Bones( VehicleShape shape )
	{
		const string Body = VehicleShape.Body;
		var bones = new List<VehicleShape.Bone>
		{
			new( Body, null, Transform.Zero ),
			new( VehicleShape.Steering, Body, new( Head ) ),
			new( FrontWheel, VehicleShape.Steering, new( shape.FrontWheel.WithY( 0 ) ) ),
			new( RearWheel, Body, new( shape.RearWheel.WithY( 0 ) ) )
		};
		shape.AddWheelBones( bones );
		if ( Crank is { } crank && Pedals.Length == 2 )
		{
			bones.Add( new( CrankBone, Body, new( crank ) ) );
			for ( var side = 0; side < 2; side++ )
				bones.Add( new( PedalBone( side ), CrankBone, new( Pedal( side ) ) ) );
		}
		return [.. bones];
	}

	/// <summary>The space that a tire turns in, with its hub.</summary>
	public VehicleShape.Round Wheel( VehicleShape shape, bool isFront ) => new(
		isFront ? FrontWheel : RearWheel,
		(isFront ? shape.FrontWheel : shape.RearWheel).WithY( 0 ),
		Vector3.Left,
		shape.WheelRadius + 0.25f,
		HalfWidth );
}
