using System;

namespace Source1;

// Sheets for sprites whose shape and color are two different pictures of one sheet.
internal sealed partial class SourceTexture
{
	/// <summary>Pairs of a shape and a color that an effect's sprites are spread over. An effect with more shapes gets more.</summary>
	const int MinShapeColorPairs = 6;
	/// <summary>Pixels around a picture that repeat its edge, for filtering.</summary>
	const int CellBorder = 2;
	/// <summary>Smaller mips would run neighboring pictures into each other.</summary>
	const int ShapeSheetMips = 5;

	/// <summary>By the ranges of shapes and colors.</summary>
	private readonly Dictionary<(int, int, int, int), (Texture Texture, int Count)> coloredShapes = [];

	/// <summary>A picture's or a cell's place on a sheet, in pixels.</summary>
	private readonly record struct SheetRegion( int X, int Y, int Width, int Height );

	/// <summary>Three bytes for each pixel.</summary>
	private readonly record struct ColorPicture( byte[] Rgb, int Width, int Height );

	private readonly record struct SheetPixels( Vector4[] Pixels, int Width, int Height )
	{
		public SheetRegion GetRegion( VtfSheet.Frame frame )
		{
			int x = Math.Min( (int)MathF.Round( frame.Min.x * Width ), Width - 1 );
			int y = Math.Min( (int)MathF.Round( frame.Min.y * Height ), Height - 1 );
			return new( x, y,
				Math.Clamp( (int)MathF.Round( frame.Max.x * Width ) - x, 1, Width - x ),
				Math.Clamp( (int)MathF.Round( frame.Max.y * Height ) - y, 1, Height - y ) );
		}

		/// <summary>Bilinear, at 0 to 1 across and down the picture.</summary>
		public Vector3 Sample( SheetRegion region, Vector2 uv )
		{
			float x = Math.Clamp( uv.x * region.Width - 0.5f, 0, region.Width - 1 );
			float y = Math.Clamp( uv.y * region.Height - 0.5f, 0, region.Height - 1 );
			int x0 = (int)x, y0 = (int)y, x1 = Math.Min( x0 + 1, region.Width - 1 ), y1 = Math.Min( y0 + 1, region.Height - 1 );
			var upper = Vector3.Lerp( GetColor( region, x0, y0 ), GetColor( region, x1, y0 ), x - x0 );
			var lower = Vector3.Lerp( GetColor( region, x0, y1 ), GetColor( region, x1, y1 ), x - x0 );
			return Vector3.Lerp( upper, lower, y - y0 );
		}

		private Vector3 GetColor( SheetRegion region, int x, int y )
		{
			var pixel = Pixels[(region.Y + y) * Width + region.X + x];
			return new( pixel.x, pixel.y, pixel.z );
		}
	}

	/// <summary>
	/// With $dualsequence and blend mode 1, a SpriteCard material takes a sprite's alpha from its first sequence and its color from its
	/// second. The engine's sprites read one sequence, so each one made here is a shape in a color. Picking one of them at random stands
	/// for Source's two random picks.
	/// </summary>
	/// <param name="shapes">Range of the first pick.</param>
	/// <param name="colors">Range of the second pick.</param>
	/// <returns>The sheet, and how many sequences it has.</returns>
	internal (Texture Texture, int Count) GetColoredShapes( string name, (int First, int Last) shapes, (int First, int Last) colors )
	{
		lock ( frameLock )
		{
			ObjectDisposedException.ThrowIf( disposed, this );
			var key = (shapes.First, shapes.Last, colors.First, colors.Last);
			if ( coloredShapes.TryGetValue( key, out var made ) && made.Texture.IsValid() ) return made;
			return coloredShapes[key] = CreateColoredShapes(
				$"{name}.shapes_{shapes.First}_{shapes.Last}.colors_{colors.First}_{colors.Last}", shapes, colors );
		}
	}

	private (Texture, int) CreateColoredShapes( string name, (int First, int Last) shapes, (int First, int Last) colors )
	{
		var source = ReadTexture( 0 );
		int width = source.Header.Width, height = source.Header.Height;
		var pixels = new SheetPixels( source.ReadRgbaPixels( 0, (0, 0, width, height) ), width, height );

		// Which shapes and colors go together
		var shapeCount = shapes.Last - shapes.First + 1;
		var colorCount = colors.Last - colors.First + 1;
		var pairs = shapeCount * (int)MathF.Ceiling( Math.Min( MinShapeColorPairs, shapeCount * colorCount ) / (float)shapeCount );
		var sequences = Enumerable.Range( 0, pairs ).Select( i => Sheet.Sequences[shapes.First + i % shapeCount] ).ToArray();
		var regions = sequences.Select( sequence => sequence.Frames.Select( pixels.GetRegion ).ToArray() ).ToArray();

		// The new sheet is a grid of cells, one for each frame of each pair
		int colorWidth = regions.Max( frames => frames.Max( region => region.Width ) );
		int colorHeight = regions.Max( frames => frames.Max( region => region.Height ) );
		int cellWidth = colorWidth + CellBorder * 2, cellHeight = colorHeight + CellBorder * 2;
		var cells = regions.Sum( frames => frames.Length );
		var columns = (int)MathF.Ceiling( MathF.Sqrt( cells ) );
		int sheetWidth = RoundUpForMips( columns * cellWidth );
		int sheetHeight = RoundUpForMips( (cells + columns - 1) / columns * cellHeight );
		var data = new byte[checked(Enumerable.Range( 0, ShapeSheetMips ).Sum( mip => (sheetWidth >> mip) * (sheetHeight >> mip) * 4 ))];
		// The texture builders take the smallest mip first
		var sheet = data.AsSpan( data.Length - sheetWidth * sheetHeight * 4 );

		var builder = new Texture2DBuilder().WithName( name );
		var picture = new ColorPicture( new byte[colorWidth * colorHeight * 3], colorWidth, colorHeight );
		var cell = 0;
		for ( var pair = 0; pair < pairs; pair++ )
		{
			DrawColor( pixels, Sheet.Sequences[colors.First + (int)((pair + 0.5f) * colorCount / pairs)], picture );
			var rects = new Rect[regions[pair].Length];
			for ( var frame = 0; frame < rects.Length; frame++, cell++ )
			{
				var shape = regions[pair][frame];
				int left = cell % columns * cellWidth, top = cell / columns * cellHeight;
				DrawShape( pixels, shape, picture, sheet, sheetWidth, new( left, top, cellWidth, cellHeight ) );
				rects[frame] = new Rect( (left + CellBorder) / (float)sheetWidth, (top + CellBorder) / (float)sheetHeight,
					shape.Width / (float)sheetWidth, shape.Height / (float)sheetHeight );
			}
			builder = builder.AddSequence( rects, sequences[pair].FrameRate, sequences[pair].Loop );
		}
		GenerateMips( data, sheetWidth, sheetHeight );
		var texture = builder.WithFormat( ImageFormat.RGBA8888 ).WithSize( sheetWidth, sheetHeight ).WithData( data, data.Length )
			.WithMips( ShapeSheetMips ).WithStaticUsage().Finish();
		return (texture, pairs);
	}

