using System;

namespace Source1;

/// <summary>
/// The boxes that particle precipitation tests against, which CS:GO calls ray trace environments: the precipitation volumes themselves
/// ("PRECIPITATION") and the blockers ("PRECIPITATIONBLOCKER"). Particles are made on other threads too, so <see cref="Publish"/> replaces
/// whole arrays and nobody reads the list.
/// </summary>
internal static class PrecipitationVolumes
{
	static readonly List<(Component Owner, BBox Box, bool Blocking)> entries = [];
	static (Scene Scene, BBox Box)[] volumes = [];
	static (Scene Scene, BBox Box)[] blockers = [];

	public static void Add( Component owner, BBox box, bool blocking )
	{
		lock ( entries )
		{
			entries.RemoveAll( entry => entry.Owner == owner );
			entries.Add( (owner, box, blocking) );
			Publish();
		}
	}

	public static void Remove( Component owner )
	{
		lock ( entries )
		{
			entries.RemoveAll( entry => entry.Owner == owner );
			Publish();
		}
	}

	/// <summary>Copies the list into the arrays that the tests read.</summary>
	static void Publish()
	{
		volumes = entries.Where( entry => !entry.Blocking ).Select( entry => (entry.Owner.Scene, entry.Box) ).ToArray();
		blockers = entries.Where( entry => entry.Blocking ).Select( entry => (entry.Owner.Scene, entry.Box) ).ToArray();
	}

	/// <summary>
	/// The distance along a ray at which it enters a box, or null when it starts inside the box or doesn't reach it within the length.
	/// </summary>
	public static float? Enter( BBox box, Vector3 start, Vector3 direction, float length ) =>
		Intersect( box, start, direction, out var near, out _, out _, out _ ) && near >= 0 && near <= length ? near : null;

	/// <summary>
	/// Finds the first face of the scene's volumes or blockers that a ray meets. A ray that starts inside a box meets the face it leaves
	/// by.
	/// </summary>
	/// <param name="scene">The scene whose boxes count.</param>
	/// <param name="blocking">True tests the blockers, false the precipitation volumes.</param>
	/// <param name="start">Where the ray starts.</param>
	/// <param name="direction">The ray's direction, one unit long.</param>
	/// <param name="length">How far the ray goes.</param>
	/// <param name="distance">How far along the ray the face is.</param>
	/// <param name="normal">The face's outward normal.</param>
	public static bool Hit( Scene scene, bool blocking, Vector3 start, Vector3 direction, float length,
		out float distance, out Vector3 normal )
	{
		distance = float.MaxValue;
		normal = default;
		foreach ( var (owner, box) in blocking ? blockers : volumes )
		{
			if ( owner != scene
				|| !Intersect( box, start, direction, out var near, out var far, out var enterNormal, out var leaveNormal ) ) continue;
			var (at, face) = near >= 0 ? (near, enterNormal) : (far, leaveNormal);
			if ( at < 0 || at > length || at >= distance ) continue;
			distance = at;
			normal = face;
		}
		return distance <= length;
	}

	/// <summary>
	/// Where a ray enters and leaves a box, and the outward normals of the two faces it does so through. <paramref name="near"/> is
	/// negative for a ray that starts inside. False when the ray misses the box.
	/// </summary>
	static bool Intersect( BBox box, Vector3 start, Vector3 direction,
		out float near, out float far, out Vector3 enterNormal, out Vector3 leaveNormal )
	{
		near = float.MinValue;
		far = float.MaxValue;
		enterNormal = leaveNormal = default;
		ReadOnlySpan<float> origin = [start.x, start.y, start.z];
		ReadOnlySpan<float> step = [direction.x, direction.y, direction.z];
		ReadOnlySpan<float> mins = [box.Mins.x, box.Mins.y, box.Mins.z];
		ReadOnlySpan<float> maxs = [box.Maxs.x, box.Maxs.y, box.Maxs.z];
		for ( var axis = 0; axis < 3; axis++ )
		{
			// Parallel to these two faces: the ray is between them all the way, or never
			if ( MathF.Abs( step[axis] ) < 1e-6f )
			{
				if ( origin[axis] < mins[axis] || origin[axis] > maxs[axis] ) return false;
				continue;
			}
			var enter = (mins[axis] - origin[axis]) / step[axis];
			var leave = (maxs[axis] - origin[axis]) / step[axis];
			var enterFace = Axis( axis, -1 );
			var leaveFace = Axis( axis, 1 );
			if ( enter > leave ) (enter, leave, enterFace, leaveFace) = (leave, enter, leaveFace, enterFace);
			if ( enter > near ) { near = enter; enterNormal = enterFace; }
			if ( leave < far ) { far = leave; leaveNormal = leaveFace; }
			if ( near > far ) return false;
		}
		return far >= 0;
	}

	static Vector3 Axis( int axis, float value ) => axis switch
	{
		0 => new( value, 0, 0 ),
		1 => new( 0, value, 0 ),
		_ => new( 0, 0, value )
	};
}
