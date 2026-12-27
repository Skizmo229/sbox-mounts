namespace Source1.Mcv;

/// <summary>The mast and the forks of a forklift. They are lowered in the vehicle's first piece, and are cut out of it.</summary>
internal sealed record LiftShape
{
	/// <summary>Mount path of the finished mast and forks.</summary>
	public required string Path { get; init; }
	/// <summary>Parts of the model that lie wholly in one of these boxes go up with the forks.</summary>
	public required BBox[] Forks { get; init; }
	/// <summary>Parts that lie wholly in one of these boxes go up half as far, with the inner mast.</summary>
	public required BBox[] Mast { get; init; }
	/// <summary>How far the forks go up, in inches.</summary>
	public required float MaxHeight { get; init; }
	/// <summary>Collision of the forks: first the tines, which lie under a load, and last the frame behind it.</summary>
	public required BBox[] Solids { get; init; }

	internal const string ForkBone = "forks";
	internal const string MastBone = "inner_mast";

	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.BodyBone, null, Transform.Zero ),
		new( ForkBone, VehicleShape.BodyBone, new( Forks[0].Center ) ),
		new( MastBone, VehicleShape.BodyBone, new( Mast[0].Center ) )
	];

	/// <summary>Index in <see cref="Bones"/> of the bone that a part of the model goes with.</summary>
	public byte FindBoneIndex( BBox part )
	{
		if ( Forks.Any( box => box.Contains( part ) ) ) return 1;
		return Mast.Any( box => box.Contains( part ) ) ? (byte)2 : (byte)0;
	}
}
