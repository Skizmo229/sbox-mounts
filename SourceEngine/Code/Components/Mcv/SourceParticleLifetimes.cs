namespace Source1;

/// <summary>
/// Ends particles earlier than their lifetime, as steps run when they are created chose: at once when culled, or when they reach a time,
/// such as when a raindrop meets the ground. The engine works each particle's death time out again every step, so it is ended instead.
/// </summary>
[Title( "Source Particle Lifetimes" )]
[Category( "Source 1" )]
[Icon( "timer" )]
public sealed class SourceParticleLifetimes : ParticleController
{
	readonly List<(Particle Particle, float Born, float Time)> endings = [];
	readonly HashSet<Particle> culled = [];

	/// <summary>The particle ends at this time, unless it was culled.</summary>
	internal void Set( Particle particle, float time )
	{
		lock ( endings )
			if ( !culled.Contains( particle ) ) endings.Add( (particle, particle.BornTime, time) );
	}

	internal void Cull( Particle particle )
	{
		particle.Kill();
		lock ( endings )
		{
			culled.Add( particle );
			endings.Add( (particle, particle.BornTime, float.NegativeInfinity) );
		}
	}

	internal bool IsCulled( Particle particle )
	{
		lock ( endings ) return culled.Contains( particle );
	}

	protected override void OnBeforeStep( float delta )
	{
		lock ( endings )
		{
			culled.Clear();
			var now = ParticleEffect.IsValid() ? ParticleEffect.Timing == ParticleEffect.TimingMode.RealTime ? RealTime.Now : Time.Now : Time.Now;
			for ( var i = endings.Count - 1; i >= 0; i-- )
			{
				var (particle, born, time) = endings[i];
				// A particle that has ended is reused for a new one.
				if ( particle.BornTime != born ) endings.RemoveAt( i );
				else if ( time <= now )
				{
					particle.Kill();
					endings.RemoveAt( i );
				}
			}
		}
	}

	protected override void OnDisabled()
	{
		lock ( endings )
		{
			endings.Clear();
			culled.Clear();
		}
		base.OnDisabled();
	}
}
