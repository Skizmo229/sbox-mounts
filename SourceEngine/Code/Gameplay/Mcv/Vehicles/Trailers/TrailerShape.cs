using System;

namespace Source1.Mcv;

/// <summary>
/// How a trailer or a towed gun is towed. Its wheels are the front and rear wheels of the <see cref="VehicleShape"/>, which are the same
/// for a single axle.
/// </summary>
internal sealed record TrailerShape
{
	/// <summary>The ring at the end of the drawbar, or the kingpin of a semi-trailer.</summary>
	public required Vector3 TowEye { get; init; }
	/// <summary>Whether this is a semi-trailer, whose front rests on a tractor.</summary>
	public bool IsSemi { get; init; }
	/// <summary>Whether nothing tows it and it has no wheels, such as a gun in a fixed position.</summary>
	public bool IsFixed { get; init; }
	/// <summary>Height of <see cref="TowEye"/> above the ground while towed, in inches. 0 if it is the same as when parked.</summary>
	public float TowHeight { get; init; }
	/// <summary>The legs of a gun, which are spread while it stands and folded while it is towed.</summary>
	public FoldingLeg[] Legs { get; init; } = [];
	/// <summary>Mount path of the finished legs.</summary>
	public string LegsPath { get; init; }
	/// <summary>Points where the legs stand on the ground.</summary>
	public Vector3[] Feet { get; init; } = [];

	/// <summary>A leg that folds.</summary>
	/// <param name="Box">Parts of the model that lie wholly in this box are the leg.</param>
	/// <param name="Hinge">Point that the leg turns about.</param>
	/// <param name="Degrees">How far it turns to fold.</param>
	/// <param name="Raise">How far it goes up as it folds, in inches.</param>
	public readonly record struct FoldingLeg( BBox Box, Vector3 Hinge, Vector3 Axis, float Degrees, float Raise = 0 )
	{
		public FoldingLeg Mirrored => new( Boxes.Mirror( Box ), Hinge.WithY( -Hinge.y ), Axis, -Degrees, Raise );
	}

	internal static string LegBone( int leg ) => $"leg_{leg + 1}";
	public VehicleShape.Bone[] LegBones =>
	[
		new( VehicleShape.BodyBone, null, Transform.Zero ),
		.. Legs.Select( ( leg, i ) => new VehicleShape.Bone( LegBone( i ), VehicleShape.BodyBone, new( leg.Hinge ) ) )
	];
	/// <summary>Index in <see cref="LegBones"/> of the bone that a part of the model goes with.</summary>
	public byte FindLegBoneIndex( BBox part ) => (byte)(Array.FindIndex( Legs, leg => leg.Box.Contains( part ) ) + 1);

	/// <summary>Mount path of a finished drawbar that swings. Null if the drawbar is part of the frame.</summary>
	public string DrawbarPath { get; init; }
	/// <summary>Parts of the model that lie wholly in this box are the drawbar.</summary>
	public BBox DrawbarBox { get; init; }
	/// <summary>Point that the drawbar swings about.</summary>
	public Vector3 DrawbarPivot { get; init; }

	internal const string DrawbarBone = "drawbar";
	public VehicleShape.Bone[] DrawbarBones =>
	[
		new( VehicleShape.BodyBone, null, Transform.Zero ),
		new( DrawbarBone, VehicleShape.BodyBone, new( DrawbarPivot ) )
	];
	/// <summary>Index in <see cref="DrawbarBones"/> of the bone that a part of the model goes with.</summary>
	public byte FindDrawbarBoneIndex( BBox part ) => DrawbarPath is not null && DrawbarBox.Contains( part ) ? (byte)1 : (byte)0;
}
