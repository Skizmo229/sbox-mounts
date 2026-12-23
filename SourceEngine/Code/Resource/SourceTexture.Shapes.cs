using System;

namespace Source1;

// Sprites whose shape and color are two different pictures of one sheet.
internal sealed partial class SourceTexture
{
	/// <summary>How many shape and color pairs one effect's sprites are spread over, as long as every shape gets a color.</summary>
	const int ShapeColorPairs = 6;
	const int CellBorder = 2;
	/// <summary>Mips below this many would run neighboring cells into each other.</summary>
	const int ShapeMips = 5;

	private readonly Dictionary<(int, int, int, int), (Texture Texture, int Count)> coloredShapes = [];

	/// <summary>
	/// The sheet of a SpriteCard with "$dualsequence" and blend mode 1, which takes a sprite's alpha from its first sequence and its color from
	/// its second. The engine's sprites read a single sequence, so each sequence made here is one of the shapes in one of the colors. Picking any
	/// of them at random stands for Source's two random picks.
	/// </summary>
	internal (Texture Texture, int Count) GetColoredShapes( string name, (int First, int Last) shapes, (int First, int Last) colors )
	{
		lock ( frameLock )
		{
			ObjectDisposedException.ThrowIf( disposed, this );
			var key = (shapes.First, shapes.Last, colors.First, colors.Last);
			if ( coloredShapes.TryGetValue( key, out var made ) && made.Texture.IsValid() ) return made;
			return coloredShapes[key] = MakeColoredShapes( $"{name}.shapes_{shapes.First}_{shapes.Last}.colors_{colors.First}_{colors.Last}", shapes, colors );
		}
	}

