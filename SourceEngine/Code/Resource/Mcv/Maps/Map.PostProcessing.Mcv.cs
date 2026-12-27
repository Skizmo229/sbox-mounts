using System;

namespace Source1;

// Post-processing beyond the exposure and bloom of every map, and what else MapLoader builds only for some mounts.
partial class MapLoader
{
	private void BuildMountExtras( BspFile bsp, GameObject world, GameObject geometry )
	{
		if ( Host.SunShadowDistance > 0 ) world.AddComponent<MapShadowRange>().Distance = Host.SunShadowDistance;
		BuildDetailSprites( bsp, geometry );
	}

	private sealed partial class EntityBuilder
	{
		/// <param name="controller">The map's env_tonemap_controller, or null.</param>
		private void AddGlobalEffects( MapEntity controller, (Tonemapping Tonemapping, Bloom Bloom) target )
		{
			var volume = target.Tonemapping.GameObject;
			if ( owner.Host.UsesSourceBloomAndExposure && bsp.Hdr )
				AddWeightedBloom( controller, target );
			else
				AttachTonemapController( controller, target );
			if ( owner.Host.DrawsSunShafts )
				AddSunShafts( volume );
			if ( owner.Host.UsesSourceAmbientOcclusion )
				AddAmbientOcclusion( volume );
		}

		/// <summary><see cref="MapBloom"/> replaces s&amp;box's bloom and sets the exposure.</summary>
		private void AddWeightedBloom( MapEntity entity, (Tonemapping Tonemapping, Bloom Bloom) target )
		{
			var bloom = target.Tonemapping.GameObject.AddComponent<MapBloom>();
			bloom.Scale = target.Bloom.Strength;
			bloom.MinimumExposure = target.Tonemapping.MinimumExposure;
			bloom.MaximumExposure = target.Tonemapping.MaximumExposure;
			bloom.Rate = target.Tonemapping.Rate;
			bloom.Tonemapping = target.Tonemapping;
			target.Tonemapping.Rate = 0;
			// s&box's bloom stays, to override the one that a player's camera brings along
			target.Bloom.Strength = 0;
			if ( entity is not null && tonemapControllers.TryGetValue( entity, out var controller ) )
				controller.WeightedBlooms.Add( bloom );
		}

		/// <summary>Only for a map with a sun, whose light_environment has volumetrics on.</summary>
		private void AddSunShafts( GameObject go )
		{
			var entity = bsp.Entities.FirstOrDefault( entity =>
				string.Equals( entity.Get( "classname" ), "light_environment", StringComparison.OrdinalIgnoreCase )
				&& entity.Integer( "volumetrics" ) == 1 );
			if ( entity is null || bsp.ImportedSunIndex is not (>= 0 and var sun) ) return;
			var shafts = go.AddComponent<MapSunShafts>();
			shafts.SunColor = bsp.worldLights[sun].Intensity;
			shafts.SunDirection = -bsp.worldLights[sun].Normal;
			shafts.Brightness = entity.Number( "vol_brightness", 1 );
			shafts.Extinction = entity.Number( "vol_extinction", 0.005f );
			shafts.Scattering = entity.Number( "vol_scattering", 0.5f );
			shafts.Mie = entity.Number( "vol_mie", 0.5f );
			shafts.DrawDistance = entity.Number( "vol_drawdist", 4096 );
			shafts.Samples = entity.Integer( "vol_samples", 16 );
		}

		/// <summary>
		/// s&amp;box's ambient occlusion is added too, at a strength of 0, to override the one that a player's camera brings along. In
		/// play, <see cref="MapAmbientOcclusion"/> disables both.
		/// </summary>
		private void AddAmbientOcclusion( GameObject go )
		{
			var occlusion = go.AddComponent<MapAmbientOcclusion>();
			if ( SelectFogController( bsp.Entities ) is { } fog && fog.Integer( "fogenable" ) != 0 )
				occlusion.Fog = new Vector3( fog.Number( "fogstart" ), fog.Number( "fogend" ), fog.Number( "fogmaxdensity", 1 ) );
			occlusion.ExposureSource = go.Components.Get<MapBloom>( FindMode.EverythingInSelf );
			go.AddComponent<AmbientOcclusion>().Intensity = 0;
		}
	}
}
