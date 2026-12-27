namespace Source1.Mcv;

/// <summary>
/// A machine gun on the ring of a hatch in the turret's roof, or on a post on the turret's rim. It turns with the turret, and by itself.
/// </summary>
internal sealed record RoofGunShape
{
	/// <summary>Center of the hatch at the height of its rim, or of the gun's post.</summary>
	public required Vector3 HatchCenter { get; init; }
	/// <summary>How far from there everything is that turns with the gun.</summary>
	public required float RingRadius { get; init; }
	/// <summary>Height that the lid doesn't reach above.</summary>
	public required float MaxLidHeight { get; init; }
	/// <summary>Height that the lid doesn't reach below, for a lid on a cupola around the same center.</summary>
	public float MinLidHeight { get; init; } = float.MinValue;
	/// <summary>Point that the lid opens about.</summary>
	public required Vector3 LidHinge { get; init; }
	/// <summary>
	/// How far from the center the lid's parts are. What is farther away stays on the ring, such as handles and bolts around the lid.
	/// </summary>
	public float LidRadius { get; init; } = float.MaxValue;
	/// <summary>Box of the gun in the turret's model.</summary>
	public required BBox OriginalGun { get; init; }
	/// <summary>Added models that go up and down with the gun, in place of the one in the turret's model.</summary>
	public VehicleShape.Piece[] ElevatingPieces { get; init; } = [];

	// As for a MountShape.

	public required Vector3 Trunnion { get; init; }
	public required Vector3 Muzzle { get; init; }
	public required Vector3 LeftHand { get; init; }
	public required Vector3 RightHand { get; init; }
	public required Vector3 Ejector { get; init; }
}
