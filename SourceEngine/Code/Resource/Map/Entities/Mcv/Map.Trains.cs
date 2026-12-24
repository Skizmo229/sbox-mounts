using System;
using Part = Source1.MapTrains.Part;
using Kinds = Source1.MapTrains.Kinds;

namespace Source1;

// The scenery that moves along paths.
partial class MapLoader
{
	/// <summary>
	/// Loads path_track, a point of a path that a func_tracktrain moves along. The first point brings all the trains with it. The trains
	/// themselves can start outside of the 3D skybox that their path goes through.
	/// </summary>
	private sealed class TrainPathLoader : EntityLoader
	{
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildTrains();
	}

	private sealed partial class EntityBuilder
	{
		/// <summary>Whether the trains of the map have been added.</summary>
		bool _hasTrains;

		/// <summary>
		/// Adds the trains that carry props, with their paths and the entities that drive them. A train that carries nothing only times
		/// other events, and those aren't handled.
		/// </summary>
		public void BuildTrains()
		{
			if ( _hasTrains ) return;
			_hasTrains = true;
			var names = bsp.Entities.Where( entity => entity.Get( "classname" ) == "func_tracktrain" )
				.Select( entity => entity.Get( "targetname" ) ).Where( name => !string.IsNullOrEmpty( name ) )
				.ToHashSet( StringComparer.OrdinalIgnoreCase );
			var props = bsp.Entities.Where( entity => entity.Get( "classname" ) == "prop_dynamic"
				&& names.Contains( entity.Get( "parentname", "" ) ) ).ToArray();
			if ( props.Length == 0 ) return;
			var trains = new GameObject( World, false, "trains" ).AddComponent<MapTrains>();
			foreach ( var prop in props )
			{
				trains.Riders.Add( new()
				{
					Name = prop.Get( "targetname", "" ),
					Train = prop.Get( "parentname" ),
					Place = new( prop.Vector( "origin" ), Rotation.From( prop.Angles ) )
				} );
				// Like its train, a prop can start outside of the 3D skybox, where nothing else would add it.
				if ( skybox && !bsp.IsActiveSkyboxEntity( prop, ReadEntityAngles ) )
					FindEntityLoader( "prop_dynamic", owner.Host ).Load( this, prop );
			}
			AddTrainParts( trains );
			trains.GameObject.Enabled = true;
		}

		/// <summary>Adds every entity that has to do with the trains: those that tell them something, and those that they tell.</summary>
		void AddTrainParts( MapTrains trains )
		{
			var names = trains.Riders.SelectMany( rider => new[] { rider.Train, rider.Name } ).Where( name => name.Length > 0 )
				.ToHashSet( StringComparer.OrdinalIgnoreCase );
			var left = bsp.Entities.Select( ReadTrainPart ).Where( part => part is not null ).ToList();
			var parts = new List<Part>();
			while ( true )
			{
				var found = left.Where( part => names.Contains( part.Name ) || names.Contains( part.Next )
					|| part.Lines.Any( line => names.Contains( line.Target ) ) ).ToArray();
				if ( found.Length == 0 ) break;
				foreach ( var part in found )
				{
					left.Remove( part );
					// A map can have the same sound several times over to make it louder.
					bool IsSame( Part other ) => other.Name == part.Name && other.Sound == part.Sound;
					if ( part.Kind == Kinds.Sound && parts.Any( IsSame ) ) continue;
					parts.Add( part );
					string[] others = [part.Name, part.Next, .. part.Lines.Select( line => line.Target )];
					names.UnionWith( others.Where( name => name.Length > 0 ) );
				}
			}
			trains.Parts = parts;
		}

		/// <summary>One of the entities that can have to do with a train, or null for any other.</summary>
		Part ReadTrainPart( MapEntity entity )
		{
			Kinds? kind = entity.Get( "classname" ) switch
			{
				"path_track" => Kinds.Point,
				"func_tracktrain" => Kinds.Train,
				"math_counter" => Kinds.Counter,
				"logic_timer" => Kinds.Timer,
				"logic_relay" => Kinds.Relay,
				"logic_auto" => Kinds.Start,
				"ambient_generic" => Kinds.Sound,
				_ => null
			};
			if ( kind is null ) return null;
			var isTrain = kind == Kinds.Train;
			var speed = entity.Number( "speed" );
			var full = entity.Number( "startspeed" );
			return new()
			{
				Kind = kind.Value,
				Name = entity.Get( "targetname", "" ),
				Next = isTrain || kind == Kinds.Point ? entity.Get( "target", "" ) : "",
				Position = entity.Vector( "origin" ),
				Off = entity.Integer( "StartDisabled" ) != 0,
				// The game calls the full speed of a train "startspeed", and "speed" is what it has at first.
				Speed = full > 0 ? full : speed > 0 ? speed : 100,
				Moves = isTrain && speed > 0,
				Wheels = entity.Number( "wheels" ),
				Height = entity.Number( "height" ),
				Value = entity.Number( "startvalue" ),
				Min = entity.Number( "min" ),
				Max = entity.Number( "max" ),
				Interval = entity.Number( "RefireTime" ),
				Sound = kind == Kinds.Sound ? SoundPath( entity.Get( "message", "" ) ) : null,
				Lines = [.. ReadTrainLines( entity )]
			};
		}

		/// <summary>The path of a sound, whose name can have marks in front that say how to play it. Null if the game lacks it.</summary>
		string SoundPath( string wave )
		{
			var file = wave.Replace( '\\', '/' ).TrimStart( '*', '#', '~', ')', '/' );
			return owner.Host.GetContentPath( $"sound/{file}", owner.ContentRoot ) is { } path ? $"{path}.vsnd" : null;
		}

		static IEnumerable<MapTrains.Line> ReadTrainLines( MapEntity entity )
		{
			foreach ( var (key, value) in entity.KeyValues )
			{
				if ( !value.Contains( '\x1b' ) ) continue;
				var line = BspEntityConnection.Read( key, value );
				yield return new()
				{
					Event = key,
					Target = line.Target,
					Input = line.Input,
					Value = line.Parameter,
					Delay = line.Delay,
					Once = line.FireCount == 1
				};
			}
		}
	}
}
