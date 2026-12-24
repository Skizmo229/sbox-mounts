namespace Source1.Mcv;

/// <summary>The paint of a vehicle, which <see cref="VehiclePaint"/> gives another color.</summary>
/// <param name="Material">Name of the material that has the paint, without its folder.</param>
internal sealed record PaintShape( string Material )
{
	/// <summary>
	/// Name of the material that is used instead once the vehicle is painted, for a vehicle that comes in a color. Its paint is light, so
	/// that it can take on other colors.
	/// </summary>
	public string Repainted { get; init; }
	/// <summary>The color that the vehicle comes in.</summary>
	public Color Own { get; init; } = Color.White;
	/// <summary>The color of the paint in the texture that takes on other colors.</summary>
	public Color Base { get; init; } = Color.White;
	/// <summary>
	/// Where the painted panels are in the texture, for a material that doesn't mark its paint. An area goes from the left and the top to
	/// the right and the bottom, as shares of the texture. Only patches of triangles that are at least as many inches long as the size
	/// count, because smaller parts lie between the panels.
	/// </summary>
	public (Vector4 Area, float Size)[] Panels { get; init; } = [];
	/// <summary>Areas within the panels that aren't painted, such as a grille.</summary>
	public Vector4[] Bare { get; init; } = [];
}
