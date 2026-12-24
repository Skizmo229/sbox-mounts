namespace Source1;

// A cable's own light (SourceGameMount.LightsRopes), and what MapCables needs to draw all of a map's still cables at once.
public sealed partial class SourceMapCable
{
	/// <summary>How hard an env_wind of a given speed pushes on a cable, as in <see cref="SampleWind"/>.</summary>
	internal const float WindPush = 10;

	/// <summary>The opacity below which a texel of a cutout cable isn't drawn.</summary>
	[Property] public float AlphaReference { get; set; } = 0.7f;

	/// <summary>
	/// The light at points evenly spaced along the cable, from its start to its end. Null for a cable without light of its own.
	/// </summary>
	[Property] public List<Color> Light { get; set; }

	/// <summary>Where the cable's nodes are while it hangs still, relative to the cable's object.</summary>
	internal IEnumerable<Vector3> HangingPoints
	{
		get
		{
			int count = System.Math.Clamp( NodeCount, 2, 10 );
			return Enumerable.Range( 0, count ).Select( i => SamplePath( i / (count - 1f) ) );
		}
	}

	/// <summary>Gives the cable light of its own, at points evenly spaced along it.</summary>
	internal void SetLight( List<Color> light )
	{
		Light = light;
		var line = GetComponent<LineRenderer>( true );
#pragma warning disable CS0618
		// Cutout cables take their light from the scene
		if ( line.Texturing.Material.IsValid() ) return;
#pragma warning restore CS0618
		var alpha = line.Color.Evaluate( 0 ).a;
		line.Color = new Gradient( light.Select( ( color, i ) =>
			new Gradient.ColorFrame( i / (light.Count - 1f), color.WithAlpha( alpha ) ) ).ToArray() );
	}

	/// <summary>The cable's light at a point along it, or white for a cable without light of its own.</summary>
	/// <param name="t">0 at the cable's start, 1 at its end.</param>
	internal Color LightAt( float t )
	{
		if ( Light is not { Count: > 1 } ) return Color.White;
		float at = t * (Light.Count - 1);
		int lower = System.Math.Min( (int)at, Light.Count - 2 );
		return Color.Lerp( Light[lower], Light[lower + 1], at - lower );
	}

	/// <summary>What a cable is drawn with. Cables with the same appearance can be drawn together.</summary>
	/// <param name="Texture">The cable's texture.</param>
	/// <param name="Cutout">The cable's own material when its texture has holes, or null.</param>
	/// <param name="AlphaReference">The opacity below which a texel of a cutout cable isn't drawn.</param>
	/// <param name="CastsShadows">Whether the cable casts shadows.</param>
	internal readonly record struct Appearance( Texture Texture, Material Cutout, float AlphaReference, bool CastsShadows );
#pragma warning disable CS0618
	internal Appearance Look => new( line.Texturing.Texture, line.Texturing.Material, AlphaReference, line.CastShadows );
#pragma warning restore CS0618
	/// <summary>How far the cable reaches to each side of its middle, in inches.</summary>
	internal float Width => line.Width.Evaluate( 0 );
	/// <summary>The length of cable that one repeat of the texture covers, in inches.</summary>
	internal float TextureLength => line.Texturing.UnitsPerTexture;
	/// <summary>Whether the wind can swing the cable. A cable with only two nodes is pulled straight.</summary>
	internal bool Sways => !NoWind && NodeCount != 2;

	/// <summary>Whether <see cref="MapCables"/> draws this cable along with the others. Otherwise the cable draws itself.</summary>
	internal bool IsDrawnTogether { get; private set; }

	/// <summary>Whether nothing but the wind moves the cable, so that <see cref="MapCables"/> can draw it.</summary>
	internal bool CanBeStill => line.IsValid() && LocalPoints is { Count: >= 2 }
		&& line is { Opaque: true, Additive: false } && line.Texturing.Scroll == 0
		&& !EndFree && !StartReleased && !Collide && impulse == Vector3.Zero && !StartAnchor.IsValid() && !EndAnchor.IsValid();

	/// <summary>Stops the cable from drawing itself, so that <see cref="MapCables"/> can draw it.</summary>
	/// <returns>The points that the cable hangs by, in the world.</returns>
	internal List<Vector3> DrawTogether()
	{
		IsDrawnTogether = true;
		nodes = null;
		settling = false;
		line.Enabled = false;
		lastTransform = WorldTransform;
		DrawStill( WorldTransform );
		return line.VectorPoints;
	}

	/// <summary>Has the cable draw itself again.</summary>
	internal void DrawAlone()
	{
		IsDrawnTogether = false;
		lastTransform = null;
		if ( line.IsValid() ) line.Enabled = true;
	}

	/// <summary>
	/// Whether <see cref="MapCables"/> goes on drawing this cable. From the moment that something moves the cable, it draws itself again.
	/// </summary>
	bool StaysDrawnTogether()
	{
		if ( !IsDrawnTogether ) return false;
		if ( CanBeStill && lastTransform == WorldTransform ) return true;
		DrawAlone();
		return false;
	}
}
