namespace Source1.Mcv;

/// <summary>A rubber hose that sags between two points. <see cref="VehicleHose"/> draws it.</summary>
/// <param name="StartDirection">Points away from the start, along the hose.</param>
/// <param name="EndDirection">Points away from the end, along the hose.</param>
/// <param name="Length">In inches.</param>
/// <param name="Thickness">In inches.</param>
internal readonly record struct HoseShape(
	Vector3 Start,
	Vector3 StartDirection,
	Vector3 End,
	Vector3 EndDirection,
	float Length,
	float Thickness,
	Color Color );
