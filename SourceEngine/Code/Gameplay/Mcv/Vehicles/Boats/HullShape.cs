namespace Source1.Mcv;

/// <summary>
/// The bottom of a boat, and where its jets are. The properties of <see cref="VehicleHull"/> with the same names explain them.
/// </summary>
internal sealed record HullShape
{
	public required Vector4[] Sections { get; init; }
	public required Vector3[] Nozzles { get; init; }
	public required Vector3 Intake { get; init; }
	public bool IsPlaningHull { get; init; } = true;
	public float LateralDragScale { get; init; } = 1;
	public float FormDragScale { get; init; } = 1;
	public bool HasKeel { get; init; }
	public float ModelScale { get; init; } = 1;
}
