using System;

namespace Source1.Mcv;

/// <summary>
/// A gun out in the open, on a post or a ring. All places are those on the vehicle while the gun points ahead, unless they say otherwise.
/// </summary>
internal sealed record MountShape
{
	/// <summary>Path of the finished model of the gun in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>The game's model that the gun is in. Without one, the gun is in the vehicle's first piece, and is cut out of it.</summary>
	public VehicleShape.Piece? Piece { get; init; }
	/// <summary>Degrees to the left of ahead that the gun points in the game's model, and until somebody takes it.</summary>
	public float Facing { get; init; }
	/// <summary>Center of what the gun turns on.</summary>
	public required Vector3 Axis { get; init; }
	/// <summary>Point that the gun goes up and down about. It is as far to the side as the barrel.</summary>
	public required Vector3 Trunnion { get; init; }
	/// <summary>End of the gun's barrel.</summary>
	public required Vector3 Muzzle { get; init; }
	/// <summary>End of the barrel of a second gun next to this one.</summary>
	public Vector3 BesideMuzzle { get; init; }
	/// <summary>End of the other barrel, for two that fire in turn. They go up and down about a point between them.</summary>
	public Vector3? OtherMuzzle { get; init; }
	/// <summary>
	/// Boxes in the game's model. Parts that lie wholly in one of them go up and down with the gun. What is in none of the boxes stands
	/// still.
	/// </summary>
	public required BBox[] Tilting { get; init; }
	/// <summary>Boxes in the game's model. Parts that lie wholly in one of them only turn with the gun.</summary>
	public BBox[] Turning { get; init; } = [];
	/// <summary>Boxes of the parts that slide back with a shot, out of those that go up and down.</summary>
	public BBox[] Sliding { get; init; } = [];
	/// <summary>
	/// Degrees up that the game's model has the gun. The gun is brought down level about <see cref="Trunnion"/>. The boxes of what tilts
	/// and slides are then where those parts are once the gun is level.
	/// </summary>
	public float Raised { get; init; }
	/// <summary>Missiles that leave the launcher one after another.</summary>
	public MissileShape Missiles { get; init; }
	/// <summary>Boxes in the game's model of a rod that slides ahead and back as the gun goes up and down.</summary>
	public BBox[] Following { get; init; } = [];
	/// <summary>Point on the level gun that the end of this rod keeps to.</summary>
	public Vector3 SlidingEnd { get; init; }
	/// <summary>Box in the game's model of a strut that holds the gun up. The lower end of the strut only turns.</summary>
	public BBox Strut { get; init; }
	/// <summary>
	/// Other models that go up and down with the gun, such as a better gun in place of the one that was made with the vehicle.
	/// </summary>
	public VehicleShape.Piece[] Added { get; init; } = [];
	/// <summary>Other models that only turn with the gun.</summary>
	public VehicleShape.Piece[] AddedTurning { get; init; } = [];
	/// <summary>Where the gunner's left hand goes. It tilts with the gun.</summary>
	public required Vector3 LeftHand { get; init; }
	/// <summary>Where the gunner's right hand goes. It tilts with the gun.</summary>
	public required Vector3 RightHand { get; init; }
	/// <summary>Where the gun throws out its empty cases.</summary>
	public Vector3 Ejector { get; init; }
	/// <summary>Boxes of steel that turn with the gun and keep shots away from whoever is behind them.</summary>
	public BBox[] Shields { get; init; } = [];

	/// <summary>Names of the bones of the gun's model.</summary>
	internal const string Turn = "turn", Tilt = "tilt", Barrel = "slide", Rod = "rod";
	/// <summary>Numbers in <see cref="Bones"/> of <see cref="Turn"/> and <see cref="Tilt"/>.</summary>
	internal const byte TurnNumber = 1, TiltNumber = 2;

