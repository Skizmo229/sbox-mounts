namespace Source1;

/// <summary>
/// Ends particles before their time, such as when a raindrop meets the ground. Initializers ask for it. A changed DeathTime doesn't last,
/// because the engine works it out again every step.
/// </summary>
[Title( "Source Particle Lifetimes" )]
[Category( "Source 1" )]
[Icon( "timer" )]
public sealed class SourceParticleLifetimes : ParticleController
{
	/// <summary>Also the lock for both fields.</summary>
	readonly List<(Particle Particle, float Born, float Time)> _endings = [];
	/// <summary>Since the last step.</summary>
	readonly HashSet<Particle> _culled = [];

	/// <summary>Has no effect on a particle that was culled.</summary>
	internal void SetEndTime( Particle particle, float time )
	{
		lock ( _endings )
			if ( !_culled.Contains( particle ) ) _endings.Add( (particle, particle.BornTime, time) );
	}

	internal void Cull( Particle particle )
	{
		particle.Kill();
		lock ( _endings )
		{
			_culled.Add( particle );
			_endings.Add( (particle, particle.BornTime, float.NegativeInfinity) );
		}
	}

	internal bool IsCulled( Particle particle )
	{
		lock ( _endings ) return _culled.Contains( particle );
	}

	protected override void OnBeforeStep( float delta )
	{
		lock ( _endings )
		{
			_culled.Clear();
			var now = ParticleEffect.IsValid() && ParticleEffect.Timing == ParticleEffect.TimingMode.RealTime ? RealTime.Now : Time.Now;
			for ( var i = _endings.Count - 1; i >= 0; i-- )
			{
				var (particle, born, time) = _endings[i];
				// The engine has reused the particle for a new one
				if ( particle.BornTime != born ) _endings.RemoveAt( i );
				else if ( time <= now )
				{
					particle.Kill();
					_endings.RemoveAt( i );
				}
			}
		}
	}

	protected override void OnDisabled()
	{
		lock ( _endings )
		{
			_endings.Clear();
			_culled.Clear();
		}
		base.OnDisabled();
	}
}
