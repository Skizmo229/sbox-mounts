using System;

namespace Source1;

/// <summary>
/// Joins the cells of a map (BSP leaves) into fewer boxes for light probes. s&amp;box searches all of a map's light probe volumes for each
/// moving model in every frame, and a map has thousands of cells. Two boxes are joined only if a single grid of probes gives about the same
/// light as the cells do, wherever somebody can be.
/// </summary>
internal sealed class LightProbeJoiner
{
	/// <summary>A cell of the map before it is joined.</summary>
	/// <param name="Lights">The world lights that shine directly on what is in it, as indices of the map's list.</param>
	internal readonly record struct Cell( int Leaf, BBox Bounds, int[] Lights );

	/// <summary>Cells that share one volume.</summary>
	internal sealed class Group( Cell cell )
	{
		public BBox Bounds = cell.Bounds;
		public readonly List<Cell> Cells = [cell];
		public int[] Lights = cell.Lights;
		/// <summary>Grows with each join, so that older entries of the queue can be told apart. -1 once it is part of another group.</summary>
		public int Version;
	}

	/// <summary>The engine keeps this many lights per probe.</summary>
	const int MaxLights = 4;
	const int MaxProbesPerAxis = 8;
	const int MaxProbes = 256;
	/// <summary>In inches. The same as in a cell on its own.</summary>
	const float ProbeSpacing = 32;
	/// <summary>In inches.</summary>
	const float TestPointSpacing = 48;
	/// <summary>In inches. Only a cell that is larger from the start makes a larger box.</summary>
	const float MaxBoxSize = 1024;
	/// <summary>In inches, between boxes that count as neighbors.</summary>
	const float MaxGap = 2;
	/// <summary>How much larger than its two parts together a joined box may be.</summary>
	const float MaxWaste = 4;
	const int MaxTries = 10;

	/// <summary>
	/// Largest difference that 95% of the test points in a box may have on any side, as it looks on the screen. 1 is the difference between
	/// black and the usual light of the map. Compared with the average of all sides instead, the dark side of a door would come out too bright.
	/// </summary>
	const float Tolerance = 0.2f;
	/// <summary>The same for the rest of the points.</summary>
	const float MaxDifference = 0.3f;
	const int MaxTestPointsPerAxis = 8;
	const int MaxTestPointsPerBox = 400;

	/// <summary>A place where somebody can be, and the ambient light there as it looks on the screen: one color for each side of a cube.</summary>
	readonly record struct TestPoint( Vector3 Position, Vector3[] Light );

	readonly BspFile _bsp;
	readonly List<Group> _groups;
	readonly HashSet<int> _leaves;
	/// <summary>By leaf.</summary>
	readonly Dictionary<int, (BBox Bounds, TestPoint[] Points)> _testPoints;
	/// <summary>The median of all test points, as it looks on the screen.</summary>
	readonly float _usualLight;

	public LightProbeJoiner( BspFile bsp, IEnumerable<Cell> cells )
	{
		_bsp = bsp;
		_groups = [.. cells.Select( cell => new Group( cell ) )];
		_leaves = [.. _groups.Select( group => group.Cells[0].Leaf )];
		_testPoints = _groups.ToDictionary( group => group.Cells[0].Leaf, group => (group.Bounds, CreateTestPoints( group.Cells[0] ).ToArray()) );
		var brightnesses = _testPoints.Values.SelectMany( cell => cell.Points ).Select( point => point.Light.Average( color => color.Length ) )
			.Order().ToArray();
		_usualLight = MathF.Max( brightnesses.ElementAtOrDefault( brightnesses.Length / 2 ), 0.01f );
	}

	/// <summary>Lets neighbors take in one box after the other, from the smallest up.</summary>
	public IReadOnlyList<Group> Join()
	{
		var queue = new PriorityQueue<(Group Group, int Version), float>( _groups.Select( group => ((group, 0), group.Bounds.Volume) ) );
		while ( queue.TryDequeue( out var next, out _ ) )
		{
			var (group, version) = next;
			if ( group.Version != version || FindHost( group ) is not { } host ) continue;
			host.Bounds = host.Bounds.AddBBox( group.Bounds );
			host.Cells.AddRange( group.Cells );
			host.Lights = [.. host.Lights.Union( group.Lights )];
			host.Version++;
			group.Version = -1;
			_groups.Remove( group );
			queue.Enqueue( (host, host.Version), host.Bounds.Volume );
		}
		return _groups;
	}