	/// <summary>The bones of the gun's model. Each rests at the point that it turns about.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ),
		new( Turn, VehicleShape.Body, new( Axis ) ),
		new( Tilt, Turn, new( Trunnion ) ),
		.. VehicleShape.BeltBones( Added, Tilt, Trunnion ),
		.. Sliding.Length > 0 ? new VehicleShape.Bone[] { new( Barrel, Tilt, new( Trunnion ) ) } : [],
		.. Following.Length > 0 ? new VehicleShape.Bone[] { new( Rod, Turn, new( Trunnion ) ) } : []
	];

	/// <summary>What <see cref="BoneOf( BBox, BBox )"/> says of a part that goes with a missile and not with a bone.</summary>
	internal const byte Missile = 250;

	byte NumberOf( string bone ) => (byte)Array.FindIndex( Bones, other => other.Name == bone );

	/// <summary>Number in <see cref="Bones"/> of the bone that a part of the game's model goes with.</summary>
	public byte BoneOf( BBox part )
	{
		if ( Raised == 0 && Sliding.Any( box => box.Contains( part ) ) ) return NumberOf( Barrel );
		if ( Tilting.Append( Strut ).Any( box => box.Contains( part ) ) ) return TiltNumber;
		return Turning.Any( box => box.Contains( part ) ) ? TurnNumber : (byte)0;
	}

	/// <summary>Number of the bone that a part goes with, for a gun that the game's model has raised.</summary>
	/// <param name="part">Where the part is in the game's model.</param>
	/// <param name="level">Where the part is once the gun is level.</param>
	public byte BoneOf( BBox part, BBox level )
	{
		if ( Raised == 0 ) return BoneOf( part );
		if ( Missiles?.IndexOf( level ) >= 0 ) return Missile;
		if ( Following.Any( box => box.Contains( part ) ) ) return NumberOf( Rod );
		if ( Sliding.Any( box => box.Contains( level ) ) ) return NumberOf( Barrel );
		if ( Tilting.Any( box => box.Contains( level ) ) ) return TiltNumber;
		return Turning.Any( box => box.Contains( part ) ) ? TurnNumber : (byte)0;
	}

	/// <summary>Where a point of what goes up and down is once the gun is level.</summary>
	public Vector3 Levelled( Vector3 point ) => Trunnion + Rotation.FromPitch( Raised ) * (point - Trunnion);

	/// <summary>
	/// Whether a part of the collision goes somewhere else when the gun turns. A part that is round about the middle stays where it is.
	/// </summary>
	public bool Swings( BBox hull )
	{
		if ( Raised != 0 && Tilting.Any( box => box.Contains( Levelled( hull.Center ) ) ) ) return true;
		return Tilting.Concat( Turning ).Any( box => box.Contains( hull.Center ) ) && (hull.Center - Axis).WithZ( 0 ).Length > 4;
	}
}

/// <summary>Missiles that are all alike, on rails side by side, in the model of their launcher.</summary>
internal sealed record MissileShape
{
	/// <summary>Path of the finished model of one missile in the mount. It points ahead, with its nose at the origin.</summary>
	public required string Path { get; init; }
	/// <summary>Tips of the missiles' noses once the launcher is level.</summary>
	public required Vector3[] Tips { get; init; }
	/// <summary>
	/// Box around one missile, seen from the tip of its nose. Parts that lie wholly in it are the missile, except for those in
	/// <see cref="Rails"/> and <see cref="Others"/>.
	/// </summary>
	public required BBox Box { get; init; }
	/// <summary>Boxes of parts that aren't the missile, seen from the tip of its nose.</summary>
	public BBox[] Rails { get; init; } = [];
	/// <summary>Boxes of parts that aren't a missile, by where they are on the level launcher.</summary>
	public BBox[] Others { get; init; } = [];

	/// <summary>
	/// Number of the missile that a part of the launcher goes with, or -1 if none, by where the part is once the launcher is level.
	/// </summary>
	public int IndexOf( BBox level )
	{
		if ( Others.Any( box => box.Contains( level ) ) ) return -1;
		return Array.FindIndex( Tips, tip =>
			Box.Contains( level.Translate( -tip ) ) && !Rails.Any( rail => rail.Contains( level.Translate( -tip ) ) ) );
	}
}
