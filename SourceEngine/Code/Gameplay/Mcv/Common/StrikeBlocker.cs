namespace Source1.Mcv;

/// <summary>A map's func_airstrike_blocker: a box in which no strike can be called.</summary>
[Hide]
public sealed class StrikeBlocker : Component
{
	[Property] public Vector3 Size { get; set; }

	internal static bool Covers( Scene scene, Vector3 point ) =>
		scene.GetAllComponents<StrikeBlocker>().Any( blocker => BBox.FromPositionAndSize( blocker.WorldPosition, blocker.Size ).Contains( point ) );
}
