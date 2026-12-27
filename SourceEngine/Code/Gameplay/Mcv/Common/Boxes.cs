namespace Source1.Mcv;

/// <summary>Helpers for boxes in a model's space, where y points to the left.</summary>
internal static class Boxes
{
	/// <summary>The same box on the other side of the model.</summary>
	internal static BBox Mirror( BBox box ) => new( box.Mins.WithY( -box.Maxs.y ), box.Maxs.WithY( -box.Mins.y ) );
}
