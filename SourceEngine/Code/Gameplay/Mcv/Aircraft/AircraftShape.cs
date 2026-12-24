namespace Source1.Mcv;

/// <summary>
/// An aircraft that somebody else's code can fly. The mount only makes its model: pointing ahead along x, standing on the ground, with a
/// bone for all that turns round and nothing solid where that is. How the aircraft flies, what is in it and where people sit is up to
/// whoever uses it.
/// </summary>
internal sealed record AircraftShape
{
	/// <summary>
	/// Where all of the aircraft's model comes from, as for a vehicle. Only the pieces, how they are turned and moved, and the weight and
	/// collision are used.
	/// </summary>
	public required VehicleShape Whole { get; init; }
	/// <summary>All that turns round: rotors, propellers and wheels.</summary>
	public required Rotor[] Rotors { get; init; }

	/// <summary>A rotor, a propeller or a wheel.</summary>
	/// <param name="Bone">The name of its bone.</param>
	/// <param name="Hub">Its middle.</param>
	/// <param name="Boxes">What goes round with it: all that lies wholly in one of these.</param>
	public readonly record struct Rotor( string Bone, Vector3 Hub, params BBox[] Boxes );

	/// <summary>
	/// The parts that the aircraft can come apart into, for whoever wants that. Each has a model of its own, with the same bones, so that
	/// they all fit together. Each is cut out of what the parts before it leave, and what is left in the end is one more part.
	/// </summary>
	public Part[] Parts { get; init; } = [];

	/// <summary>A part that the aircraft can come apart into: what lies in a box, of all that goes with one bone.</summary>
	/// <param name="Name">What the part is called in the name of its model.</param>
	/// <param name="Bone">The bone, or null for the body.</param>
	/// <param name="Box">The box, or null for all that goes with the bone.</param>
	public readonly record struct Part( string Name, string Bone, BBox? Box = null );

	/// <summary>The name of the part that is left in the end.</summary>
	internal const string Rest = "body";

	/// <summary>Where the model of a part is in the mount.</summary>
	public string PathOf( string part )
	{
		var folder = System.IO.Path.GetDirectoryName( Whole.Path )?.Replace( '\\', '/' );
		return $"{folder}/parts/{System.IO.Path.GetFileNameWithoutExtension( Whole.Path )}_{part}.mdl";
	}

	/// <summary>The body, and after it one bone for each of the rotors.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ),
		.. Rotors.Select( rotor => new VehicleShape.Bone( rotor.Bone, VehicleShape.Body, new( rotor.Hub ) ) )
	];

	/// <summary>Which of the bones a piece of the model goes with, by the box around the piece. 0 is the body.</summary>
	public byte BoneOf( BBox part ) =>
		(byte)(System.Array.FindIndex( Rotors, rotor => rotor.Boxes.Any( box => box.Contains( part ) ) ) + 1);
}
