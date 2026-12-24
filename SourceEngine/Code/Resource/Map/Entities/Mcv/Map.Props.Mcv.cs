using System;

namespace Source1;

// Which of the extra entities a mount places, and what it does with props beyond placing them.
partial class MapLoader
{
	/// <summary>
	/// The loader of an entity that only some mounts place, by the switches of <see cref="SourceGameMount"/>, or null for any other entity.
	/// </summary>
	private static EntityLoader FindExtraLoader( string className, SourceGameMount mount ) => className switch
	{
		"info_particle_system" when mount?.HasMapParticles == true => new ParticleSystemLoader(),
		"func_precipitation" when mount?.HasParticlePrecipitation == true => new PrecipitationLoader(),
		"func_precipitation_blocker" when mount?.HasParticlePrecipitation == true => new PrecipitationBlockerLoader(),
		"func_airstrike_blocker" => new StrikeBlockerLoader(),
		"trigger_audio" => new AudioTriggerLoader( mount?.Ident ),
		"point_spotlight" when mount?.HasMapSpotlights == true => new SpotlightLoader(),
		"path_track" when mount?.HasMapTrains == true => new TrainPathLoader(),
		_ when mount?.IsObjectiveFlag( className ) == true => new ObjectiveLoader( map => map.FlagObjects ),
		_ when mount?.IsDemolitionObject( className ) == true => new ObjectiveLoader( map => map.DemolitionObjects ),
		_ => null
	};

	/// <summary>The entities that are there when a map starts, which leaves out those that a point_template holds.</summary>
	private IEnumerable<MapEntity> StartingEntities( BspFile bsp )
	{
		if ( !Host.HoldsTemplates ) return bsp.Entities;
		var held = TemplateNames( bsp );
		return bsp.Entities.Where( entity => !held.Contains( entity.Get( "targetname", "" ) ) );
	}

	/// <summary>The names of the entities that a point_template takes out of the map as it starts.</summary>
	private static HashSet<string> TemplateNames( BspFile bsp )
	{
		const int keepOriginals = 1;
		return bsp.Entities.Where( e => e.Get( "classname" ) == "point_template" && (e.Integer( "spawnflags" ) & keepOriginals) == 0 )
			.SelectMany( e => Enumerable.Range( 1, 16 ).Select( i => e.Get( $"Template{i:00}" ) ) )
			.Where( name => !string.IsNullOrWhiteSpace( name ) ).ToHashSet( StringComparer.OrdinalIgnoreCase );
	}

	/// <summary>
	/// Turns a prop into something to use, if its mount has a use for the model (<see cref="SourceGameMount.PropUse"/>). Returns the
	/// component that was added, or null.
	/// </summary>
	private static Component UseProp( MapEntity entity, GameObject instance, Model model )
	{
		if ( (Sandbox.Mounting.Directory.Get( MountContent.Of( model ) ) as SourceGameMount)?.PropUse( model ) is not { } use ) return null;
		MakeUsable( entity, instance );
		return use( instance );
	}

	/// <summary>Lets a player press use on a prop, even one that nothing collides with.</summary>
	private static void MakeUsable( MapEntity entity, GameObject instance )
	{
		MakeNetworkRoot( instance );
		if ( entity.Integer( "solid", 6 ) != 0 ) return;
		var trigger = instance.AddComponent<ModelCollider>();
		trigger.IsTrigger = true;
		trigger.Static = true;
		trigger.Model = instance.GetComponent<ModelRenderer>().Model;
	}

	private sealed partial class EntityBuilder
	{
		/// <summary>What <see cref="IsPassable"/> found, by the models' paths.</summary>
		private readonly Dictionary<string, bool> passable = new( System.StringComparer.OrdinalIgnoreCase );

		/// <summary>
		/// Whether neither people nor bullets stop at a model, although it has a collision shape. An example are leaves that are only solid
		/// so that bots don't see through them.
		/// </summary>
		private bool IsPassable( string path )
		{
			if ( passable.TryGetValue( path, out var known ) ) return known;
			if ( !owner.Host.TryOpenContentFile( path, owner.ContentRoot, out var stream ) ) return false;
			using ( stream ) return passable[path] = !MdlFile.StopsAnything( stream );
		}

		/// <summary>Whether a solid static prop should get no collision, because its model is passable.</summary>
		private bool IsScenery( MapProp prop, string path ) =>
			prop.Solid != 0 && prop.Physics == PropPhysics.Static && owner.Host.HasPassableProps && IsPassable( path );

		/// <summary>Makes loose debris pass through characters, and has a prop fade out at the distance that the map gives it.</summary>
		private void AddPropExtras( MapProp prop, GameObject instance )
		{
			if ( owner.Host.HasLooseDebris && instance.Tags.Has( Hl2.ZombieProps.DebrisTag, false ) )
				instance.Tags.Add( SourceGameMount.LooseDebrisTag );
			if ( prop.FadeDistance <= 0 || skybox || !owner.Host.FadesDistantProps ) return;
			var fade = instance.AddComponent<PropFade>();
			fade.Distance = prop.FadeDistance;
			fade.Start = prop.FadeStart;
		}
	}
}
