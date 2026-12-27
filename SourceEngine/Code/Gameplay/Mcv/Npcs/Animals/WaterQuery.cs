namespace Source1.Mcv;

/// <summary>
/// Finds water of any kind: that of a mounted map, the engine's own, or a volume tagged "water" as in the Sandbox game's maps.
/// </summary>
static class WaterQuery
{
	/// <summary>
	/// How far a point is below the surface and its waves, in inches. Null for a point that isn't in water, infinite very deep down.
	/// </summary>
	internal static float? GetDepth( Scene scene, Vector3 point )
	{
		if ( WaterBody.Find( scene, point ) is not { } body || !body.IsValid() )
			return SourceWaterMap.ExplosionDepth( scene, point, includeSlime: true );
		var surfaceLocal = body.ToSurface( point );
		var depth = body.SampleHeight( surfaceLocal ) - surfaceLocal.z;
		return depth > 0 ? depth : null;
	}

	internal static bool IsInWater( Scene scene, Vector3 point ) =>
		WaterBody.Find( scene, point ).IsValid()
			? GetDepth( scene, point ).HasValue
			: SourceWaterMap.IsUnderwater( scene, point )
				|| scene.Trace.Ray( point, point + Vector3.Up * 0.1f ).WithTag( "water" ).HitTriggersOnly().Run().StartedSolid;
}
