namespace Source1;

// The light on a map's ropes.
partial class MapLoader
{
	private sealed partial class EntityBuilder
	{
		/// <summary>Gives a rope the map's light at each of the points it hangs by.</summary>
		private void LightRope( SourceMapCable cable, Vector3 start )
		{
			if ( !owner.Host.LightsRopes ) return;
			var light = cable.HangingPoints.Select( point => bsp.RopeLight( start + point, owner._lighting ) ).ToList();
			if ( light.All( at => at is null ) ) return;
			// A point inside a wall has no light, so it takes that of the nearest point outside the wall
			for ( int i = 1; i < light.Count; i++ ) light[i] ??= light[i - 1];
			for ( int i = light.Count - 2; i >= 0; i-- ) light[i] ??= light[i + 1];
			cable.SetLight( light.Select( at =>
				new Color( at.Value.x, at.Value.y, at.Value.z ).ToColor32( srgb: true ).ToColor() ).ToList() );
		}
	}
}
