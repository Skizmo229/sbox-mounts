namespace Source1.Mcv;

/// <summary>The parts of the readouts that gunners see. Sizes are for a screen that is 1080 pixels high, times a scale.</summary>
internal static class GunHud
{
	internal static Color CrosshairColor => Color.White.WithAlpha( 0.8f );

	/// <summary>Draws a cross.</summary>
	internal static void DrawCrosshair( Painter painter, Vector2 center, float scale )
	{
		painter.Fill = CrosshairColor;
		painter.Rect( new Rect( center.x - 7 * scale, center.y - scale, 14 * scale, 2 * scale ) );
		painter.Rect( new Rect( center.x - scale, center.y - 7 * scale, 2 * scale, 14 * scale ) );
	}

	/// <summary>Draws a ring around a point in the world, such as the one that a gun would hit.</summary>
	internal static void DrawRing( Painter painter, CameraComponent camera, Vector3 position, Color color, float scale )
	{
		var point = camera.PointToScreenPixels( position, out var isBehind );
		if ( isBehind ) return;
		painter.Fill = color;
		painter.Ring( point, 10 * scale, 12 * scale );
	}

	/// <summary>Draws a line of text in the middle of a rectangle.</summary>
	/// <param name="fontSize">In pixels.</param>
	internal static void DrawText( Painter painter, string text, Color color, float fontSize, Rect rect )
	{
		painter.TextStyle = new TextStyle { Color = color, FontSize = fontSize, Alignment = TextFlag.Center };
		painter.Text( text, rect );
	}

	/// <summary>Name of the key that an input action is bound to.</summary>
	internal static string GetKey( string action ) => Input.GetButtonOrigin( action ) ?? action;
}
