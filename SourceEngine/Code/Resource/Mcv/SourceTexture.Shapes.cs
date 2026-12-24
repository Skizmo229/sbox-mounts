using System;

namespace Source1;

// Makes textures for sprites whose shape and color are two different pictures of one sheet.
internal sealed partial class SourceTexture
{
	/// <summary>
	/// How many pairs of a shape and a color one effect's sprites are spread over. There are more if there are more shapes than this, so
	/// that each shape has a color.
	/// </summary>
	const int ShapeColorPairs = 6;
	/// <summary>Pixels around each picture that repeat its edge, for the filtering of its outermost pixels.</summary>
	const int CellBorder = 2;
	/// <summary>How many mips the made sheet has. Smaller ones would run neighboring pictures into each other.</summary>
	const int ShapeMips = 5;

	/// <summary>The sheets that were made, by the ranges of their shapes and colors.</summary>
	private readonly Dictionary<(int, int, int, int), (Texture Texture, int Count)> coloredShapes = [];

	/// <summary>One picture on a sheet, in pixels.</summary>
	private readonly record struct SheetRegion( int X, int Y, int Width, int Height );

	/// <summary>The pixels of a whole sheet.</summary>
	private readonly record struct SheetPixels( Vector4[] Pixels, int Width, int Height )
	{
		/// <summary>Where a frame of a sequence is on the sheet.</summary>
		public SheetRegion RegionOf( VtfSheet.Frame frame )
		{
			int x = Math.Min( (int)MathF.Round( frame.Min.x * Width ), Width - 1 );
			int y = Math.Min( (int)MathF.Round( frame.Min.y * Height ), Height - 1 );
			return new( x, y,
				Math.Clamp( (int)MathF.Round( frame.Max.x * Width ) - x, 1, Width - x ),
				Math.Clamp( (int)MathF.Round( frame.Max.y * Height ) - y, 1, Height - y ) );
		}

		/// <summary>The color between a picture's pixels, at a place from 0 to 1 across and down it.</summary>
		public Vector3 Sample( SheetRegion region, Vector2 at )
		{
			float x = Math.Clamp( at.x * region.Width - 0.5f, 0, region.Width - 1 );
			float y = Math.Clamp( at.y * region.Height - 0.5f, 0, region.Height - 1 );
			int x0 = (int)x, y0 = (int)y, x1 = Math.Min( x0 + 1, region.Width - 1 ), y1 = Math.Min( y0 + 1, region.Height - 1 );
			var upper = Vector3.Lerp( ColorAt( region, x0, y0 ), ColorAt( region, x1, y0 ), x - x0 );
			var lower = Vector3.Lerp( ColorAt( region, x0, y1 ), ColorAt( region, x1, y1 ), x - x0 );
			return Vector3.Lerp( upper, lower, y - y0 );
		}

		private Vector3 ColorAt( SheetRegion region, int x, int y )
		{
			var pixel = Pixels[(region.Y + y) * Width + region.X + x];
			return new( pixel.x, pixel.y, pixel.z );
		}
	}

	/// <summary>
	/// Makes a sheet for a SpriteCard material with "$dualsequence" and blend mode 1, which takes a sprite's alpha from its first sequence
	/// and its color from its second. The engine's sprites read a single sequence, so each sequence made here is one of the shapes in one
	/// of the colors. Picking one of them at random stands for Source's two random picks.
	/// </summary>
	/// <param name="name">What the texture's name starts with.</param>
	/// <param name="shapes">The range of sequences that the first pick is from.</param>
	/// <param name="colors">The range of sequences that the second pick is from.</param>
	/// <returns>The sheet, and how many sequences it has.</returns>
	internal (Texture Texture, int Count) GetColoredShapes( string name, (int First, int Last) shapes, (int First, int Last) colors )
	{
		lock ( frameLock )
		{
			ObjectDisposedException.ThrowIf( disposed, this );
			var key = (shapes.First, shapes.Last, colors.First, colors.Last);
			if ( coloredShapes.TryGetValue( key, out var made ) && made.Texture.IsValid() ) return made;
			return coloredShapes[key] = MakeColoredShapes(
				$"{name}.shapes_{shapes.First}_{shapes.Last}.colors_{colors.First}_{colors.Last}", shapes, colors );
		}
	}

