using System;

namespace Source1.Mcv;

/// <summary>
/// How a trailer or a towed gun is towed. Its wheels are <see cref="VehicleShape.FrontWheel"/> and <see cref="VehicleShape.RearWheel"/>,
/// both the same for one with a single axle.
/// </summary>
internal sealed record TrailerShape
{
	/// <summary>The ring at the end of the drawbar, or the pin under the front of a semi-trailer.</summary>
	public required Vector3 Eye { get; init; }
	/// <summary>Whether the trailer is a semi-trailer, whose front lies on a tractor.</summary>
	public bool IsSemi { get; init; }
	/// <summary>Whether it only stands where it is put, on no wheels, and nothing tows it.</summary>
	public bool IsFixed { get; init; }
	/// <summary>
	/// Height of <see cref="Eye"/> above the ground while the trailer is towed, in inches. 0 if it is the same as while it stands alone.
	/// </summary>
	public float TowHeight { get; init; }
	/// <summary>The legs of a gun, which are out while it stands and folded while it is towed.</summary>
	public Fold[] Folds { get; init; } = [];
	/// <summary>Path of the finished model of the legs in the mount.</summary>
	public string FoldsPath { get; init; }
	/// <summary>Points where the legs stand on the ground.</summary>
	public Vector3[] Feet { get; init; } = [];

	/// <summary>A leg that folds.</summary>
	/// <param name="Box">Parts that lie wholly in this box are the leg.</param>
	/// <param name="Hinge">Point that the leg turns about.</param>
	/// <param name="Axis">Direction of the axis through the hinge.</param>
	/// <param name="Degrees">Degrees that the leg turns to fold.</param>
	/// <param name="Up">How far the leg goes up as it folds, in inches.</param>
	public readonly record struct Fold( BBox Box, Vector3 Hinge, Vector3 Axis, float Degrees, float Up = 0 )
	{
		/// <summary>The leg on the other side.</summary>
		public Fold Mirrored => new(
			new( Box.Mins.WithY( -Box.Maxs.y ), Box.Maxs.WithY( -Box.Mins.y ) ),
			Hinge.WithY( -Hinge.y ),
			Axis,
			-Degrees,
			Up );
	}

	/// <summary>Name of a leg's bone. Legs are counted from 0.</summary>
	internal static string FoldBone( int fold ) => $"leg_{fold + 1}";
	/// <summary>The bones of the legs' model.</summary>
	public VehicleShape.Bone[] FoldBones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ),
		.. Folds.Select( ( fold, i ) => new VehicleShape.Bone( FoldBone( i ), VehicleShape.Body, new( fold.Hinge ) ) )
	];
	/// <summary>Number in <see cref="FoldBones"/> of the bone that a part goes with.</summary>
	public byte FoldOf( BBox part ) => (byte)(Array.FindIndex( Folds, fold => fold.Box.Contains( part ) ) + 1);
	/// <summary>Path of the finished model of the drawbar in the mount, for a drawbar that swings by itself.</summary>
	public string Path { get; init; }
	/// <summary>Parts that lie wholly in this box are the drawbar.</summary>
	public BBox Drawbar { get; init; }
	/// <summary>Point that the drawbar swings about.</summary>
	public Vector3 Pivot { get; init; }

	/// <summary>Name of the drawbar's bone.</summary>
	internal const string DrawbarBone = "drawbar";
	/// <summary>The bones of the drawbar's model.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ),
		new( DrawbarBone, VehicleShape.Body, new( Pivot ) )
	];
	/// <summary>Number in <see cref="Bones"/> of the bone that a part goes with.</summary>
	public byte BoneOf( BBox part ) => Path is not null && Drawbar.Contains( part ) ? (byte)1 : (byte)0;
}
