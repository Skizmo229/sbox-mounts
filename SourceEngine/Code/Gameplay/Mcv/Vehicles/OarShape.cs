namespace Source1.Mcv;

/// <summary>
/// The oars of a boat that is rowed. The boat's model has none, so an oar is made of two of its other parts: a pole as the shaft, with a
/// plank as the blade at its end. The rower stands and faces ahead with the oars crossed in front, so each hand pushes the oar that turns
/// on the other side of the boat. Side 0 is the left oar, and side 1 the right one.
/// </summary>
internal sealed record OarShape
{
	/// <summary>Path of the finished model of one oar in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>Box of the pole in the vehicle's first piece. The pole lies along the boat.</summary>
	public required BBox Shaft { get; init; }
	/// <summary>Box of the plank in the vehicle's first piece. The plank lies along the boat, and flat.</summary>
	public required BBox Blade { get; init; }
	/// <summary>Point on the boat's side where the left oar turns. The right one mirrors it.</summary>
	public required Vector3 Thole { get; init; }
	/// <summary>Where the left oar is held in the middle of a stroke. The right one mirrors it, moved by <see cref="Apart"/>.</summary>
	public required Vector3 Handle { get; init; }
	/// <summary>
	/// How far the hand on the right oar is from the mirror image of the other hand, in inches: further back and lower, so that the hands
	/// pass each other where the oars cross.
	/// </summary>
	public Vector3 Apart { get; init; } = new( -7, 0, -2 );
	/// <summary>How far the shaft of the left oar goes on past the hand, in inches.</summary>
	public float Grip { get; init; } = 4;

	/// <summary>Distance in inches from the hand on an oar to the point where the oar turns.</summary>
	public float Inboard( int side ) => (Holding( side ) - Turning( side )).Length;
	/// <summary>Point where an oar turns.</summary>
	public Vector3 Turning( int side ) => side == 0 ? Thole : Thole.WithY( -Thole.y );
	/// <summary>Where an oar is held in the middle of a stroke.</summary>
	public Vector3 Holding( int side ) => side == 0 ? Handle : Handle.WithY( -Handle.y ) + Apart;
	/// <summary>Length of an oar in inches, from the end of the handle to the tip.</summary>
	public float Length => Shaft.Size.x;
	/// <summary>Distance in inches from the point where an oar turns to the end of its handle.</summary>
	public float Back => Inboard( 0 ) + Grip;
	/// <summary>Distance in inches from the point where an oar turns to the middle of its blade.</summary>
	public float Reach => Length - Back - Blade.Size.x / 2;

	/// <summary>
	/// How an oar is turned in the middle of a stroke. Forward is along the oar to its tip. Up is across the blade, which is on edge, to
	/// the side of it that is higher.
	/// </summary>
	public Rotation Lying( int side )
	{
		var along = (Turning( side ) - Holding( side )).Normal;
		var across = along.Cross( Vector3.Forward ).Normal;
		return Rotation.LookAt( along, across.z < 0 ? -across : across );
	}
}
