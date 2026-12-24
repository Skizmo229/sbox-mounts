using System;

namespace Source1;

/// <summary>
/// Source's visibility proxy, for a glow that is drawn over everything (Source's $ignorez): the glow is shown only while the camera can see
/// the effect's own position. The sprites are drawn in the overlay layer, and a trace from the camera hides them behind walls.
/// </summary>
[Title( "Source Particle Visibility Proxy" )]
[Category( "Source 1" )]
public sealed class SourceParticleVisibilityProxy : Component
{
	/// <summary>Radius of the proxy's sphere, in inches. An effect that is less than this far inside a wall still counts as seen.</summary>
	[Property] public float Radius { get; set; } = 1;

	protected override void OnPreRender()
	{
		if ( Scene.Camera is not { } camera ) return;
		var eye = camera.WorldPosition;
		var target = WorldPosition;
		var toward = (eye - target).Normal;
		var seen = !Scene.Trace.Ray( eye, target + toward * MathF.Max( Radius, 1 ) )
			.WithoutTags( "player", "npc", "trigger", "projectile", "debris", "playerclip" ).Run().Hit;
		foreach ( var renderer in Components.GetAll<ParticleSpriteRenderer>( FindMode.EverythingInSelf ) )
		{
			renderer.RenderOptions.Game = false;
			renderer.RenderOptions.Overlay = seen;
		}
	}
}
