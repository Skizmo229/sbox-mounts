using System;

namespace Source1.Mcv;

/// <summary>
/// A gun out in the open, on a post or a ring. Positions are those on the vehicle while the gun points ahead, unless they say otherwise.
/// Parts of the game's model are told apart by boxes: whatever lies wholly in one moves with it.
/// </summary>
internal sealed record MountShape
{
	internal const string TraverseBone = "turn";
	internal const string ElevationBone = "tilt";
	internal const string BarrelBone = "slide";
	internal const string RodBone = "rod";
	/// <summary>Index of <see cref="TraverseBone"/> in <see cref="Bones"/>.</summary>
	internal const byte TraverseBoneIndex = 1;
	/// <summary>Index of <see cref="ElevationBone"/> in <see cref="Bones"/>.</summary>
	internal const byte ElevationBoneIndex = 2;
	/// <summary>In place of a bone's index, for parts that are a missile.</summary>
	internal const byte MissileMarker = 250;

	/// <summary>Path of the finished model of the gun in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>The game's model that has the gun. Without one, the gun is in the vehicle's body, and is cut out of it.</summary>
	public VehicleShape.Piece? Piece { get; init; }
	/// <summary>Yaw of the gun in the game's model, and until somebody aims it.</summary>
	public float ModelYaw { get; init; }
	/// <summary>
	/// Pitch of the gun in the game's model. If it isn't 0, the gun is brought down level about the trunnion, and
	/// <see cref="ElevatingParts"/> and <see cref="RecoilingParts"/> are where the parts are then.
	/// </summary>
	public float ModelPitch { get; init; }
	/// <summary>Center of what the gun turns on.</summary>
	public required Vector3 Pivot { get; init; }
	/// <summary>Point that the gun goes up and down about. Its y is that of the barrel.</summary>
	public required Vector3 Trunnion { get; init; }
	/// <summary>End of the barrel.</summary>
	public required Vector3 Muzzle { get; init; }
	/// <summary>End of the barrel of a gun that is mounted beside this one.</summary>
	public Vector3 CoaxialMuzzle { get; init; }
	/// <summary>End of the second of two barrels that fire in turn. The trunnion is then between them.</summary>
	public Vector3? SecondMuzzle { get; init; }

	/// <summary>Boxes in the game's model of what goes up and down with the gun. What is in no box stands still.</summary>
	public required BBox[] ElevatingParts { get; init; }
	/// <summary>Boxes in the game's model of what only turns with the gun.</summary>
	public BBox[] TraversingParts { get; init; } = [];
	/// <summary>Boxes of what slides back with a shot, out of the elevating parts.</summary>
	public BBox[] RecoilingParts { get; init; } = [];
	/// <summary>
	/// Boxes in the game's model of a rod that slides ahead and back as the gun goes up and down. Only with a <see cref="ModelPitch"/>.
	/// </summary>
	public BBox[] RodParts { get; init; } = [];
	/// <summary>Point on the level gun that the end of the rod keeps to.</summary>
	public Vector3 RodAttachment { get; init; }
	/// <summary>
	/// Box in the game's model of a strut that holds the gun up. Its lower end only turns. Only without a <see cref="ModelPitch"/>.
	/// </summary>
	public BBox Strut { get; init; }
	/// <summary>Missiles that leave the launcher one after another. Only with a <see cref="ModelPitch"/>.</summary>
	public MissileShape Missiles { get; init; }

	/// <summary>Added models that go up and down with the gun, such as a better gun in place of the one in the vehicle's model.</summary>
	public VehicleShape.Piece[] ElevatingPieces { get; init; } = [];
	/// <summary>Added models that only turn with the gun.</summary>
	public VehicleShape.Piece[] TraversingPieces { get; init; } = [];
	/// <summary>Grips for the gunner's hands, on the level gun.</summary>
	public required Vector3 LeftHand { get; init; }
	public required Vector3 RightHand { get; init; }
	/// <summary>Where the empty cases come out.</summary>
	public Vector3 Ejector { get; init; }
	/// <summary>Boxes of armor that turns with the gun and stops shots.</summary>
	public BBox[] Shields { get; init; } = [];

	/// <summary>The bones of the gun's model. Each rests at the point that it turns about.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.BodyBone, null, Transform.Zero ),
		new( TraverseBone, VehicleShape.BodyBone, new( Pivot ) ),
		new( ElevationBone, TraverseBone, new( Trunnion ) ),
		.. VehicleShape.GetBeltBones( ElevatingPieces, ElevationBone, Trunnion ),
		.. RecoilingParts.Length > 0 ? new VehicleShape.Bone[] { new( BarrelBone, ElevationBone, new( Trunnion ) ) } : [],
		.. RodParts.Length > 0 ? new VehicleShape.Bone[] { new( RodBone, TraverseBone, new( Trunnion ) ) } : []
	];

	byte IndexOfBone( string bone ) => (byte)Array.FindIndex( Bones, other => other.Name == bone );

	/// <summary>Index in <see cref="Bones"/> of the bone that a part of the game's model goes with.</summary>
	public byte FindBoneIndex( BBox part )
	{
		if ( ModelPitch == 0 && RecoilingParts.Any( box => box.Contains( part ) ) ) return IndexOfBone( BarrelBone );
		if ( ElevatingParts.Append( Strut ).Any( box => box.Contains( part ) ) ) return ElevationBoneIndex;
		return TraversingParts.Any( box => box.Contains( part ) ) ? TraverseBoneIndex : (byte)0;
	}

	/// <summary>The same for a gun with a <see cref="ModelPitch"/>.</summary>
	/// <param name="part">Box around the part in the game's model.</param>
	/// <param name="level">Box around the part once the gun is level.</param>
	public byte FindBoneIndex( BBox part, BBox level )
	{
		if ( ModelPitch == 0 ) return FindBoneIndex( part );
		if ( Missiles?.IndexOf( level ) >= 0 ) return MissileMarker;
		if ( RodParts.Any( box => box.Contains( part ) ) ) return IndexOfBone( RodBone );
		if ( RecoilingParts.Any( box => box.Contains( level ) ) ) return IndexOfBone( BarrelBone );
		if ( ElevatingParts.Any( box => box.Contains( level ) ) ) return ElevationBoneIndex;
		return TraversingParts.Any( box => box.Contains( part ) ) ? TraverseBoneIndex : (byte)0;
	}

	/// <summary>Where a point of what elevates is once the gun is level.</summary>
	public Vector3 GetLevelPosition( Vector3 point ) => Trunnion + Rotation.FromPitch( ModelPitch ) * (point - Trunnion);

	/// <summary>
	/// Whether a part of the collision goes somewhere else when the gun turns. What is round about the pivot stays where it is.
	/// </summary>
	public bool MovesWithGun( BBox hull )
	{
		if ( ModelPitch != 0 && ElevatingParts.Any( box => box.Contains( GetLevelPosition( hull.Center ) ) ) ) return true;
		return ElevatingParts.Concat( TraversingParts ).Any( box => box.Contains( hull.Center ) )
			&& (hull.Center - Pivot).WithZ( 0 ).Length > 4;
	}
}
