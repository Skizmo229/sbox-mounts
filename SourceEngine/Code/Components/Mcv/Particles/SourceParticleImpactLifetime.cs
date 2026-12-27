using System;

namespace Source1;

/// <summary>
/// Source's "Lifetime from Time to Impact": a particle lives until its flight meets the world. Child systems that start at the impacts,
/// such as splashes, get them from here. A particle that starts under a roof is culled.
/// </summary>
[Title( "Source Particle Impact Lifetime" )]
[Category( "Source 1" )]
[Icon( "vertical_align_bottom" )]
public sealed class SourceParticleImpactLifetime : SourceParticleInitializer
{
	/// <summary>How far ahead a particle's flight is traced, in inches.</summary>
	[Property] public float TraceLength { get; set; } = 1024;
	/// <summary>Start of the trace along the flight, in inches. A negative number finds a roof above the particle.</summary>
	[Property] public float TraceOffset { get; set; }
	/// <summary>Scales the way to the impact on each axis.</summary>
	[Property] public Vector3 Bias { get; set; } = Vector3.One;
	/// <summary>A flight within this many inches of an earlier trace reuses its impact.</summary>
	[Property] public float ReuseTolerance { get; set; }
	/// <summary>Number of impacts and traces that are kept.</summary>
	[Property] public int MaxCachedPoints { get; set; } = 16;
	/// <summary>Off when a later initializer sets the lifetime. Impacts are still kept, and particles under a roof culled.</summary>
	[Property] public bool SetsLifetime { get; set; } = true;
	/// <summary>Ends the particles.</summary>
	[Property] public SourceParticleLifetimes Lifetimes { get; set; }

	/// <summary>For the fields below. Particles are also created on worker threads.</summary>
	readonly object _lock = new();
	readonly List<(Vector3 Start, Vector3 Direction, Vector3 Impact)> _traces = [];
	readonly List<Vector3> _impacts = [];
	int _nextImpact;

	/// <summary>A random one of the kept impacts, or null.</summary>
	internal Vector3? PickImpact()
	{
		lock ( _lock ) return _impacts.Count == 0 ? null : _impacts[Game.Random.Int( 0, _impacts.Count - 1 )];
	}

	protected override void OnDisabled()
	{
		lock ( _lock )
		{
			_traces.Clear();
			_impacts.Clear();
		}
	}

	internal override void Initialize( Particle particle )
	{
		var velocity = particle.Velocity;
		var speed = velocity.Length;
		if ( speed <= 0 || !Lifetimes.IsValid() || Lifetimes.IsCulled( particle ) ) return;
		var direction = velocity / speed;
		var position = particle.Position;
		if ( FindImpact( position, direction ) is not { } impact ) return;

		// At or behind the start, the particle is under something
		var distance = (impact - position).Dot( direction );
		if ( distance <= 0 )
		{
			Lifetimes.Cull( particle );
			return;
		}
		lock ( _lock )
		{
			if ( _impacts.Count < Math.Max( MaxCachedPoints, 1 ) ) _impacts.Add( impact );
			else _impacts[_nextImpact++ % _impacts.Count] = impact;
		}
		if ( SetsLifetime ) Lifetimes.SetEndTime( particle, particle.BornTime + ((impact - position) * Bias).Length / speed );
	}

	Vector3? FindImpact( Vector3 position, Vector3 direction )
	{
		if ( ReuseTolerance > 0 && FindCachedImpact( position, direction ) is { } reused ) return reused;

		var start = position + direction * TraceOffset;
		var hit = Scene.Trace.Ray( start, position + direction * TraceLength )
			.WithoutTags( "trigger", "player", "npc", "debris", "ragdoll", "playerclip" ).Run();
		if ( !hit.Hit && !hit.StartedSolid ) return null;
		var point = hit.StartedSolid ? start : hit.HitPosition;
		lock ( _lock )
		{
			if ( _traces.Count >= Math.Max( MaxCachedPoints, 1 ) ) _traces.RemoveAt( 0 );
			_traces.Add( (start, direction, point) );
		}
		return point;
	}

	/// <summary>
	/// The impact of an earlier trace nearby in about the same direction, or null. The surface counts as equally far along both flights.
	/// </summary>
	Vector3? FindCachedImpact( Vector3 position, Vector3 direction )
	{
		lock ( _lock )
		{
			foreach ( var trace in _traces )
			{
				var aside = trace.Start - position;
				if ( trace.Direction.Dot( direction ) < 0.99f ) continue;
				if ( (aside - direction * aside.Dot( direction )).Length > ReuseTolerance ) continue;
				return position + direction * (trace.Impact - position).Dot( direction );
			}
		}
		return null;
	}
}
