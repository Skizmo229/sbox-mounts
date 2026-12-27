using System;

namespace Source1.Mcv;

/// <summary>
/// A recoil spade at the rear of a self-propelled gun, cut out of the vehicle's first piece, where it is raised. The cylinder and its rod
/// are those on the left. The right ones mirror them.
/// </summary>
internal sealed record SpadeShape
{
	/// <summary>Mount path of the finished spade.</summary>
	public required string Path { get; init; }
	/// <summary>Parts of the model that lie wholly in this box move with the blade, except for those in <see cref="Fixed"/>.</summary>
	public required BBox Moving { get; init; }
	/// <summary>Parts that lie wholly in one of these boxes stay on the body.</summary>
	public BBox[] Fixed { get; init; } = [];
	public required BBox CylinderBox { get; init; }
	public required BBox RodBox { get; init; }
	public required Vector3 Hinge { get; init; }
	/// <summary>Point that the left cylinder turns about.</summary>
	public required Vector3 CylinderPivot { get; init; }
	/// <summary>Point that joins the left rod to the raised blade.</summary>
	public required Vector3 RodPin { get; init; }
	/// <summary>Degrees that the blade turns down.</summary>
	public required float LoweredAngle { get; init; }
	/// <summary>Edge of the lowered blade.</summary>
	public required Vector3 LoweredEdge { get; init; }
	/// <summary>Boxes of the raised spade's collision.</summary>
	public required BBox[] Solids { get; init; }

	internal const string BladeBone = "spade";
	internal static readonly string[] CylinderBones = ["spade_tube_l", "spade_tube_r"];
	internal static readonly string[] RodBones = ["spade_rod_l", "spade_rod_r"];

	/// <summary>The bones of the model. Each rests at the point that it turns about, with the vehicle's rotation.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.BodyBone, null, Transform.Zero ),
		new( BladeBone, VehicleShape.BodyBone, new( Hinge ) ),
		new( CylinderBones[0], VehicleShape.BodyBone, new( CylinderPivot ) ),
		new( CylinderBones[1], VehicleShape.BodyBone, new( CylinderPivot.WithY( -CylinderPivot.y ) ) ),
		new( RodBones[0], VehicleShape.BodyBone, new( RodPin ) ),
		new( RodBones[1], VehicleShape.BodyBone, new( RodPin.WithY( -RodPin.y ) ) )
	];

	/// <summary>Index in <see cref="Bones"/> of the bone that a part of the model goes with.</summary>
	public byte FindBoneIndex( BBox part )
	{
		// In the order of Bones, after those of the body and the blade.
		var cylinders = new[] { CylinderBox, Boxes.Mirror( CylinderBox ), RodBox, Boxes.Mirror( RodBox ) };
		if ( Array.FindIndex( cylinders, box => box.Contains( part ) ) is >= 0 and var i ) return (byte)(i + 2);
		return Moving.Contains( part ) && !Fixed.Any( box => box.Contains( part ) ) ? (byte)1 : (byte)0;
	}
}
