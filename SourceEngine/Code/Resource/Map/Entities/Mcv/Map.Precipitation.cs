using System;

namespace Source1;

// Volumes of rain, ash and fog, and those that keep them out.
partial class MapLoader
{
	private sealed class PrecipitationLoader : EntityLoader
	{
		public override bool SupportsSkybox => false;
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildPrecipitation( entity );
	}

	private sealed class PrecipitationBlockerLoader : EntityLoader
	{
		public override bool SupportsSkybox => false;
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildPrecipitationBlocker( entity );
	}

	private sealed partial class EntityBuilder
	{
		/// <summary>The type that plays particle systems. The older types, whose rain is sprites, aren't drawn.</summary>
		const int ParticlePrecipitationType = 8;

		public void BuildPrecipitation( MapEntity entity )
		{
			if ( entity.Integer( "preciptype" ) != ParticlePrecipitationType ) return;
			if ( CreateVolume( entity, "func_precipitation" ) is not var (go, size) ) return;
			// A map writes "null" for a system that it leaves out
			string ReadSystemName( string key ) => entity.Get( key ) is { } name && !string.IsNullOrWhiteSpace( name )
				&& !name.Equals( "null", StringComparison.OrdinalIgnoreCase ) ? name : null;
			var precipitation = go.AddComponent<MapPrecipitation>();
			precipitation.Mount = owner.Host.Ident;
			precipitation.Size = size;
			precipitation.OuterSystem = ReadSystemName( "particleouterdef" );
			precipitation.InnerNearSystem = ReadSystemName( "particleinnerneardef" );
			precipitation.InnerFarSystem = ReadSystemName( "particleinnerfardef" );
			precipitation.DensityScale = entity.Number( "renderamt", 255 ) / 100;
			precipitation.InnerDistance = entity.Number( "innerparticledist", 180 );
			go.Enabled = true;
		}

		public void BuildPrecipitationBlocker( MapEntity entity )
		{
			if ( CreateVolume( entity, "func_precipitation_blocker" ) is not var (go, size) ) return;
			go.AddComponent<MapPrecipitationBlocker>().Size = size;
			go.Enabled = true;
		}
	}
}
