using System;

namespace Source1;

/// <summary>
/// Source's "Lifetime from Time to Impact": a new particle lives until its flight meets the world, and the impact points are kept for
/// children placed at them, such as splashes. A particle that starts under a roof is culled.
/// </summary>
[Title( "Source Particle Impact Lifetime" )]
[Category( "Source 1" )]
[Icon( "vertical_align_bottom" )]
public sealed class SourceParticleImpactLifetime : SourceParticleInitializer
{
	/// <summary>How far ahead of its start the flight is traced.</summary>
	[Property] public float Length { get; set; } = 1024;
	/// <summary>Where along the flight the trace starts, before the particle when negative, to find a roof above it.</summary>
	[Property] public float Offset { get; set; }
	/// <summary>Scales the way to the impact on each axis, ending the particle a little before it.</summary>
	[Property] public Vector3 Bias { get; set; } = Vector3.One;
	/// <summary>A trace started this close to an earlier one reuses its impact.</summary>
	[Property] public float Tolerance { get; set; }
	/// <summary>How many impact points are kept.</summary>
	[Property] public int Cached { get; set; } = 16;
	/// <summary>False when a later step chooses the lifetime: the impact still culls particles under a roof and is kept.</summary>
	[Property] public bool SetsLifetime { get; set; } = true;
	[Property] public SourceParticleLifetimes Lifetimes { get; set; }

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

		// How far along the flight the impact lies; at or behind the start the particle is under something.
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

	Vector3? Impact( Vector3 position, Vector3 direction )
	{
		if ( Tolerance > 0 )
		{
			lock ( gate )
			{
				foreach ( var trace in traces )
				{
					var aside = trace.Start - position;
					if ( trace.Direction.Dot( direction ) < 0.99f || (aside - direction * aside.Dot( direction )).Length > Tolerance ) continue;
					// The same surface, met as far along this particle's own line.
					return position + direction * (trace.Impact - position).Dot( direction );
				}
			}
		}

		var start = position + direction * Offset;
		var hit = Scene.Trace.Ray( start, position + direction * Length ).WithoutTags( "trigger", "player", "npc", "debris", "ragdoll", "playerclip" ).Run();
		if ( !hit.Hit && !hit.StartedSolid ) return null;
		var point = hit.StartedSolid ? start : hit.HitPosition;
		lock ( gate )
		{
			if ( traces.Count >= Math.Max( Cached, 1 ) ) traces.RemoveAt( 0 );
			traces.Add( (start, direction, point) );
		}
		return point;
	}
}
