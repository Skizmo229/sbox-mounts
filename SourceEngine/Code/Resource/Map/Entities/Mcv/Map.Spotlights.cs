namespace Source1;

// Lamps with visible beams.
partial class MapLoader
{
	/// <summary>Loads point_spotlight, a lamp with a visible beam of light.</summary>
	private sealed class SpotlightLoader : EntityLoader
	{
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildSpotlight( entity );
	}

	private sealed partial class EntityBuilder
	{
		public void BuildSpotlight( MapEntity entity )
		{
			var name = entity.Get( "targetname" );
			var go = new GameObject( World, false, string.IsNullOrEmpty( name ) ? "point_spotlight" : name )
			{
				LocalPosition = entity.Vector( "origin" ),
				LocalRotation = Rotation.From( entity.Angles )
			};
			var beam = go.AddComponent<MapSpotlight>();
			beam.Mount = owner.Host.Ident;
			beam.Length = entity.Number( "spotlightlength", 500 );
			beam.Width = entity.Number( "spotlightwidth", 50 );
			var tint = entity.Vector( "rendercolor", new Vector3( 255 ) ) / 255f;
			beam.Tint = new Color( tint.x, tint.y, tint.z ) * entity.Number( "HDRColorScale", 1 );
			// Military Conflict: Vietnam takes the beam's brightness from the entity's renderamt
			beam.Brightness = entity.Number( "renderamt", 255 ) / 255f * owner.Host.MapSpotlightBeamScale;
			beam.StartOn = (entity.Integer( "spawnflags" ) & 1) != 0;
			beam.IgnoreSolid = entity.Integer( "IgnoreSolid" ) != 0;
			TrackParent( entity, go );
			RegisterEntityIO( entity, beam );
			go.Enabled = true;
		}
	}
}