	/// <summary>The neighbor that can take in this group with the least empty space, or null.</summary>
	Group FindHost( Group group )
	{
		var reach = group.Bounds.Grow( MaxGap );
		return _groups.Where( other => other != group && other.Bounds.Overlaps( reach ) )
			.Select( other => (Group: other, Bounds: other.Bounds.AddBBox( group.Bounds )) )
			.Where( pair => GetLongestSide( pair.Bounds ) <= MathF.Max( MaxBoxSize, GetLongestSide( pair.Group.Bounds ) * 1.05f ) )
			.Select( pair => (pair.Group, pair.Bounds, Waste: pair.Bounds.Volume / (pair.Group.Bounds.Volume + group.Bounds.Volume)) )
			.Where( pair => pair.Waste <= MaxWaste )
			.OrderBy( pair => pair.Waste ).Take( MaxTries )
			.FirstOrDefault( pair => pair.Group.Lights.Union( group.Lights ).Count() <= MaxLights
				&& HasSameLight( pair.Bounds, pair.Group, group ) ).Group;
	}

	static float GetLongestSide( BBox box ) => MathF.Max( box.Size.x, MathF.Max( box.Size.y, box.Size.z ) );

	/// <summary>Number of probes along each side of a box.</summary>
	public static Vector3Int CountProbes( BBox bounds )
	{
		var size = bounds.Size;
		var counts = new Vector3Int( Count( size.x ), Count( size.y ), Count( size.z ) );
		while ( counts.x * counts.y * counts.z > MaxProbes )
		{
			var densest = Enumerable.Range( 0, 3 ).Where( axis => counts[axis] > 1 ).MinBy( axis => size[axis] / counts[axis] );
			counts[densest]--;
		}
		return counts;

		static int Count( float side ) => Math.Clamp( (int)MathF.Ceiling( side / ProbeSpacing ), 1, MaxProbesPerAxis );
	}

	/// <summary>Where a probe of the grid is.</summary>
	public static Vector3 GetProbePosition( BBox bounds, Vector3Int counts, int x, int y, int z ) =>
		bounds.Mins + bounds.Size * new Vector3( (x + 0.5f) / counts.x, (y + 0.5f) / counts.y, (z + 0.5f) / counts.z );

	/// <summary>
	/// Where a probe takes its light from: its own place, or the closest one in the group's cells if it is inside of a wall.
	/// </summary>
	public (int Leaf, Vector3 Position) FindLightSource( Vector3 position, IReadOnlyList<Cell> cells )
	{
		var leaf = _bsp.FindLeaf( position );
		if ( _leaves.Contains( leaf ) ) return (leaf, position);
		var closest = cells.MinBy( cell => cell.Bounds.ClosestPoint( position ).DistanceSquared( position ) );
		return (closest.Leaf, closest.Bounds.ClosestPoint( position ));
	}

	/// <summary>
	/// Points all over a cell, for comparing the light. The box around a cell can reach into others and into walls, and those points are left
	/// out.
	/// </summary>
	IEnumerable<TestPoint> CreateTestPoints( Cell cell )
	{
		var size = cell.Bounds.Size;
		var counts = new Vector3Int( Count( size.x ), Count( size.y ), Count( size.z ) );
		var positions = GetGrid( cell.Bounds, counts ).Where( position => _bsp.FindLeaf( position ) == cell.Leaf ).ToList();
		if ( positions.Count == 0 ) positions.Add( cell.Bounds.Center );
		return positions.Select( position =>
		{
			var light = new Vector3[6];
			_bsp.ambientLighting.Evaluate( cell.Leaf, position, light );
			return new TestPoint( position, [.. light.Select( ToScreen )] );
		} );

		static int Count( float side ) => Math.Clamp( (int)MathF.Ceiling( side / TestPointSpacing ), 1, MaxTestPointsPerAxis );
	}

