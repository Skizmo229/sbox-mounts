namespace Source1;

// The baked light on a cable.
public sealed partial class SourceMapCable
{
	/// <summary>Baked light at evenly spaced points from the start to the end, or null.</summary>
	[Property] public List<Color> Light { get; set; }

	/// <summary>The nodes at rest, relative to the cable's object.</summary>
	internal IEnumerable<Vector3> HangingPoints
	{
		get
		{
			int count = System.Math.Clamp( NodeCount, 2, 10 );
			return Enumerable.Range( 0, count ).Select( i => SamplePath( i / (count - 1f) ) );
		}
	}

	internal void SetLight( List<Color> light )
	{
		Light = light;
		var line = GetComponent<LineRenderer>( true );
#pragma warning disable CS0618
		// The scene lights cutout cables
		if ( line.Texturing.Material.IsValid() ) return;
#pragma warning restore CS0618
		var alpha = line.Color.Evaluate( 0 ).a;
		line.Color = new Gradient( light.Select( ( color, i ) =>
			new Gradient.ColorFrame( i / (light.Count - 1f), color.WithAlpha( alpha ) ) ).ToArray() );
	}

	/// <summary>White without baked light.</summary>
	internal Color SampleLight( float fraction )
	{
		if ( Light is not { Count: > 1 } ) return Color.White;
		float sample = fraction * (Light.Count - 1);
		int lower = System.Math.Min( (int)sample, Light.Count - 2 );
		return Color.Lerp( Light[lower], Light[lower + 1], sample - lower );
	}
}
