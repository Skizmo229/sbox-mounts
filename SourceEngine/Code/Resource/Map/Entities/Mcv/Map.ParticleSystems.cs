namespace Source1;

// Effects that a map places, such as chimney smoke.
partial class MapLoader
{
	private sealed class ParticleSystemLoader : EntityLoader
	{
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildParticleSystem( entity );
	}

	private sealed partial class EntityBuilder
	{
		public void BuildParticleSystem( MapEntity entity )
		{
			var effect = entity.Get( "effect_name" );
			if ( string.IsNullOrWhiteSpace( effect ) ) return;
			var name = entity.Get( "targetname" );
			var go = new GameObject( World, false, string.IsNullOrEmpty( name ) ? effect : name );
			go.LocalPosition = entity.Vector( "origin" );
			go.LocalRotation = Rotation.From( entity.Angles );
			var system = go.AddComponent<MapParticleSystem>();
			system.Mount = owner.Host.Ident;
			system.Effect = effect;
			system.StartOn = entity.Integer( "start_active" ) != 0;
			if ( owner.Host.LightsMapParticles && bsp.ComputePointLight( go.LocalPosition, owner._lighting ) is { } light )
			{
				system.IsLit = true;
				system.Light = new Color( light.x, light.y, light.z );
			}
			TrackParent( entity, go );
			RegisterEntityIO( entity, system );
			go.Enabled = true;
		}
	}
}
