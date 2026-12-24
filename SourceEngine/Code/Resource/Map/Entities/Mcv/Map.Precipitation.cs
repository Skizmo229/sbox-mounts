using System;

namespace Source1;

// The volumes that rain, ash and fog fall in, and those that keep them out.
partial class MapLoader
{
	/// <summary>Loads func_precipitation, a volume with rain, ash or fog in it.</summary>
	private sealed class PrecipitationLoader : EntityLoader
	{
		public override bool SupportsSkybox => false;
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildPrecipitation( entity );
	}

	/// <summary>Loads func_precipitation_blocker, a volume that keeps such particles out.</summary>
	private sealed class PrecipitationBlockerLoader : EntityLoader
	{
		public override bool SupportsSkybox => false;
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildPrecipitationBlocker( entity );
	}

	private sealed partial class EntityBuilder
	{
		/// <summary>
		/// The type of func_precipitation that plays particle systems. The older types, whose rain is sprites, aren't drawn.
		/// </summary>
		const int ParticlePrecipitation = 8;

		/// <summary>The box around an entity's brush model, or null for an entity without one.</summary>
		BBox? BrushBounds( MapEntity entity )
		{
			var path = entity.Get( "model" );
			if ( path?.StartsWith( '*' ) != true || !int.TryParse( path.AsSpan( 1 ), out var index )
				|| index <= 0 || index >= bsp.Models.Length ) return null;
			var origin = entity.Vector( "origin" );
			return new BBox( bsp.Models[index].Mins + origin, bsp.Models[index].Maxs + origin );
		}

		public void BuildPrecipitation( MapEntity entity )
		{
			if ( entity.Integer( "preciptype" ) != ParticlePrecipitation || BrushBounds( entity ) is not { } bounds ) return;
			// A map writes "null" for a system that it leaves out
			string System( string key ) => entity.Get( key ) is { } name && !string.IsNullOrWhiteSpace( name )
				&& !name.Equals( "null", StringComparison.OrdinalIgnoreCase ) ? name : null;
			var go = new GameObject( World, false, entity.Get( "targetname", "func_precipitation" ) );
			go.LocalPosition = bounds.Center;
			var rain = go.AddComponent<MapPrecipitation>();
			rain.Mount = owner.Host.Ident;
			rain.Size = bounds.Size;
			rain.Outer = System( "particleouterdef" );
			rain.InnerNear = System( "particleinnerneardef" );
			rain.InnerFar = System( "particleinnerfardef" );
			rain.Amount = entity.Number( "renderamt", 255 ) / 100;
			rain.InnerDistance = entity.Number( "innerparticledist", 180 );
			go.Enabled = true;
		}

		public void BuildPrecipitationBlocker( MapEntity entity )
		{
			if ( BrushBounds( entity ) is not { } bounds ) return;
			var go = new GameObject( World, false, entity.Get( "targetname", "func_precipitation_blocker" ) );
			go.LocalPosition = bounds.Center;
			go.AddComponent<MapPrecipitationBlocker>().Size = bounds.Size;
			go.Enabled = true;
		}
	}
}
