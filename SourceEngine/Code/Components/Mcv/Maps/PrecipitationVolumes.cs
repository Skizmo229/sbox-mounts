using System;

namespace Source1;

/// <summary>
/// The boxes that particle precipitation is traced against, which CS:GO calls ray trace environments: the volumes ("PRECIPITATION") and the
/// blockers ("PRECIPITATIONBLOCKER"). Particles are also created on worker threads, so traces read arrays that are replaced as a whole.
/// </summary>
internal static class PrecipitationVolumes
{
	/// <summary>Where a ray meets a box, and the outward normal there.</summary>
	internal readonly record struct Hit( float Distance, Vector3 Normal );

	static readonly List<(Component Owner, BBox Box, bool IsBlocker)> _entries = [];
	static (Scene Scene, BBox Box)[] _volumes = [];
	static (Scene Scene, BBox Box)[] _blockers = [];

	internal static void Add( Component owner, BBox box, bool isBlocker )
	{
		lock ( _entries )
		{
			_entries.RemoveAll( entry => entry.Owner == owner );
			_entries.Add( (owner, box, isBlocker) );
			UpdateSnapshots();
		}
	}

	internal static void Remove( Component owner )
	{
		lock ( _entries )
		{
			_entries.RemoveAll( entry => entry.Owner == owner );
			UpdateSnapshots();
		}
	}

	static void UpdateSnapshots()
	{
		_volumes = _entries.Where( entry => !entry.IsBlocker ).Select( entry => (entry.Owner.Scene, entry.Box) ).ToArray();
		_blockers = _entries.Where( entry => entry.IsBlocker ).Select( entry => (entry.Owner.Scene, entry.Box) ).ToArray();
	}

	/// <summary>Null if the ray starts inside the box or doesn't reach it.</summary>
	internal static float? FindEntryDistance( BBox box, Vector3 start, Vector3 direction, float length ) =>
		TryIntersect( box, start, direction, out var entry, out _ ) && entry.Distance >= 0 && entry.Distance <= length
			? entry.Distance
			: null;

	/// <summary>The first face of a volume or blocker that a ray hits. From inside a box, that is the face the ray leaves by.</summary>
	/// <param name="direction">One unit long.</param>
	internal static Hit? FindHit( Scene scene, bool hitBlockers, Vector3 start, Vector3 direction, float length )
	{
		Hit? nearest = null;
		foreach ( var (owner, box) in hitBlockers ? _blockers : _volumes )
		{
			if ( owner != scene || !TryIntersect( box, start, direction, out var entry, out var exit ) ) continue;
			var hit = entry.Distance >= 0 ? entry : exit;
			if ( hit.Distance < 0 || hit.Distance > length || hit.Distance >= nearest?.Distance ) continue;
			nearest = hit;
		}
		return nearest;
	}

	/// <summary>The distance to the entry is negative for a ray that starts inside.</summary>
	static bool TryIntersect( BBox box, Vector3 start, Vector3 direction, out Hit entry, out Hit exit )
	{
		entry = new( float.MinValue, default );
		exit = new( float.MaxValue, default );
		ReadOnlySpan<float> origin = [start.x, start.y, start.z];
		ReadOnlySpan<float> step = [direction.x, direction.y, direction.z];
		ReadOnlySpan<float> mins = [box.Mins.x, box.Mins.y, box.Mins.z];
		ReadOnlySpan<float> maxs = [box.Maxs.x, box.Maxs.y, box.Maxs.z];
		for ( var axis = 0; axis < 3; axis++ )
		{
			// Parallel to these two faces: the ray is always between them, or never
			if ( MathF.Abs( step[axis] ) < 1e-6f )
			{
				if ( origin[axis] < mins[axis] || origin[axis] > maxs[axis] ) return false;
				continue;
			}
			var near = new Hit( (mins[axis] - origin[axis]) / step[axis], AxisNormal( axis, -1 ) );
			var far = new Hit( (maxs[axis] - origin[axis]) / step[axis], AxisNormal( axis, 1 ) );
			if ( near.Distance > far.Distance ) (near, far) = (far, near);
			if ( near.Distance > entry.Distance ) entry = near;
			if ( far.Distance < exit.Distance ) exit = far;
			if ( entry.Distance > exit.Distance ) return false;
		}
		return exit.Distance >= 0;
	}

	static Vector3 AxisNormal( int axis, float sign ) => axis switch
	{
		0 => new( sign, 0, 0 ),
		1 => new( 0, sign, 0 ),
		_ => new( 0, 0, sign )
	};
}
