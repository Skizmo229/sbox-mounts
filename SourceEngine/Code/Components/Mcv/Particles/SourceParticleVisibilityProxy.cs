using System;

namespace Source1;

/// <summary>
/// Source's visibility proxy, for a glow drawn over everything ($ignorez): it is in the overlay layer, and hidden while the camera can't
/// see the effect's origin.
/// </summary>
[Title( "Source Particle Visibility Proxy" )]
[Category( "Source 1" )]
public sealed class SourceParticleVisibilityProxy : Component
{
	/// <summary>In inches. An effect that is less than this far inside a wall still counts as visible.</summary>
	[Property] public float Radius { get; set; } = 1;

	SourceParticleDrawDistance _drawDistance;

	protected override void OnStart() => _drawDistance = GetComponentInParent<SourceParticleDrawDistance>( true );

	protected override void OnPreRender()
	{
		if ( Scene.Camera is not { } camera ) return;
		var eye = camera.WorldPosition;
		var target = WorldPosition;
		var toward = (eye - target).Normal;
		var isVisible = _drawDistance is not { IsHidden: true } && !Scene.Trace.Ray( eye, target + toward * MathF.Max( Radius, 1 ) )
			.WithoutTags( "player", "npc", "trigger", "projectile", "debris", "playerclip" ).Run().Hit;
		foreach ( var renderer in Components.GetAll<ParticleSpriteRenderer>( FindMode.EverythingInSelf ) )
		{
			renderer.RenderOptions.Game = false;
			renderer.RenderOptions.Overlay = isVisible;
		}
	}
}
