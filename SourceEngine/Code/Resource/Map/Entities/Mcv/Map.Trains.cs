using System;
using static Source1.MapTrains;

namespace Source1;

// Scenery that moves along paths.
partial class MapLoader
{
	/// <summary>
	/// The first path_track of a map brings all of its trains, which themselves can start outside of the 3D skybox that their path is in.
	/// </summary>
	private sealed class TrainPathLoader : EntityLoader
	{
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildTrains();
	}

	private sealed partial class EntityBuilder
	{
		bool _hasBuiltTrains;

		/// <summary>Adds the trains that carry props. The others only time other events, and those aren't handled.</summary>
		public void BuildTrains()
		{
			if ( _hasBuiltTrains ) return;
			_hasBuiltTrains = true;
			var props = FindPropsOnTrains();
			if ( props.Length == 0 ) return;
			var trains = new GameObject( World, false, "trains" ).AddComponent<MapTrains>();
			foreach ( var prop in props )
			{
				trains.CarriedProps.Add( new()
				{
					Name = prop.Get( "targetname", "" ),
					TrainName = prop.Get( "parentname" ),
					InitialTransform = new( prop.Vector( "origin" ), Rotation.From( prop.Angles ) )
				} );
				// A prop can start outside of the 3D skybox too, where nothing else would add it
				if ( skybox && !bsp.IsActiveSkyboxEntity( prop, ReadEntityAngles ) )
					FindEntityLoader( "prop_dynamic", owner.Host ).Load( this, prop );
			}
			trains.Entities = FindTrainEntities( props );
			trains.GameObject.Enabled = true;
		}

		MapEntity[] FindPropsOnTrains()
		{
			var trainNames = bsp.Entities.Where( entity => entity.Get( "classname" ) == "func_tracktrain" )
				.Select( entity => entity.Get( "targetname" ) ).Where( name => !string.IsNullOrEmpty( name ) )
				.ToHashSet( StringComparer.OrdinalIgnoreCase );
			return bsp.Entities.Where( entity => entity.Get( "classname" ) == "prop_dynamic"
				&& trainNames.Contains( entity.Get( "parentname", "" ) ) ).ToArray();
		}

		/// <summary>
		/// Takes out the sounds that the trains play themselves, or they would play twice. The trains can be in the 3D skybox, which has a
		/// builder of its own. Call it once all entities exist.
		/// </summary>
		private void RemoveTrainSounds()
		{
			if ( !owner.Host.RunsTrackTrains || FindPropsOnTrains() is not { Length: > 0 } props ) return;
			var names = FindTrainEntities( props ).Where( entity => entity.Kind == TrainEntityKind.Sound ).Select( entity => entity.Name )
				.ToHashSet( StringComparer.OrdinalIgnoreCase );
			foreach ( var (entity, component) in ioEntities.ToArray() )
			{
				if ( component is not MapAmbientSound || !names.Contains( entity.Get( "targetname", "" ) ) ) continue;
				ioEntities.Remove( entity );
				component.GameObject.Destroy();
			}
		}

		/// <summary>Every entity that is connected with the trains of these props, directly or through others.</summary>
		List<TrainEntity> FindTrainEntities( MapEntity[] props )
		{
			var names = props.SelectMany( prop => new[] { prop.Get( "parentname" ), prop.Get( "targetname", "" ) } )
				.Where( name => name.Length > 0 ).ToHashSet( StringComparer.OrdinalIgnoreCase );
			var remaining = bsp.Entities.Select( ReadTrainEntity ).Where( entity => entity is not null ).ToList();
			var entities = new List<TrainEntity>();
			while ( true )
			{
				var found = remaining.Where( entity => names.Contains( entity.Name ) || names.Contains( entity.NextPoint )
					|| entity.Connections.Any( connection => names.Contains( connection.Target ) ) ).ToArray();
				if ( found.Length == 0 ) break;
				foreach ( var entity in found )
				{
					remaining.Remove( entity );
					// A map can have the same sound several times to make it louder
					bool IsSame( TrainEntity other ) => other.Name == entity.Name && other.SoundPath == entity.SoundPath;
					if ( entity.Kind == TrainEntityKind.Sound && entities.Any( IsSame ) ) continue;
					entities.Add( entity );
					string[] others = [entity.Name, entity.NextPoint, .. entity.Connections.Select( connection => connection.Target )];
					names.UnionWith( others.Where( name => name.Length > 0 ) );
				}
			}
			return entities;
		}

		/// <summary>Null for an entity that can't be connected with a train.</summary>
		TrainEntity ReadTrainEntity( MapEntity entity )
		{
			TrainEntityKind? kind = entity.Get( "classname" ) switch
			{
				"path_track" => TrainEntityKind.PathPoint,
				"func_tracktrain" => TrainEntityKind.Train,
				"math_counter" => TrainEntityKind.Counter,
				"logic_timer" => TrainEntityKind.Timer,
				"logic_relay" => TrainEntityKind.Relay,
				"logic_auto" => TrainEntityKind.MapSpawn,
				"ambient_generic" => TrainEntityKind.Sound,
				_ => null
			};
			if ( kind is null ) return null;
			var isTrain = kind == TrainEntityKind.Train;
			var initialSpeed = entity.Number( "speed" );
			var maxSpeed = entity.Number( "startspeed" );
			return new()
			{
				Kind = kind.Value,
				Name = entity.Get( "targetname", "" ),
				NextPoint = isTrain || kind == TrainEntityKind.PathPoint ? entity.Get( "target", "" ) : "",
				Position = entity.Vector( "origin" ),
				StartsDisabled = entity.Integer( "StartDisabled" ) != 0,
				// In the game, "startspeed" is a train's full speed and "speed" the one at first
				MaxSpeed = maxSpeed > 0 ? maxSpeed : initialSpeed > 0 ? initialSpeed : 100,
				StartsMoving = isTrain && initialSpeed > 0,
				WheelBase = entity.Number( "wheels" ),
				HeightAbovePath = entity.Number( "height" ),
				InitialValue = entity.Number( "startvalue" ),
				Min = entity.Number( "min" ),
				Max = entity.Number( "max" ),
				Interval = entity.Number( "RefireTime" ),
				SoundPath = kind == TrainEntityKind.Sound ? FindSoundPath( entity.Get( "message", "" ) ) : null,
				Connections = [.. ReadOutputConnections( entity )]
			};
		}

		/// <summary>The name can have characters in front that say how to play the sound. Null if the game lacks it.</summary>
		string FindSoundPath( string wave )
		{
			var file = wave.Replace( '\\', '/' ).TrimStart( '*', '#', '~', ')', '/' );
			return owner.Host.GetContentPath( $"sound/{file}", owner.ContentRoot ) is { } path ? $"{path}.vsnd" : null;
		}

		static IEnumerable<OutputConnection> ReadOutputConnections( MapEntity entity )
		{
			foreach ( var (key, value) in entity.KeyValues )
			{
				if ( !value.Contains( '\x1b' ) ) continue;
				var connection = BspEntityConnection.Read( key, value );
				yield return new()
				{
					Output = key,
					Target = connection.Target,
					Input = connection.Input,
					Parameter = connection.Parameter,
					Delay = connection.Delay,
					FiresOnce = connection.FireCount == 1
				};
			}
		}
	}
}
