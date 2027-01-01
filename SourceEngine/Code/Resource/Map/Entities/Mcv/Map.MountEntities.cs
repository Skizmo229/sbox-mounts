using System;

namespace Source1;

// Entities beyond those that all Source games have, and those that a map holds back.
partial class MapLoader
{
	/// <summary>Null for an entity that isn't in this list, or whose switch is off.</summary>
	private static EntityLoader FindMountSpecificLoader( string className, SourceGameMount mount ) => className switch
	{
		"info_particle_system" when mount?.PlacesMapParticles == true => new ParticleSystemLoader(),
		"func_precipitation" when mount?.SupportsParticlePrecipitation == true => new PrecipitationLoader(),
		"func_precipitation_blocker" when mount?.SupportsParticlePrecipitation == true => new PrecipitationBlockerLoader(),
		"func_airstrike_blocker" => new StrikeBlockerLoader(),
		"trigger_audio" => new AudioTriggerLoader( mount?.Ident ),
		"cycler" when mount?.ShowsCyclers == true => new CyclerLoader(),
		"point_spotlight" when mount?.DrawsSpotlightBeams == true => new SpotlightLoader(),
		"path_track" when mount?.RunsTrackTrains == true => new TrainPathLoader(),
		_ when mount?.IsObjectiveFlag( className ) == true => new ObjectiveLoader( map => map.FlagObjects ),
		_ when mount?.IsDemolitionObject( className ) == true => new ObjectiveLoader( map => map.DemolitionObjects ),
		_ => null
	};

	/// <summary>Someone who plays one animation over and over, such as a shopkeeper.</summary>
	private sealed class CyclerLoader : DynamicPropEntityLoader
	{
		protected override string InitialSequence( MapEntity entity, Model model ) => entity.Get( "sequence" );
	}

	/// <summary>Without what a point_template holds until something spawns it.</summary>
	private IEnumerable<MapEntity> GetStartingEntities( BspFile bsp )
	{
		if ( !Host.SkipsTemplatedEntities ) return bsp.Entities;
		var templated = FindTemplatedNames( bsp );
		return bsp.Entities.Where( entity => !templated.Contains( entity.Get( "targetname", "" ) ) );
	}

	private static HashSet<string> FindTemplatedNames( BspFile bsp )
	{
		const int keepOriginals = 1;
		return bsp.Entities.Where( e => e.Get( "classname" ) == "point_template" && (e.Integer( "spawnflags" ) & keepOriginals) == 0 )
			.SelectMany( e => Enumerable.Range( 1, 16 ).Select( i => e.Get( $"Template{i:00}" ) ) )
			.Where( name => !string.IsNullOrWhiteSpace( name ) ).ToHashSet( StringComparer.OrdinalIgnoreCase );
	}
}
