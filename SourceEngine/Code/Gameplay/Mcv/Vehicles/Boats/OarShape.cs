namespace Source1.Mcv;

/// <summary>The oars of a rowboat. Side 0 is the left oar, and side 1 the right one.</summary>
/// <remarks>
/// The boat's model has no oars, so each is made of two of its other parts: a pole as the shaft and a plank as the blade. The rower stands
/// facing ahead with the oars crossed in front, so the right hand rows the left oar.
/// </remarks>
internal sealed record OarShape
{
	/// <summary>Mount path of the finished oar.</summary>
	public required string Path { get; init; }
	/// <summary>Box of the pole in the vehicle's first piece. It lies along the boat.</summary>
	public required BBox Shaft { get; init; }
	/// <summary>Box of the plank in the vehicle's first piece. It lies along the boat, and flat.</summary>
	public required BBox Blade { get; init; }
	/// <summary>The left thole, the point on the gunwale that the oar pivots on.</summary>
	public required Vector3 Thole { get; init; }
	/// <summary>
	/// Where the left oar is held in the middle of a stroke. The right one mirrors it, plus <see cref="RightHandOffset"/>.
	/// </summary>
	public required Vector3 Handle { get; init; }
	/// <summary>Moves the hand on the right oar back and down, so that the hands pass each other where the oars cross.</summary>
	public Vector3 RightHandOffset { get; init; } = new( -7, 0, -2 );
	/// <summary>Length of the shaft past the hand on the left oar, in inches.</summary>
	public float HandleOverhang { get; init; } = 4;

	/// <summary>Distance from the hand on an oar to its pivot, in inches.</summary>
	public float InboardLength( int side ) => (HandPosition( side ) - PivotPosition( side )).Length;
	public Vector3 PivotPosition( int side ) => side == 0 ? Thole : Thole.WithY( -Thole.y );
	public Vector3 HandPosition( int side ) => side == 0 ? Handle : Handle.WithY( -Handle.y ) + RightHandOffset;
	/// <summary>In inches.</summary>
	public float Length => Shaft.Size.x;
	public float PivotToHandleEnd => InboardLength( 0 ) + HandleOverhang;
	/// <summary>Distance from an oar's pivot to the center of its blade, in inches.</summary>
	public float PivotToBlade => Length - PivotToHandleEnd - Blade.Size.x / 2;

	/// <summary>
	/// Rotation of an oar in the middle of a stroke. x points along it to the tip, and z across its blade, which is on edge.
	/// </summary>
	public Rotation RestRotation( int side )
	{
		var along = (PivotPosition( side ) - HandPosition( side )).Normal;
		var across = along.Cross( Vector3.Forward ).Normal;
		return Rotation.LookAt( along, across.z < 0 ? -across : across );
	}
}
