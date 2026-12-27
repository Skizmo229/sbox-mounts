using System;

namespace Source1;

/// <summary>Keeps a sprite's size on the screen within its material's limits ($minsize and $maxsize).</summary>
[Category( "Source 1" )]
public sealed class SourceParticleApparentSize : ParticleController
{
	/// <summary>Smallest and largest radius, as fractions of the distance from the camera.</summary>
	[Property] public Vector2 Limits { get; set; }

	protected override void OnAfterStep( float delta )
	{
		if ( Scene.Camera is not { } camera ) return;
		var eye = camera.WorldPosition;
		foreach ( var p in ParticleEffect.Particles )
		{
			var (radius, distance) = (p.Size.x * 0.5f, p.Position.Distance( eye ));
			if ( radius > 0 ) p.Size *= Math.Clamp( radius, Limits.x * distance, Limits.y * distance ) / radius;
		}
	}
}
