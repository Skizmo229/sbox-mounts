namespace Source1.Mcv;

/// <summary>The paint of a vehicle, which <see cref="VehiclePaint"/> gives another color.</summary>
/// <param name="MaterialName">The material that has the paint, without its folder.</param>
internal sealed record PaintShape( string MaterialName )
{
	/// <summary>
	/// A lighter material that is used instead once the vehicle is painted, for a vehicle that comes in a color. Without its folder.
	/// </summary>
	public string RepaintMaterial { get; init; }
	/// <summary>The color that the vehicle comes in.</summary>
	public Color OriginalColor { get; init; } = Color.White;
	/// <summary>The color of the paint in the texture that is tinted.</summary>
	public Color TextureColor { get; init; } = Color.White;
	/// <summary>
	/// Where the painted panels are in the texture, for a material that doesn't mark its paint. An area is left, top, right and bottom as
	/// fractions of the texture. Only islands of triangles that are at least "Size" inches long count, because smaller parts lie between
	/// the panels.
	/// </summary>
	public (Vector4 Area, float Size)[] Panels { get; init; } = [];
	/// <summary>Areas within the panels that aren't painted, such as a grille.</summary>
	public Vector4[] UnpaintedAreas { get; init; } = [];
}
