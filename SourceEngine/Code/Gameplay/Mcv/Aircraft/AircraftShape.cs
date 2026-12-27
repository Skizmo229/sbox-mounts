namespace Source1.Mcv;

/// <summary>
/// The model of an aircraft for an addon to fly: pointing ahead along x, standing on the ground, with a bone for all that turns and nothing
/// solid where that is. How it flies and where people sit is up to the addon.
/// </summary>
internal sealed record AircraftShape
{
	/// <summary>Name of the part that is left when all of <see cref="BreakawayParts"/> are cut out.</summary>
	internal const string RemainderPart = "body";

	/// <summary>
	/// The model files, and how they are turned and moved. Of the rest of a vehicle's shape, only mass, collision and excluded boxes are
	/// used.
	/// </summary>
	public required VehicleShape Airframe { get; init; }
	/// <summary>Rotors, propellers and wheels.</summary>
	public required SpinningPart[] SpinningParts { get; init; }
	/// <summary>
	/// The parts that the aircraft can come apart into. Each is cut out of what the parts before it leave, and has a model of its own with
	/// the bones of the whole aircraft, so that all of them fit together.
	/// </summary>
	public BreakawayPart[] BreakawayParts { get; init; } = [];

	/// <summary>A rotor, a propeller or a wheel.</summary>
	/// <param name="Hub">The point that it turns about.</param>
	/// <param name="Boxes">Whatever lies wholly in one of these turns with it.</param>
	public readonly record struct SpinningPart( string Bone, Vector3 Hub, params BBox[] Boxes );

	/// <summary>What lies in a box, of all that goes with one bone.</summary>
	/// <param name="Name">The end of its model's name.</param>
	/// <param name="Bone">Name of the bone, or null for the body.</param>
	/// <param name="Box">Null for all that goes with the bone.</param>
	public readonly record struct BreakawayPart( string Name, string Bone, BBox? Box = null );

	/// <summary>The body, and after it one bone for each spinning part.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.BodyBone, null, Transform.Zero ),
		.. SpinningParts.Select( part => new VehicleShape.Bone( part.Bone, VehicleShape.BodyBone, new( part.Hub ) ) )
	];

	/// <summary>Number in <see cref="Bones"/> of the bone that a piece of the model with these bounds goes with.</summary>
	public byte FindBoneIndex( BBox bounds ) =>
		(byte)(System.Array.FindIndex( SpinningParts, spinning => spinning.Boxes.Any( box => box.Contains( bounds ) ) ) + 1);

	/// <summary>Path of a breakaway part's model in the mount.</summary>
	public string GetPartPath( string partName )
	{
		var folder = System.IO.Path.GetDirectoryName( Airframe.Path )?.Replace( '\\', '/' );
		return $"{folder}/parts/{System.IO.Path.GetFileNameWithoutExtension( Airframe.Path )}_{partName}.mdl";
	}
}