	private (Texture, int) MakeColoredShapes( string name, (int First, int Last) shapes, (int First, int Last) colors )
	{
		var source = ReadTexture( 0 );
		int width = source.Header.Width, height = source.Header.Height;
		var pixels = source.ReadRgbaPixels( 0, (0, 0, width, height) );
		(int X, int Y, int Width, int Height) Region( VtfSheet.Frame frame )
		{
			int x = Math.Min( (int)MathF.Round( frame.Min.x * width ), width - 1 ), y = Math.Min( (int)MathF.Round( frame.Min.y * height ), height - 1 );
			return (x, y, Math.Clamp( (int)MathF.Round( frame.Max.x * width ) - x, 1, width - x ), Math.Clamp( (int)MathF.Round( frame.Max.y * height ) - y, 1, height - y ));
		}

		var shapeCount = shapes.Last - shapes.First + 1;
		var colorCount = colors.Last - colors.First + 1;
		var pairs = shapeCount * (int)MathF.Ceiling( Math.Min( ShapeColorPairs, shapeCount * colorCount ) / (float)shapeCount );
		var sequences = Enumerable.Range( 0, pairs ).Select( i => Sheet.Sequences[shapes.First + i % shapeCount] ).ToArray();
		var regions = sequences.Select( sequence => sequence.Frames.Select( Region ).ToArray() ).ToArray();
		var cellWidth = regions.Max( frames => frames.Max( r => r.Width ) ) + CellBorder * 2;
		var cellHeight = regions.Max( frames => frames.Max( r => r.Height ) ) + CellBorder * 2;
		var cells = regions.Sum( frames => frames.Length );
		var columns = (int)MathF.Ceiling( MathF.Sqrt( cells ) );
		// Even in every mip.
		static int Even( int size ) => (size + (1 << ShapeMips) - 1) >> ShapeMips << ShapeMips;
		int sheetWidth = Even( columns * cellWidth ), sheetHeight = Even( (cells + columns - 1) / columns * cellHeight );
		var data = new byte[checked(Enumerable.Range( 0, ShapeMips ).Sum( mip => (sheetWidth >> mip) * (sheetHeight >> mip) * 4 ))];
		// Smallest mip first, as the texture builders take them.
		var rgba = data.AsSpan( data.Length - sheetWidth * sheetHeight * 4 );
		var builder = new Texture2DBuilder().WithName( name );
		int colorWidth = cellWidth - CellBorder * 2, colorHeight = cellHeight - CellBorder * 2;
		var block = new byte[colorWidth * colorHeight * 3];
		var cell = 0;
		for ( var pair = 0; pair < pairs; pair++ )
		{
			var color = Sheet.Sequences[colors.First + (int)((pair + 0.5f) * colorCount / pairs)];
			var first = Region( color.Frames[0] );
			var next = Region( color.Frames[1 % color.Frames.Length] );
			for ( int y = 0, to = 0; y < colorHeight; y++ )
				for ( var x = 0; x < colorWidth; x++, to += 3 )
				{
					var at = new Vector2( (x + 0.5f) / colorWidth, (y + 0.5f) / colorHeight );
					var rgb = first == next ? Sample( first, at ) : Brighter( Sample( first, at ), Sample( next, at ) );
					block[to] = Byte( rgb.x );
					block[to + 1] = Byte( rgb.y );
					block[to + 2] = Byte( rgb.z );
				}

			var rects = new Rect[regions[pair].Length];
			for ( var frame = 0; frame < rects.Length; frame++, cell++ )
			{
				var shape = regions[pair][frame];
				int left = cell % columns * cellWidth, top = cell / columns * cellHeight;
				// The border repeats the shape's edge, for the filtering of its outermost pixels.
				for ( var y = 0; y < shape.Height + CellBorder * 2; y++ )
				{
					var inY = Math.Clamp( y - CellBorder, 0, shape.Height - 1 );
					var to = ((top + y) * sheetWidth + left) * 4;
					int from = inY * colorWidth * 3, alpha = (shape.Y + inY) * width + shape.X, last = shape.Width - 1;
					for ( var x = -CellBorder; x <= last + CellBorder; x++ )
					{
						rgba[to++] = block[from];
						rgba[to++] = block[from + 1];
						rgba[to++] = block[from + 2];
						rgba[to++] = (byte)(pixels[alpha].w * 255 + 0.5f);
						if ( x < 0 || x >= last ) continue;
						from += 3;
						alpha++;
					}
				}
				rects[frame] = new Rect( (left + CellBorder) / (float)sheetWidth, (top + CellBorder) / (float)sheetHeight,
					shape.Width / (float)sheetWidth, shape.Height / (float)sheetHeight );
			}
			builder = builder.AddSequence( rects, sequences[pair].FrameRate, sequences[pair].Loop );
		}

		var larger = rgba;
		for ( int mip = 1, end = data.Length - rgba.Length; mip < ShapeMips; mip++ )
		{
			int mipWidth = sheetWidth >> mip, mipHeight = sheetHeight >> mip, row = mipWidth * 8, from = 0;
			var smaller = data.AsSpan( end -= mipWidth * mipHeight * 4, mipWidth * mipHeight * 4 );
			for ( var to = 0; to < smaller.Length; to++, from++ )
			{
				smaller[to] = (byte)((larger[from] + larger[from + 4] + larger[from + row] + larger[from + row + 4] + 2) >> 2);
				// On to the next pair of pixels, and over the second row of each pair of rows.
				if ( (to & 3) == 3 ) from += 4;
				if ( (from + 1) % row == 0 ) from += row;
			}
			larger = smaller;
		}
		return (builder.WithFormat( ImageFormat.RGBA8888 ).WithSize( sheetWidth, sheetHeight ).WithData( data, data.Length ).WithMips( ShapeMips ).WithStaticUsage().Finish(), pairs);

		static byte Byte( float value ) => (byte)(value * 255 + 0.5f);

		Vector3 Sample( (int X, int Y, int Width, int Height) region, Vector2 at )
		{
			float x = Math.Clamp( at.x * region.Width - 0.5f, 0, region.Width - 1 ), y = Math.Clamp( at.y * region.Height - 0.5f, 0, region.Height - 1 );
			int x0 = (int)x, y0 = (int)y, x1 = Math.Min( x0 + 1, region.Width - 1 ), y1 = Math.Min( y0 + 1, region.Height - 1 );
			Vector3 Pixel( int px, int py ) { var p = pixels[(region.Y + py) * width + region.X + px]; return new( p.x, p.y, p.z ); }
			return Vector3.Lerp( Vector3.Lerp( Pixel( x0, y0 ), Pixel( x1, y0 ), x - x0 ), Vector3.Lerp( Pixel( x0, y1 ), Pixel( x1, y1 ), x - x0 ), y - y0 );
		}

		// "$maxlumframeblend2" shows whichever of the color's two frames is brighter, each weighted by how far the shape's own frame has blended
		// (Military Conflict: Vietnam's shader). Over a blend that gives each frame a share of the time as large as its share of the brightness.
		static Vector3 Brighter( Vector3 a, Vector3 b )
		{
			static float Luminance( Vector3 c ) => c.x * c.x * 0.3f + c.y * c.y * 0.59f + c.z * c.z * 0.11f;
			float la = Luminance( a ), lb = Luminance( b );
			return la + lb <= 0 ? a : Vector3.Lerp( a, b, lb / (la + lb) );
		}
	}
}
