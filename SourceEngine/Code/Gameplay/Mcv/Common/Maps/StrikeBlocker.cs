namespace Source1.Mcv;

/// <summary>A map's func_airstrike_blocker: a box that binoculars can't call a strike into.</summary>
[Hide]
public sealed class StrikeBlocker : Component
{
	/// <summary>Size of the box in inches, centered on this object.</summary>
	[Property] public Vector3 Size { get; set; }

	internal static bool IsBlocked( Scene scene, Vector3 point ) =>
		scene.GetAllComponents<StrikeBlocker>()
			.Any( blocker => BBox.FromPositionAndSize( blocker.WorldPosition, blocker.Size ).Contains( point ) );
}
