using Source1.Mcv;

namespace Source1;

/// <summary>
/// A flat card with an SVG picture, which faces the camera of the spawn menu's thumbnails. It stands in for a weapon whose own model shows
/// nothing there.
/// </summary>
internal sealed class IconCardLoader( string file ) : ResourceLoader<SourceGameMount>
{
	/// <summary>Half the card's side, in inches.</summary>
	const float HalfSize = 6;

	protected override object Load()
	{
		var view = Rotation.From( ThumbnailView.Item.Pitch, ThumbnailView.Item.Yaw, 0 );
		Vector3 Corner( float right, float up ) => view.Right * (right * HalfSize) + view.Up * (up * HalfSize);
		Vector3[] corners = [Corner( -1, 1 ), Corner( -1, -1 ), Corner( 1, -1 ), Corner( 1, 1 )];
		var mesh = SourceModelBuilder.CreateCard( Host, file, Path, corners, view );
		return SourceModelBuilder.CreateStillModel( Model.Builder.WithName( Path ), [mesh], BBox.FromPoints( corners ) );
	}
}
