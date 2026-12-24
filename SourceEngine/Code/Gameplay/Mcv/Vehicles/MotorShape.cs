namespace Source1.Mcv;

/// <summary>
/// The motor of a long-tail boat, on a post at the stern, with a long shaft behind it to a propeller just under the surface. It swings
/// around on the post to steer, as whoever holds its tiller pushes that the other way. It is made of models other than the boat's. All
/// places are those on the boat while the motor points straight back.
/// </summary>
internal sealed record MotorShape
{
	/// <summary>Path of the finished model of the motor in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>Path of the finished model of the propeller in the mount.</summary>
	public required string PropellerPath { get; init; }
	/// <summary>The game's models that the motor is made of.</summary>
	public required VehicleShape.Piece[] Pieces { get; init; }
	/// <summary>The game's model that the propeller is made of.</summary>
	public required VehicleShape.Piece Propeller { get; init; }
	/// <summary>Point where the motor turns on its post.</summary>
	public required Vector3 Pivot { get; init; }
	/// <summary>Center of the propeller.</summary>
	public required Vector3 Hub { get; init; }
	/// <summary>Direction along the shaft in which the propeller pushes the water.</summary>
	public required Vector3 Shaft { get; init; }
	/// <summary>Where the left hand of whoever steers holds the tiller.</summary>
	public required Vector3 LeftHand { get; init; }
	/// <summary>Where the right hand of whoever steers holds the tiller.</summary>
	public required Vector3 RightHand { get; init; }
	/// <summary>The hose that brings fuel from a can on the boat. It starts at the motor.</summary>
	public Hose? Fuel { get; init; }
}

/// <summary>A rubber hose that sags between two points.</summary>
/// <param name="Start">Point where the hose starts.</param>
/// <param name="Leaving">Direction in which the hose leaves its start.</param>
/// <param name="End">Point where the hose ends.</param>
/// <param name="Entering">Direction in which the hose sticks out of its end.</param>
/// <param name="Length">Length of the hose in inches.</param>
/// <param name="Thickness">Thickness of the hose in inches.</param>
/// <param name="Color">Color of the hose.</param>
internal readonly record struct Hose(
	Vector3 Start,
	Vector3 Leaving,
	Vector3 End,
	Vector3 Entering,
	float Length,
	float Thickness,
	Color Color );