	private (Texture, int) MakeColoredShapes( string name, (int First, int Last) shapes, (int First, int Last) colors )
	{
		var source = ReadTexture( 0 );
		int width = source.Header.Width, height = source.Header.Height;
		var pixels = new SheetPixels( source.ReadRgbaPixels( 0, (0, 0, width, height) ), width, height );

		// Which shapes and colors go together
		var shapeCount = shapes.Last - shapes.First + 1;
		var colorCount = colors.Last - colors.First + 1;
		var pairs = shapeCount * (int)MathF.Ceiling( Math.Min( ShapeColorPairs, shapeCount * colorCount ) / (float)shapeCount );
		var sequences = Enumerable.Range( 0, pairs ).Select( i => Sheet.Sequences[shapes.First + i % shapeCount] ).ToArray();
		var regions = sequences.Select( sequence => sequence.Frames.Select( pixels.RegionOf ).ToArray() ).ToArray();

		// The new sheet is a grid of cells, one for each frame of each pair
		int colorWidth = regions.Max( frames => frames.Max( region => region.Width ) );
		int colorHeight = regions.Max( frames => frames.Max( region => region.Height ) );
		int cellWidth = colorWidth + CellBorder * 2, cellHeight = colorHeight + CellBorder * 2;
		var cells = regions.Sum( frames => frames.Length );
		var columns = (int)MathF.Ceiling( MathF.Sqrt( cells ) );
		int sheetWidth = EvenInMips( columns * cellWidth ), sheetHeight = EvenInMips( (cells + columns - 1) / columns * cellHeight );
		var data = new byte[checked(Enumerable.Range( 0, ShapeMips ).Sum( mip => (sheetWidth >> mip) * (sheetHeight >> mip) * 4 ))];
		// The texture builders take the smallest mip first, so the full size comes last
		var sheet = data.AsSpan( data.Length - sheetWidth * sheetHeight * 4 );

		var builder = new Texture2DBuilder().WithName( name );
		var block = new byte[colorWidth * colorHeight * 3];
		var cell = 0;
		for ( var pair = 0; pair < pairs; pair++ )
		{
			DrawColor( pixels, Sheet.Sequences[colors.First + (int)((pair + 0.5f) * colorCount / pairs)], block, colorWidth, colorHeight );
			var rects = new Rect[regions[pair].Length];
			for ( var frame = 0; frame < rects.Length; frame++, cell++ )
			{
				var shape = regions[pair][frame];
				int left = cell % columns * cellWidth, top = cell / columns * cellHeight;
				DrawShape( pixels, shape, block, colorWidth, sheet, sheetWidth, left, top );
				rects[frame] = new Rect( (left + CellBorder) / (float)sheetWidth, (top + CellBorder) / (float)sheetHeight,
					shape.Width / (float)sheetWidth, shape.Height / (float)sheetHeight );
			}
			builder = builder.AddSequence( rects, sequences[pair].FrameRate, sequences[pair].Loop );
		}
		FillMips( data, sheetWidth, sheetHeight );
		var texture = builder.WithFormat( ImageFormat.RGBA8888 ).WithSize( sheetWidth, sheetHeight ).WithData( data, data.Length )
			.WithMips( ShapeMips ).WithStaticUsage().Finish();
		return (texture, pairs);
	}

	/// <summary>Rounds a width or height up, so that it is a whole number in every mip.</summary>
	private static int EvenInMips( int size ) => (size + (1 << ShapeMips) - 1) >> ShapeMips << ShapeMips;

	private static byte ToByte( float value ) => (byte)(value * 255 + 0.5f);

