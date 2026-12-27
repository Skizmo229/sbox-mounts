namespace Source1.Mcv;

/// <summary>A cross section of a hull, in inches. <see cref="VehicleHull.Sections"/> stores it as a vector.</summary>
/// <param name="X">Distance ahead of the boat's origin.</param>
/// <param name="KeelHeight">Height of the lowest line.</param>
/// <param name="HalfWidth">Distance from the center line to the chine, where the bottom meets the side.</param>
internal readonly record struct HullSection( float X, float KeelHeight, float HalfWidth, float ChineHeight )
{
	public static implicit operator HullSection( Vector4 stored ) => new( stored.x, stored.y, stored.z, stored.w );
}
