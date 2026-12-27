using System;

namespace Source1.Mcv;

/// <summary>The rear half of a cyclo, a bicycle that pushes a passenger platform. It is cut out of the vehicle's first piece.</summary>
internal sealed record CycloShape
{
	/// <summary>Mount path of the finished rear half.</summary>
	public required string Path { get; init; }
	/// <summary>Parts of the model that lie wholly in one of these boxes are this half.</summary>
	public required BBox[] Parts { get; init; }
	/// <summary>Point on the platform's axle that this half swings about.</summary>
	public required Vector3 Pivot { get; init; }
	public required Vector3 WheelCenter { get; init; }
	/// <summary>In inches.</summary>
	public required float WheelRadius { get; init; }
	/// <summary>How far the hub reaches to either side, in inches.</summary>
	public required float WheelHalfWidth { get; init; }
	public required Vector3 CrankCenter { get; init; }
	/// <summary>Boxes of what turns with the cranks.</summary>
	public required BBox[] Cranks { get; init; }
	/// <summary>Boxes of the pedals, the left one first.</summary>
	public required BBox[] Pedals { get; init; }
	/// <summary>Turns of the cranks for each turn of the wheel.</summary>
	public required float CrankRatio { get; init; }
	/// <summary>Where the rider's left hand holds the platform. The right one mirrors it.</summary>
	public required Vector3 LeftGrip { get; init; }

	internal const string FrameBone = "cycle_frame";
	internal const string WheelBone = "cycle_wheel";
	internal const string CrankBone = "cycle_crank";
	internal static readonly string[] PedalBones = ["cycle_pedal_l", "cycle_pedal_r"];

	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.BodyBone, null, Transform.Zero ),
		new( FrameBone, VehicleShape.BodyBone, new( Pivot ) ),
		new( WheelBone, FrameBone, new( WheelCenter ) ),
		new( CrankBone, FrameBone, new( CrankCenter ) ),
		new( PedalBones[0], CrankBone, new( Pedals[0].Center ) ),
		new( PedalBones[1], CrankBone, new( Pedals[1].Center ) )
	];

	/// <summary>Index in <see cref="Bones"/> of the bone that a part of the model goes with.</summary>
	public byte FindBoneIndex( BBox part )
	{
		if ( Array.FindIndex( Pedals, box => box.Contains( part ) ) is >= 0 and var side ) return (byte)(4 + side);
		if ( Cranks.Any( box => box.Contains( part ) ) ) return 3;
		if ( IsWheelPart( part ) ) return 2;
		return Parts.Any( box => box.Contains( part ) ) ? (byte)1 : (byte)0;
	}

	/// <summary>
	/// Whether a part belongs to the wheel. Only its center has to lie in the wheel's round space, as the corners of a spoke's box can
	/// stick out. No part of the frame is that near to the wheel's center.
	/// </summary>
	bool IsWheelPart( BBox part )
	{
		var space = new VehicleShape.Disc( WheelBone, WheelCenter, Vector3.Left, WheelRadius, WheelHalfWidth );
		return space.Contains( part.Center )
			&& part.Mins.y >= -WheelHalfWidth && part.Maxs.y <= WheelHalfWidth
			&& part.Mins.x >= WheelCenter.x - WheelRadius && part.Maxs.x <= WheelCenter.x + WheelRadius
			&& part.Mins.z >= WheelCenter.z - WheelRadius && part.Maxs.z <= WheelCenter.z + WheelRadius;
	}
}
