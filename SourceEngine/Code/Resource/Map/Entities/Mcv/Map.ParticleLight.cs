namespace Source1;

// The map's light on effects that it places, such as chimney smoke.
partial class MapLoader
{
	private sealed partial class EntityBuilder
	{
		void LightByMap( MapParticleSystem particles )
		{
			if ( !owner.Host.LightsMapParticles ) return;
			if ( bsp.ComputePointLight( particles.LocalPosition, owner._lighting ) is not { } light ) return;
			particles.IsLit = true;
			particles.Light = new Color( light.x, light.y, light.z );
		}
	}
}
