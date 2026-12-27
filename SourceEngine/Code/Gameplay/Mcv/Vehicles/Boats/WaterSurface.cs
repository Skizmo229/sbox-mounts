namespace Source1.Mcv;

/// <summary>The water's surface around a boat.</summary>
/// <param name="Level">Height at the boat's origin, in inches.</param>
/// <param name="Slope">Rise per unit along the map's x and y.</param>
internal readonly record struct WaterSurface( float Level, Vector3 Slope )
{
	/// <summary>How far above and below a point water is looked for, in inches.</summary>
	const float SearchRange = 400;

	/// <summary>The water that a boat is in or over, or null. Water of the game's maps is flat, but the engine's can have waves.</summary>
	internal static WaterSurface? Find( Scene scene, Transform boat, List<Vector4> sections )
	{
		var (stern, bow) = (sections.Count > 0 ? sections[0].x : 0, sections.Count > 0 ? sections[^1].x * 0.7f : 0);
		Vector3 Place( float x, float y ) => boat.PointToWorld( new Vector3( x, y, 0 ) ).WithZ( boat.Position.z );
		var middle = boat.Position;
		if ( FindLevel( scene, middle ) is not { } level )
		{
			// When the boat crosses a bank, one end can already be in the water.
			if ( FindLevel( scene, Place( bow, 0 ) ) is { } ahead ) return new( ahead, Vector3.Zero );
			return FindLevel( scene, Place( stern, 0 ) ) is { } behind ? new( behind, Vector3.Zero ) : null;
		}
		if ( !WaterBody.Find( scene, middle.WithZ( level - 1 ) ).IsValid() ) return new( level, Vector3.Zero );

		// The slope is that of the plane through three points on the surface.
		var width = sections.Max( section => section.z );
		var (front, left, right) = (Place( bow, 0 ), Place( stern, width ), Place( stern, -width ));
		front = front.WithZ( FindLevel( scene, front ) ?? level );
		left = left.WithZ( FindLevel( scene, left ) ?? level );
		right = right.WithZ( FindLevel( scene, right ) ?? level );
		var normal = (front - right).Cross( left - right );
		if ( normal.z < 0 ) normal = -normal;
		if ( normal.z < 1 ) return new( level, Vector3.Zero );
		var slope = new Vector3( -normal.x / normal.z, -normal.y / normal.z, 0 );
		return new( front.z + slope.Dot( middle - front ), slope );
	}

	/// <summary>Height of the water over or under a point in the world, or null without any.</summary>
	static float? FindLevel( Scene scene, Vector3 position )
	{
		if ( WaterBody.Find( scene, position ) is { } body )
		{
			var point = body.ToSurface( position );
			return body.FromSurface( point.WithZ( body.SampleHeight( point ) ) ).z;
		}
		var top = position + Vector3.Up * SearchRange;
		var hit = scene.Trace.Ray( top, position + Vector3.Down * SearchRange ).WithTag( "water" ).HitTriggersOnly().Run();
		if ( hit.Hit && !hit.StartedSolid ) return hit.HitPosition.z;
		if ( !hit.StartedSolid ) return null;
		// The trace started under water, so the surface is further up.
		var depth = SourceWaterMap.ExplosionDepth( scene, top, 8192, true );
		return depth is { } above && float.IsFinite( above ) ? top.z + above : null;
	}
}
