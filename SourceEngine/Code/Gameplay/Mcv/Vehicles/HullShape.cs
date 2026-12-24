namespace Source1.Mcv;

/// <summary>The bottom of a boat, and where its jets are.</summary>
internal sealed record HullShape
{
	/// <summary>
	/// Cross sections of the hull from the stern to the bow, in inches: x is how far ahead the section is, y the height of its lowest line,
	/// and z and w how far out and how high the edge is where the bottom meets the side.
	/// </summary>
	public required Vector4[] Sections { get; init; }
	/// <summary>Points where the jets come out.</summary>
	public required Vector3[] Nozzles { get; init; }
	/// <summary>Point where the jets take in water.</summary>
	public required Vector3 Intake { get; init; }
	/// <summary>Whether the hull is built to skim over the water.</summary>
	public bool Skims { get; init; } = true;
	/// <summary>How hard the bottom holds on when it is pushed sideways, compared to that of a hull with a deep V.</summary>
	public float Grip { get; init; } = 1;
	/// <summary>
	/// For a hull that never skims: the share of the water it meets ahead that pushes on it. The rest flows around the bow, as it does
	/// around a ship's.
	/// </summary>
	public float FormDrag { get; init; } = 1;
	/// <summary>Whether a keel along all of the hull holds its stern against sideways pushes too, as a ship's does.</summary>
	public bool Keel { get; init; }
	/// <summary>
	/// How many times bigger the model is than the real vehicle. The model then floats as deep, for its size, as the real one.
	/// </summary>
	public float ModelScale { get; init; } = 1;
}
