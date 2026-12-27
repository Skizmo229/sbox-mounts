namespace Source1.Mcv;

/// <summary>
/// The motor of a long-tail boat: an engine that swings on a post at the stern, with a long shaft to a propeller just under the surface. It
/// is made of models other than the boat's. Positions are those with the motor pointing straight back.
/// </summary>
internal sealed record LongTailMotorShape
{
	/// <summary>Mount path of the finished motor.</summary>
	public required string Path { get; init; }
	/// <summary>Mount path of the finished propeller.</summary>
	public required string PropellerPath { get; init; }
	/// <summary>The game's models that the motor is made of.</summary>
	public required VehicleShape.Piece[] Pieces { get; init; }
	public required VehicleShape.Piece Propeller { get; init; }
	/// <summary>Point on the post that the motor swings about.</summary>
	public required Vector3 Pivot { get; init; }
	public required Vector3 PropellerCenter { get; init; }
	/// <summary>Points along the shaft, the way that the propeller pushes the water.</summary>
	public required Vector3 ShaftDirection { get; init; }
	/// <summary>Where the driver's left hand holds the tiller.</summary>
	public required Vector3 LeftHand { get; init; }
	public required Vector3 RightHand { get; init; }
	/// <summary>The hose to a fuel can on the boat. It starts at the motor.</summary>
	public HoseShape? FuelHose { get; init; }
}
