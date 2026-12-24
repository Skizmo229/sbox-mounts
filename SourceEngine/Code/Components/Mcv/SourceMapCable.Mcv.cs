namespace Source1;

public sealed partial class SourceMapCable
{
	/// <summary>How much a texel of a cutout cable has to cover to be drawn.</summary>
	[Property] public float AlphaReference { get; set; } = 0.7f;

	/// <summary>How hard an env_wind of a given speed pushes on a cable, as in <see cref="SampleWind"/>.</summary>
	internal const float WindPush = 10;

	/// <summary>What a cable is drawn with.</summary>
	internal readonly record struct Appearance( Texture Texture, Material Cutout, float AlphaReference, bool CastsShadows );
#pragma warning disable CS0618
	internal Appearance Look => new( line.Texturing.Texture, line.Texturing.Material, AlphaReference, line.CastShadows );
#pragma warning restore CS0618
	/// <summary>To each side of the middle.</summary>
	internal float Width => line.Width.Evaluate( 0 );
	internal float TextureLength => line.Texturing.UnitsPerTexture;
	internal bool Sways => !NoWind && NodeCount != 2;

	/// <summary>Whether <see cref="MapCables"/> draws this one along with the others.</summary>
	internal bool IsDrawnTogether { get; private set; }

	/// <summary>Whether nothing but the wind moves it.</summary>
	internal bool CanBeStill => line.IsValid() && LocalPoints is { Count: >= 2 } && line is { Opaque: true, Additive: false } && line.Texturing.Scroll == 0
		&& !EndFree && !StartReleased && !Collide && impulse == Vector3.Zero && !StartAnchor.IsValid() && !EndAnchor.IsValid();

	/// <summary>Leaves the drawing to something else, for as long as it can.</summary>
	/// <returns>Where it hangs in the world.</returns>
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

	internal void DrawAlone()
	{
		IsDrawnTogether = false;
		lastTransform = null;
		if ( line.IsValid() ) line.Enabled = true;
	}

	/// <summary>Whether <see cref="MapCables"/> goes on drawing this one. It draws itself again from the moment something moves it.</summary>
	bool StaysDrawnTogether()
	{
		if ( !IsDrawnTogether ) return false;
		if ( CanBeStill && lastTransform == WorldTransform ) return true;
		DrawAlone();
		return false;
	}
}