	/// <summary>
	/// Draws a color sequence into a block of RGB pixels, from its first two frames. With "$maxlumframeblend2", Military Conflict:
	/// Vietnam's shader shows whichever of the two frames is brighter, each weighted by how far the shape's own frame has blended. The
	/// block has the average of that over a whole blend.
	/// </summary>
	private static void DrawColor( SheetPixels pixels, VtfSheet.Sequence color, byte[] block, int width, int height )
	{
		var first = pixels.RegionOf( color.Frames[0] );
		var next = pixels.RegionOf( color.Frames[1 % color.Frames.Length] );
		for ( int y = 0, to = 0; y < height; y++ )
			for ( var x = 0; x < width; x++, to += 3 )
			{
				var at = new Vector2( (x + 0.5f) / width, (y + 0.5f) / height );
				var rgb = first == next ? pixels.Sample( first, at ) : Brighter( pixels.Sample( first, at ), pixels.Sample( next, at ) );
				block[to] = ToByte( rgb.x );
				block[to + 1] = ToByte( rgb.y );
				block[to + 2] = ToByte( rgb.z );
			}
	}

	/// <summary>
	/// Two colors blended by how bright they are. Over a blend from one frame to the next, the brighter-one rule gives each frame a share
	/// of the time as large as its share of the brightness.
	/// </summary>
	private static Vector3 Brighter( Vector3 a, Vector3 b )
	{
		static float Luminance( Vector3 c ) => c.x * c.x * 0.3f + c.y * c.y * 0.59f + c.z * c.z * 0.11f;
		float brightnessA = Luminance( a ), brightnessB = Luminance( b );
		return brightnessA + brightnessB <= 0 ? a : Vector3.Lerp( a, b, brightnessB / (brightnessA + brightnessB) );
	}

	/// <summary>Draws one cell of the new sheet, with its border: the block's color with the alpha of a shape.</summary>
	/// <param name="pixels">The original sheet.</param>
	/// <param name="shape">The shape's place on the original sheet.</param>
	/// <param name="block">The color, as RGB pixels.</param>
	/// <param name="blockWidth">Width of the color block.</param>
	/// <param name="sheet">The new sheet, as RGBA pixels.</param>
	/// <param name="sheetWidth">Width of the new sheet.</param>
	/// <param name="left">Left edge of the cell on the new sheet.</param>
	/// <param name="top">Top edge of the cell on the new sheet.</param>
	private static void DrawShape( SheetPixels pixels, SheetRegion shape, byte[] block, int blockWidth,
		Span<byte> sheet, int sheetWidth, int left, int top )
	{
		for ( var y = 0; y < shape.Height + CellBorder * 2; y++ )
		{
			var row = Math.Clamp( y - CellBorder, 0, shape.Height - 1 );
			var to = ((top + y) * sheetWidth + left) * 4;
			int from = row * blockWidth * 3, alpha = (shape.Y + row) * pixels.Width + shape.X, last = shape.Width - 1;
			for ( var x = -CellBorder; x <= last + CellBorder; x++ )
			{
				sheet[to++] = block[from];
				sheet[to++] = block[from + 1];
				sheet[to++] = block[from + 2];
				sheet[to++] = (byte)(pixels.Pixels[alpha].w * 255 + 0.5f);
				// The border repeats the first and the last pixel of the row
				if ( x < 0 || x >= last ) continue;
				from += 3;
				alpha++;
			}
		}
	}

	/// <summary>
	/// Fills in the smaller mips, each from the one twice its size: every pixel is the average of four. The data has the smallest mip first
	/// and the full size last.
	/// </summary>
	private static void FillMips( byte[] data, int width, int height )
	{
		var larger = data.AsSpan( data.Length - width * height * 4 );
		for ( int mip = 1, end = data.Length - larger.Length; mip < ShapeMips; mip++ )
		{
			int mipWidth = width >> mip, mipHeight = height >> mip, row = mipWidth * 8, from = 0;
			var smaller = data.AsSpan( end -= mipWidth * mipHeight * 4, mipWidth * mipHeight * 4 );
			for ( var to = 0; to < smaller.Length; to++, from++ )
			{
				smaller[to] = (byte)((larger[from] + larger[from + 4] + larger[from + row] + larger[from + row + 4] + 2) >> 2);
				// On to the next pair of pixels, and over the second row of each pair of rows
				if ( (to & 3) == 3 ) from += 4;
				if ( (from + 1) % row == 0 ) from += row;
			}
			larger = smaller;
		}
	}
}