	/// <summary>In the order of the probes' textures: X first, then Y and Z.</summary>
	static IEnumerable<Vector3> GetGrid( BBox bounds, Vector3Int counts )
	{
		for ( var z = 0; z < counts.z; z++ )
			for ( var y = 0; y < counts.y; y++ )
				for ( var x = 0; x < counts.x; x++ ) yield return GetProbePosition( bounds, counts, x, y, z );
	}

	/// <summary>Whether one grid of probes would do for a group and for the host that takes it in.</summary>
	/// <param name="bounds">Around both.</param>
	bool HasSameLight( BBox bounds, Group host, Group group )
	{
		var cells = host.Cells.Concat( group.Cells ).ToArray();
		var counts = CountProbes( bounds );
		var probes = new Vector3[counts.x * counts.y * counts.z * 6];
		var index = 0;
		foreach ( var position in GetGrid( bounds, counts ) )
		{
			var (leaf, source) = FindLightSource( position, cells );
			_bsp.ambientLighting.Evaluate( leaf, source, probes.AsSpan( index, 6 ) );
			index += 6;
		}
		// The group's own points first: they are few and mostly decide it, while a host can be as large as the sky
		return Fits( [.. group.Cells.SelectMany( cell => _testPoints[cell.Leaf].Points )] ) && Fits( FindTestPoints( bounds ) );

		bool Fits( List<TestPoint> points )
		{
			var larger = 0;
			foreach ( var point in points )
			{
				var difference = GetDifference( point, bounds, counts, probes );
				if ( difference > MaxDifference ) return false;
				if ( difference > Tolerance ) larger++;
			}
			return larger <= points.Count * 0.05f;
		}
	}

	List<TestPoint> FindTestPoints( BBox bounds )
	{
		var points = new List<TestPoint>();
		foreach ( var cell in _testPoints.Values )
		{
			if ( !cell.Bounds.Overlaps( bounds ) ) continue;
			foreach ( var point in cell.Points )
				if ( bounds.Contains( point.Position ) ) points.Add( point );
		}
		var step = points.Count / MaxTestPointsPerBox + 1;
		return step == 1 ? points : [.. points.Where( ( _, i ) => i % step == 0 )];
	}

	/// <summary>How much the light between the probes differs from the light of the cell, on the side where it differs most. See Tolerance.</summary>
	float GetDifference( TestPoint point, BBox bounds, Vector3Int counts, Vector3[] probes )
	{
		// As the graphics card blends the eight probes around a point
		var place = (point.Position - bounds.Mins) / bounds.Size;
		var (x, nextX, partX) = GetNeighbors( place.x, counts.x );
		var (y, nextY, partY) = GetNeighbors( place.y, counts.y );
		var (z, nextZ, partZ) = GetNeighbors( place.z, counts.z );
		var most = 0f;
		for ( var side = 0; side < 6; side++ )
		{
			var near = Blend( z );
			var light = Vector3.Lerp( near, nextZ == z ? near : Blend( nextZ ), partZ );
			most = MathF.Max( most, ToScreen( light ).Distance( point.Light[side] ) );

			Vector3 Blend( int layer ) => Vector3.Lerp( Vector3.Lerp( Get( x, y, layer ), Get( nextX, y, layer ), partX ),
				Vector3.Lerp( Get( x, nextY, layer ), Get( nextX, nextY, layer ), partX ), partY );
			Vector3 Get( int column, int row, int layer ) => probes[(column + counts.x * (row + counts.y * layer)) * 6 + side];
		}
		return most / _usualLight;
	}

	/// <summary>The eye sees a small difference in the dark as well as a large one in the light. Close enough to the screen's own curve.</summary>
	static Vector3 ToScreen( Vector3 light ) =>
		new( MathF.Sqrt( MathF.Max( light.x, 0 ) ), MathF.Sqrt( MathF.Max( light.y, 0 ) ), MathF.Sqrt( MathF.Max( light.z, 0 ) ) );

	/// <summary>The two probes on either side of a place along one axis, and how far it is from the first to the second.</summary>
	/// <param name="place">From 0 to 1 along the box.</param>
	static (int First, int Second, float Part) GetNeighbors( float place, int count )
	{
		var position = Math.Clamp( place * count - 0.5f, 0, count - 1 );
		var first = (int)position;
		return (first, Math.Min( first + 1, count - 1 ), position - first);
	}
}
