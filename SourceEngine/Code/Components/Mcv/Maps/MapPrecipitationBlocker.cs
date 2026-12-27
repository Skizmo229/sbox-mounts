namespace Source1;

/// <summary>A map's func_precipitation_blocker: a box that particle precipitation doesn't fall into or start below.</summary>
[Category( "Source 1" )]
public sealed class MapPrecipitationBlocker : Component
{
	/// <summary>Size of the box in inches, centered on this object.</summary>
	[Property] public Vector3 Size { get; set; }

	public BBox Bounds => BBox.FromPositionAndSize( WorldPosition, Size );

	protected override void OnEnabled() => PrecipitationVolumes.Add( this, Bounds, isBlocker: true );
	protected override void OnDisabled() => PrecipitationVolumes.Remove( this );
}
