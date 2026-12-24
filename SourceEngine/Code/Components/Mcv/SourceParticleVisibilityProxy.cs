using System;

namespace Source1;

/// <summary>
/// A glow drawn over everything (Source's $ignorez), shown only while its control point can be seen from the camera, as Source's
/// visibility proxy does. Drawn in the overlay layer; hidden behind walls by a trace from the camera.
/// </summary>
[Title( "Source Particle Visibility Proxy" )]
[Category( "Source 1" )]
public sealed class SourceParticleVisibilityProxy : Component
{
	/// <summary>The proxy sphere's radius: a point less than this inside a wall still counts as seen.</summary>
	[Property] public float Radius { get; set; } = 1;

	protected override void OnPreRender()
	{
		if ( Scene.Camera is not { } camera ) return;
		var eye = camera.WorldPosition;
		var target = WorldPosition;
		var toward = (eye - target).Normal;
		var seen = !Scene.Trace.Ray( eye, target + toward * MathF.Max( Radius, 1 ) ).WithoutTags( "player", "npc", "trigger", "projectile", "debris", "playerclip" ).Run().Hit;
		foreach ( var renderer in Components.GetAll<ParticleSpriteRenderer>( FindMode.EverythingInSelf ) )
		{
			renderer.RenderOptions.Game = false;
			renderer.RenderOptions.Overlay = seen;
		}
	}
}
