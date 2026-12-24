namespace Source1;

/// <summary>
/// Ends particles before their lifetime runs out: at once (<see cref="Cull"/>), or at a set time (<see cref="Set"/>), such as when a
/// raindrop meets the ground. The steps that run when a particle is made ask for this. Setting a particle's DeathTime doesn't last, because
/// the engine works it out again every step, so this component kills the particle itself.
/// </summary>
[Title( "Source Particle Lifetimes" )]
[Category( "Source 1" )]
[Icon( "timer" )]
public sealed class SourceParticleLifetimes : ParticleController
{
	/// <summary>The particles to end, when each was made, and when it ends. Also the lock for both fields.</summary>
	readonly List<(Particle Particle, float Born, float Time)> endings = [];
	/// <summary>The particles that were culled since the last step.</summary>
	readonly HashSet<Particle> culled = [];

	/// <summary>Has a particle end at a time, unless it was culled.</summary>
	internal void Set( Particle particle, float time )
	{
		lock ( endings )
			if ( !culled.Contains( particle ) ) endings.Add( (particle, particle.BornTime, time) );
	}

	/// <summary>Ends a particle at once.</summary>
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
			var now = ParticleEffect.IsValid() && ParticleEffect.Timing == ParticleEffect.TimingMode.RealTime ? RealTime.Now : Time.Now;
			for ( var i = endings.Count - 1; i >= 0; i-- )
			{
				var (particle, born, time) = endings[i];
				// The engine reuses a particle that has ended for a new one, which has another birth time.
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
