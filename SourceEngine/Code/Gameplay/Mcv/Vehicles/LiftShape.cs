namespace Source1.Mcv;

/// <summary>The mast and the forks of a forklift. They are all the way down in the vehicle's first piece, and are cut out of it.</summary>
internal sealed record LiftShape
{
	/// <summary>Path of the finished model of the mast and the forks in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>Parts that lie wholly in one of these boxes go up with the forks.</summary>
	public required BBox[] Forks { get; init; }
	/// <summary>Parts that lie wholly in one of these boxes go up half as far as the forks, with the inner mast.</summary>
	public required BBox[] Mast { get; init; }
	/// <summary>How far the forks go up, in inches.</summary>
	public required float Most { get; init; }
	/// <summary>Solid boxes of the forks: first the tines, which lie under a load, and last the frame behind it.</summary>
	public required BBox[] Solids { get; init; }

	/// <summary>Names of the bones of the forks and of the inner mast.</summary>
	internal const string ForkBone = "forks", MastBone = "inner_mast";

	/// <summary>The bones of the model.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ),
		new( ForkBone, VehicleShape.Body, new( Forks[0].Center ) ),
		new( MastBone, VehicleShape.Body, new( Mast[0].Center ) )
	];

	/// <summary>Number in <see cref="Bones"/> of the bone that a part of the model goes with.</summary>
	public byte BoneOf( BBox part )
	{
		if ( Forks.Any( box => box.Contains( part ) ) ) return 1;
		return Mast.Any( box => box.Contains( part ) ) ? (byte)2 : (byte)0;
	}
}
