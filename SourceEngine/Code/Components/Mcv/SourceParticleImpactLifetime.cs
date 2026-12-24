using System;

namespace Source1;

/// <summary>
/// Source's "Lifetime from Time to Impact": a new particle lives until its flight meets the world. The impact points are kept for child
/// systems that start at them, such as splashes. A particle that starts under a roof is culled.
/// </summary>
[Title( "Source Particle Impact Lifetime" )]
[Category( "Source 1" )]
[Icon( "vertical_align_bottom" )]
public sealed class SourceParticleImpactLifetime : SourceParticleInitializer
{
	/// <summary>How far ahead of the particle's start its flight is traced, in inches.</summary>
	[Property] public float Length { get; set; } = 1024;
	/// <summary>
	/// Where the trace starts, in inches along the flight from the particle's start. A negative number starts it behind the particle, which
	/// finds a roof above it.
	/// </summary>
	[Property] public float Offset { get; set; }
	/// <summary>Scales the way to the impact on each axis. Below 1 the particle ends a little before the impact.</summary>
	[Property] public Vector3 Bias { get; set; } = Vector3.One;
	/// <summary>A particle whose flight passes within this many inches of an earlier trace reuses that trace's impact.</summary>
	[Property] public float Tolerance { get; set; }
	/// <summary>How many impact points and traces are kept.</summary>
	[Property] public int Cached { get; set; } = 16;
	/// <summary>
	/// Whether the impact sets the particle's lifetime. Off when a later step sets the lifetime; the impact point is still kept, and
	/// particles under a roof are still culled.
	/// </summary>
	[Property] public bool SetsLifetime { get; set; } = true;
	/// <summary>The component that ends the particles.</summary>
	[Property] public SourceParticleLifetimes Lifetimes { get; set; }

	/// <summary>Guards the three fields below, because particles are made on other threads too.</summary>
	readonly object gate = new();
	readonly List<(Vector3 Start, Vector3 Direction, Vector3 Impact)> traces = [];
	readonly List<Vector3> impacts = [];
	int nextImpact;

	/// <summary>A random kept impact point, if there is one.</summary>
	internal Vector3? RandomImpact()
	{
		lock ( gate ) return impacts.Count == 0 ? null : impacts[Game.Random.Int( 0, impacts.Count - 1 )];
	}

	protected override void OnDisabled()
	{
		lock ( gate )
		{
			traces.Clear();
			impacts.Clear();
		}
	}

	internal override void Initialize( Particle particle )
	{
		var velocity = particle.Velocity;
		var speed = velocity.Length;
		if ( speed <= 0 || !Lifetimes.IsValid() || Lifetimes.IsCulled( particle ) ) return;
		var direction = velocity / speed;
		var position = particle.Position;
		if ( Impact( position, direction ) is not { } impact ) return;

		// How far along the flight the impact lies. An impact at or behind the start means that the particle is under something.
		var along = (impact - position).Dot( direction );
		if ( along <= 0 )
		{
			Lifetimes.Cull( particle );
			return;
		}
		lock ( gate )
		{
			if ( impacts.Count < Math.Max( Cached, 1 ) ) impacts.Add( impact );
			else impacts[nextImpact++ % impacts.Count] = impact;
		}
		if ( SetsLifetime ) Lifetimes.Set( particle, particle.BornTime + ((impact - position) * Bias).Length / speed );
	}

	/// <summary>Where a flight meets the world, or null if it meets nothing within <see cref="Length"/>.</summary>
	Vector3? Impact( Vector3 position, Vector3 direction )
	{
		if ( Tolerance > 0 && ReusedImpact( position, direction ) is { } reused ) return reused;

		var start = position + direction * Offset;
		var hit = Scene.Trace.Ray( start, position + direction * Length )
			.WithoutTags( "trigger", "player", "npc", "debris", "ragdoll", "playerclip" ).Run();
		if ( !hit.Hit && !hit.StartedSolid ) return null;
		var point = hit.StartedSolid ? start : hit.HitPosition;
		lock ( gate )
		{
			if ( traces.Count >= Math.Max( Cached, 1 ) ) traces.RemoveAt( 0 );
			traces.Add( (start, direction, point) );
		}
		return point;
	}

	/// <summary>
	/// The impact of an earlier trace that went the same way close by, or null. The surface is taken to be as far along this particle's
	/// flight as along the earlier one.
	/// </summary>
	Vector3? ReusedImpact( Vector3 position, Vector3 direction )
	{
		lock ( gate )
		{
			foreach ( var trace in traces )
			{
				var aside = trace.Start - position;
				if ( trace.Direction.Dot( direction ) < 0.99f || (aside - direction * aside.Dot( direction )).Length > Tolerance ) continue;
				return position + direction * (trace.Impact - position).Dot( direction );
			}
		}
		return null;
	}
}
