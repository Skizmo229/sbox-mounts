namespace Source1;

// What MapCables needs to draw resting cables in batches.
public sealed partial class SourceMapCable
{
	/// <summary>Force on a cable per unit of an env_wind's velocity, as in <see cref="SampleWind"/>.</summary>
	internal const float WindForceScale = 10;

	/// <summary>Opacity below which a texel of a cutout cable isn't drawn.</summary>
	[Property] public float AlphaReference { get; set; } = 0.7f;

	/// <summary>Cables with equal keys share a batch. The cutout material is null for a texture without holes.</summary>
	internal readonly record struct CableBatchKey( Texture Texture, Material CutoutMaterial, float AlphaReference, bool CastsShadows );
#pragma warning disable CS0618
	internal CableBatchKey BatchKey => new( line.Texturing.Texture, line.Texturing.Material, AlphaReference, line.CastShadows );
#pragma warning restore CS0618
	internal float HalfWidth => line.Width.Evaluate( 0 );
	/// <summary>Length of cable per repeat of the texture, in inches.</summary>
	internal float TextureLength => line.Texturing.UnitsPerTexture;
	/// <summary>A cable with only two nodes is pulled straight.</summary>
	internal bool CanSway => !NoWind && NodeCount != 2;

	/// <summary>Whether <see cref="MapCables"/> draws this cable.</summary>
	internal bool IsBatched { get; private set; }

	/// <summary>Whether at most the wind moves the cable.</summary>
	internal bool CanBatch => line.IsValid() && LocalPoints is { Count: >= 2 }
		&& line is { Opaque: true, Additive: false } && line.Texturing.Scroll == 0
		&& !EndFree && !StartReleased && !Collide && impulse == Vector3.Zero && !StartAnchor.IsValid() && !EndAnchor.IsValid();

	/// <returns>The points that the cable hangs by, in world space.</returns>
	internal List<Vector3> JoinBatch()
	{
		IsBatched = true;
		nodes = null;
		settling = false;
		line.Enabled = false;
		lastTransform = WorldTransform;
		DrawStill( WorldTransform );
		return line.VectorPoints;
	}

	internal void LeaveBatch()
	{
		IsBatched = false;
		lastTransform = null;
		if ( line.IsValid() ) line.Enabled = true;
	}

	/// <summary>Leaves the batch if something moves the cable.</summary>
	bool TryStayBatched()
	{
		if ( !IsBatched ) return false;
		if ( CanBatch && lastTransform == WorldTransform ) return true;
		LeaveBatch();
		return false;
	}
}
