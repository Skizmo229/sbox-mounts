using System;

namespace Source1.Mcv;

/// <summary>The rear half of a cyclo, which its rider sits on. It is in the vehicle's first piece, and is cut out of it.</summary>
internal sealed record CycleShape
{
	/// <summary>Path of the finished model of this half in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>Parts that lie wholly in one of these boxes are part of this half.</summary>
	public required BBox[] Parts { get; init; }
	/// <summary>Point on the axle of the platform that this half swings about.</summary>
	public required Vector3 Pivot { get; init; }
	/// <summary>Center of its wheel.</summary>
	public required Vector3 Hub { get; init; }
	/// <summary>Radius of its wheel in inches.</summary>
	public required float Radius { get; init; }
	/// <summary>How far the hub of its wheel reaches to either side, in inches.</summary>
	public required float HalfWidth { get; init; }
	/// <summary>Center of the pedal cranks.</summary>
	public required Vector3 Crank { get; init; }
	/// <summary>Parts that lie wholly in one of these boxes turn with the cranks.</summary>
	public required BBox[] Cranks { get; init; }
	/// <summary>Boxes that the pedals lie wholly in, the left one first.</summary>
	public required BBox[] Pedals { get; init; }
	/// <summary>How many times the cranks go around for each turn of the wheel.</summary>
	public required float CrankRatio { get; init; }
	/// <summary>Where the rider's left hand holds the platform. The right one mirrors it.</summary>
	public required Vector3 LeftGrip { get; init; }

	/// <summary>Names of the bones of the frame, the wheel and the cranks.</summary>
	internal const string Frame = "cycle_frame", Wheel = "cycle_wheel", CrankBone = "cycle_crank";
	/// <summary>Names of the bones of the pedals, the left one first.</summary>
	internal static readonly string[] PedalBones = ["cycle_pedal_l", "cycle_pedal_r"];

	/// <summary>The bones of the model.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ),
		new( Frame, VehicleShape.Body, new( Pivot ) ),
		new( Wheel, Frame, new( Hub ) ),
		new( CrankBone, Frame, new( Crank ) ),
		new( PedalBones[0], CrankBone, new( Pedals[0].Center ) ),
		new( PedalBones[1], CrankBone, new( Pedals[1].Center ) )
	];

	/// <summary>Number in <see cref="Bones"/> of the bone that a part of the model goes with.</summary>
	public byte BoneOf( BBox part )
	{
		if ( Array.FindIndex( Pedals, box => box.Contains( part ) ) is >= 0 and var side ) return (byte)(4 + side);
		if ( Cranks.Any( box => box.Contains( part ) ) ) return 3;
		if ( IsOfWheel( part ) ) return 2;
		return Parts.Any( box => box.Contains( part ) ) ? (byte)1 : (byte)0;
	}

	/// <summary>
	/// Whether a part belongs to the wheel. Its box has to lie in the box around the wheel, and only its center in the wheel's round space:
	/// the corners of the box around a spoke can be further out than the tire. No part of the frame is that near to the wheel's center.
	/// </summary>
	bool IsOfWheel( BBox part )
	{
		var space = new VehicleShape.Round( Wheel, Hub, Vector3.Left, Radius, HalfWidth );
		return space.Contains( part.Center )
			&& part.Mins.y >= -HalfWidth && part.Maxs.y <= HalfWidth
			&& part.Mins.x >= Hub.x - Radius && part.Maxs.x <= Hub.x + Radius
			&& part.Mins.z >= Hub.z - Radius && part.Maxs.z <= Hub.z + Radius;
	}
}
