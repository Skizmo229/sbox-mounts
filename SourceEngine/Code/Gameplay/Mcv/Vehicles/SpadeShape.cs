using System;

namespace Source1.Mcv;

/// <summary>
/// A spade at the back of a self-propelled gun that goes down into the ground, pushed by a cylinder on each side. It is raised in the
/// vehicle's first piece, and is cut out of it. The places of the cylinder and its rod are those on the left. The right ones mirror them.
/// </summary>
internal sealed record SpadeShape
{
	/// <summary>Path of the finished model of the spade in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>Parts that lie wholly in this box move with the blade, except for those in <see cref="Fixed"/>.</summary>
	public required BBox Moving { get; init; }
	/// <summary>Parts that lie wholly in one of these boxes stay on the body.</summary>
	public BBox[] Fixed { get; init; } = [];
	/// <summary>Box that the left cylinder lies wholly in.</summary>
	public required BBox Tube { get; init; }
	/// <summary>Box that the rod of the left cylinder lies wholly in.</summary>
	public required BBox Rod { get; init; }
	/// <summary>Point that the blade turns about.</summary>
	public required Vector3 Hinge { get; init; }
	/// <summary>Point that the left cylinder turns about.</summary>
	public required Vector3 Cylinder { get; init; }
	/// <summary>Point where the rod of the left cylinder is held on the raised blade.</summary>
	public required Vector3 Pin { get; init; }
	/// <summary>Degrees that the blade goes down.</summary>
	public required float Angle { get; init; }
	/// <summary>Where the edge of the blade is once it is down.</summary>
	public required Vector3 Edge { get; init; }
	/// <summary>Boxes of the raised spade that things run into.</summary>
	public required BBox[] Solids { get; init; }

	/// <summary>Name of the blade's bone.</summary>
	internal const string Blade = "spade";
	/// <summary>Names of the bones of the cylinders and of their rods, the left one first.</summary>
	internal static readonly string[] Tubes = ["spade_tube_l", "spade_tube_r"], Rods = ["spade_rod_l", "spade_rod_r"];

	/// <summary>The same box on the other side of the vehicle.</summary>
	static BBox Mirror( BBox box ) => new( box.Mins.WithY( -box.Maxs.y ), box.Maxs.WithY( -box.Mins.y ) );

	/// <summary>The bones of the spade's model. Each rests at the point that it turns about, and is turned as the vehicle is.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ),
		new( Blade, VehicleShape.Body, new( Hinge ) ),
		new( Tubes[0], VehicleShape.Body, new( Cylinder ) ),
		new( Tubes[1], VehicleShape.Body, new( Cylinder.WithY( -Cylinder.y ) ) ),
		new( Rods[0], VehicleShape.Body, new( Pin ) ),
		new( Rods[1], VehicleShape.Body, new( Pin.WithY( -Pin.y ) ) )
	];

	/// <summary>Number in <see cref="Bones"/> of the bone that a part of the model goes with.</summary>
	public byte BoneOf( BBox part )
	{
		// In the order of their bones, which come after those of the body and the blade.
		var cylinders = new[] { Tube, Mirror( Tube ), Rod, Mirror( Rod ) };
		if ( Array.FindIndex( cylinders, box => box.Contains( part ) ) is >= 0 and var i ) return (byte)(i + 2);
		return Moving.Contains( part ) && !Fixed.Any( box => box.Contains( part ) ) ? (byte)1 : (byte)0;
	}
}