	/// <summary>Up to a size that is whole in every mip.</summary>
	private static int RoundUpForMips( int size ) => (size + (1 << ShapeSheetMips) - 1) >> ShapeSheetMips << ShapeSheetMips;

	private static byte ToByte( float value ) => (byte)(value * 255 + 0.5f);

	/// <summary>
	/// With $maxlumframeblend2, Military Conflict: Vietnam's shader shows the brighter of a color sequence's first two frames, each
	/// weighted by how far the shape's own frame has blended. This draws the average over a whole blend.
	/// </summary>
	private static void DrawColor( SheetPixels pixels, VtfSheet.Sequence color, ColorPicture picture )
	{
		var (rgb, width, height) = picture;
		var first = pixels.GetRegion( color.Frames[0] );
		var next = pixels.GetRegion( color.Frames[1 % color.Frames.Length] );
		for ( int y = 0, to = 0; y < height; y++ )
			for ( var x = 0; x < width; x++, to += 3 )
			{
				var at = new Vector2( (x + 0.5f) / width, (y + 0.5f) / height );
				var average = first == next
					? pixels.Sample( first, at )
					: BlendByLuminance( pixels.Sample( first, at ), pixels.Sample( next, at ) );
				rgb[to] = ToByte( average.x );
				rgb[to + 1] = ToByte( average.y );
				rgb[to + 2] = ToByte( average.z );
			}
	}

	/// <summary>While one frame blends into the next, each is the brighter one for a time as long as its share of the brightness.</summary>
	private static Vector3 BlendByLuminance( Vector3 a, Vector3 b )
	{
		static float Luminance( Vector3 c ) => c.x * c.x * 0.3f + c.y * c.y * 0.59f + c.z * c.z * 0.11f;
		float brightnessA = Luminance( a ), brightnessB = Luminance( b );
		return brightnessA + brightnessB <= 0 ? a : Vector3.Lerp( a, b, brightnessB / (brightnessA + brightnessB) );
	}

	/// <summary>Draws one cell of the new sheet, with its border: the color picture with the alpha of a shape.</summary>
	/// <param name="shape">On the original sheet.</param>
	/// <param name="sheet">The new sheet, as RGBA pixels.</param>
	/// <param name="cell">On the new sheet.</param>
	private static void DrawShape( SheetPixels pixels, SheetRegion shape, ColorPicture picture,
		Span<byte> sheet, int sheetWidth, SheetRegion cell )
	{
		for ( var y = 0; y < shape.Height + CellBorder * 2; y++ )
		{
			var row = Math.Clamp( y - CellBorder, 0, shape.Height - 1 );
			var to = ((cell.Y + y) * sheetWidth + cell.X) * 4;
			int from = row * picture.Width * 3, alpha = (shape.Y + row) * pixels.Width + shape.X, last = shape.Width - 1;
			for ( var x = -CellBorder; x <= last + CellBorder; x++ )
			{
				sheet[to++] = picture.Rgb[from];
				sheet[to++] = picture.Rgb[from + 1];
				sheet[to++] = picture.Rgb[from + 2];
				sheet[to++] = ToByte( pixels.Pixels[alpha].w );
				// The border repeats the first and the last pixel of the row
				if ( x < 0 || x >= last ) continue;
				from += 3;
				alpha++;
			}
		}
	}

	/// <summary>Every pixel is the average of four. The data has the smallest mip first.</summary>
	private static void GenerateMips( byte[] data, int width, int height )
	{
		var larger = data.AsSpan( data.Length - width * height * 4 );
		for ( int mip = 1, end = data.Length - larger.Length; mip < ShapeSheetMips; mip++ )
		{
			int mipWidth = width >> mip, mipHeight = height >> mip, row = mipWidth * 8, from = 0;
			var smaller = data.AsSpan( end -= mipWidth * mipHeight * 4, mipWidth * mipHeight * 4 );
			for ( var to = 0; to < smaller.Length; to++, from++ )
			{
				smaller[to] = (byte)((larger[from] + larger[from + 4] + larger[from + row] + larger[from + row + 4] + 2) >> 2);
				// Skips the pixel that was averaged already, and after each row its second row
				if ( (to & 3) == 3 ) from += 4;
				if ( (from + 1) % row == 0 ) from += row;
			}
			larger = smaller;
		}
	}
}
