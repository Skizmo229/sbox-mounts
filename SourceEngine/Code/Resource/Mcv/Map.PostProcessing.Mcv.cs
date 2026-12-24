using System;

namespace Source1;

partial class MapLoader
{
	private void BuildExtras( BspFile bsp, GameObject world, GameObject geometry )
	{
		if ( Host.SunShadows.Range > 0 ) world.AddComponent<MapShadowRange>().Distance = Host.SunShadows.Range;
		BuildDetailSprites( bsp, geometry );
	}

	private sealed partial class EntityBuilder
	{
		/// <summary>What the whole map is seen with, beside the exposure and bloom every map gets.</summary>
		private void AddGlobalEffects( MapEntity controller, (Tonemapping Tonemapping, Bloom Bloom) target )
		{
			var volume = target.Tonemapping.GameObject;
			if ( owner.Host.HasWeightedBloom && bsp.Hdr )
				AddWeightedBloom( controller, target );
			else
				AttachTonemapController( controller, target );
			if ( owner.Host.HasMapSunShafts )
				AddSunShafts( volume );
			if ( owner.Host.HasMapAmbientOcclusion )
				AddAmbientOcclusion( volume );
		}

		/// <summary>MapBloom takes the place of s&box's bloom and sets the exposure.</summary>
		private void AddWeightedBloom( MapEntity entity, (Tonemapping Tonemapping, Bloom Bloom) target )
		{
			var bloom = target.Tonemapping.GameObject.AddComponent<MapBloom>();
			bloom.Scale = target.Bloom.Strength;
			bloom.MinimumExposure = target.Tonemapping.MinimumExposure;
			bloom.MaximumExposure = target.Tonemapping.MaximumExposure;
			bloom.Rate = target.Tonemapping.Rate;
			bloom.Tonemapping = target.Tonemapping;
			target.Tonemapping.Rate = 0;
			// Still there at no strength: it overrides the bloom a player's camera brings along
			target.Bloom.Strength = 0;
			if ( entity is not null && tonemapControllers.TryGetValue( entity, out var controller ) )
				controller.WeightedBlooms.Add( bloom );
		}

		private void AddSunShafts( GameObject go )
		{
			var entity = bsp.Entities.FirstOrDefault( entity => string.Equals( entity.Get( "classname" ), "light_environment", StringComparison.OrdinalIgnoreCase )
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
		/// The game's ambient occlusion, faded into the map's fog. s&box's own stays there at no strength: it overrides the ambient occlusion a
		/// player's camera brings along.
		/// </summary>
		private void AddAmbientOcclusion( GameObject go )
		{
			var occlusion = go.AddComponent<MapAmbientOcclusion>();
			if ( SelectFogController( bsp.Entities ) is { } fog && fog.Integer( "fogenable" ) != 0 )
				occlusion.Fog = new Vector3( fog.Number( "fogstart" ), fog.Number( "fogend" ), fog.Number( "fogmaxdensity", 1 ) );
			occlusion.Exposure = go.Components.Get<MapBloom>( FindMode.EverythingInSelf );
			go.AddComponent<AmbientOcclusion>().Intensity = 0;
		}
	}
}

internal sealed partial class SourcePostProcessing
{
	/// <summary>Takes each controller's own tonemapping curve, for a game whose controllers have them.</summary>
	internal void ReadCurves()
	{
		foreach ( var (controller, settings) in Controllers )
			settings.ReadCurve( controller );
	}

	internal sealed partial class TonemapSettings
	{
		public Tonemapping.TonemappingMode Curve { get; private set; } = Tonemapping.TonemappingMode.Linear;
		/// <summary>The curve's input is this many times the exposed picture.</summary>
		public float CurveScale { get; private set; } = 1;

		internal void ReadCurve( MapEntity controller )
		{
			Curve = controller.Integer( "tonemapper", 1 ) switch
			{
				0 => Tonemapping.TonemappingMode.Linear,
				3 => Tonemapping.TonemappingMode.AgX,
				4 => Tonemapping.TonemappingMode.HableFilmic,
				_ => Tonemapping.TonemappingMode.ACES
			};
			var scale = controller.Number( "exposurescale", 1.8f );
			CurveScale = scale > 0 ? scale : 1;
		}
	}
}

public sealed partial class MapTonemapController
{
	[Property] public List<MapBloom> WeightedBlooms { get; set; } = [];

	void EachWeighted( Action<MapBloom> change )
	{
		foreach ( var bloom in WeightedBlooms.Where( x => x.IsValid() ) )
			change( bloom );
	}
}
