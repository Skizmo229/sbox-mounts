using System;
using System.Globalization;

namespace Source1;

/// <summary>
/// The scenery that moves along paths in a map (func_tracktrain and path_track), such as the plane that lands behind the airfield of
/// Military Conflict: Vietnam's Depot and later leaves again. The map's own events drive it: a point of the path starts a timer, the timer
/// changes a counter, and the counter sets the speed. Those entities only deal with each other, so this runs them all by itself. Every
/// machine does that on its own from when it loads the map, so nothing has to be sent, and someone who joins later sees it from the start.
/// </summary>
[Title( "Source Map Trains" ), Category( "Source Engine" )]
public sealed class MapTrains : Component
{
	/// <summary>What one of the entities is.</summary>
	public enum Kinds
	{
		/// <summary>A point of a path (path_track).</summary>
		Point,
		/// <summary>Something that moves along a path (func_tracktrain).</summary>
		Train,
		/// <summary>A number that events change (math_counter).</summary>
		Counter,
		/// <summary>Causes an event again and again (logic_timer).</summary>
		Timer,
		/// <summary>Passes an event on (logic_relay).</summary>
		Relay,
		/// <summary>Causes an event when the map starts (logic_auto).</summary>
		Start,
		/// <summary>A sound that is heard everywhere (ambient_generic).</summary>
		Sound
	}

	/// <summary>A line of an entity's events: what sets it off, and what it then tells which entities.</summary>
	public sealed class Line
	{
		public string Event { get; set; }
		public string Target { get; set; }
		public string Input { get; set; }
		/// <summary>The value that goes along, or an empty text to pass on the event's own.</summary>
		public string Value { get; set; }
		/// <summary>Seconds until it is done.</summary>
		public float Delay { get; set; }
		/// <summary>Whether it is only done the first time.</summary>
		public bool Once { get; set; }
	}

	/// <summary>One of the entities.</summary>
	public sealed class Part
	{
		public Kinds Kind { get; set; }
		public string Name { get; set; }
		public Vector3 Position { get; set; }
		/// <summary>The next point of the path, or the point that a train starts at.</summary>
		public string Next { get; set; }
		/// <summary>Whether a counter, a timer or a relay is switched off at first.</summary>
		public bool Off { get; set; }
		/// <summary>A train's full speed in units a second, and whether it moves from the start.</summary>
		public float Speed { get; set; }
		public bool Moves { get; set; }
		/// <summary>How far apart a train's wheels are, and how high it is above its path, in units.</summary>
		public float Wheels { get; set; }
		public float Height { get; set; }
		/// <summary>A counter's first value and its limits.</summary>
		public float Value { get; set; }
		public float Min { get; set; }
		public float Max { get; set; }
		/// <summary>Seconds between a timer's events.</summary>
		public float Interval { get; set; }
		/// <summary>The path of a sound.</summary>
		public string Sound { get; set; }
		public List<Line> Lines { get; set; } = [];
	}

	/// <summary>A prop that a train carries.</summary>
	public sealed class Rider
	{
		public string Name { get; set; }
		/// <summary>The train that carries it at first.</summary>
		public string Train { get; set; }
		/// <summary>Where the map has the prop.</summary>
		public Transform Place { get; set; }
	}

	[Property] public List<Part> Parts { get; set; } = [];
	[Property] public List<Rider> Riders { get; set; } = [];
	/// <summary>The object of each rider. They are found when the map starts, as they are where the map has them then.</summary>
	[Property] public List<GameObject> Props { get; set; } = [];
	/// <summary>Seconds that the scenery has been moving. A scene that is saved and loaded again goes on from there.</summary>
	[Property] public float Clock { get; set; }

	/// <summary>The most seconds that the scenery moves in one step.</summary>
	const float Step = 0.05f;
	/// <summary>The most steps in one frame, so that catching up in a loaded scene doesn't stop the game.</summary>
	const int MostSteps = 5000;

	/// <summary>A train on its way.</summary>
	sealed class Train
	{
		internal Part Part;
		/// <summary>The points of its path in order, and how far along the path each is.</summary>
		internal Part[] Path;
		internal float[] Distances;
		/// <summary>How far along the path it is, and its speed, which is below zero when it goes backward.</summary>
		internal float Distance, Speed;
		internal Transform Place;

		/// <summary>A place on the path. Before the first point and past the last one, the path goes straight on.</summary>
		internal Vector3 At( float distance )
		{
			var i = 0;
			while ( i < Path.Length - 2 && distance > Distances[i + 1] ) i++;
			var length = Distances[i + 1] - Distances[i];
			var share = length > 0 ? (distance - Distances[i]) / length : 0;
			return Vector3.Lerp( Path[i].Position, Path[i + 1].Position, share, clamp: false ) + Vector3.Up * Part.Height;
		}

		/// <summary>Puts it where it is along the path, turned the way that the path goes between its wheels.</summary>
		internal void Settle()
		{
			var wheels = Part.Wheels > 0 ? Part.Wheels : 100;
			var position = At( Distance );
			var ahead = Speed < 0 ? position - At( Distance - wheels ) : At( Distance + wheels ) - position;
			Place = new( position, ahead.IsNearlyZero() ? Place.Rotation : Rotation.LookAt( ahead ) );
		}
	}

	readonly Dictionary<string, Train> _trains = new( StringComparer.OrdinalIgnoreCase );
	/// <summary>For each rider, the train that carries it now and where it is on that train.</summary>
	(Train Train, Transform Offset)[] _carried;
	/// <summary>The parts that are switched off, the values of the counters and the time until each timer's next event.</summary>
	readonly HashSet<Part> _off = [];
	readonly Dictionary<Part, float> _values = [], _waits = [];
	/// <summary>The lines that were done already and only are done once, and those that wait for their time.</summary>
	readonly HashSet<Line> _spent = [];
	readonly List<(float Time, Line Line, string Value)> _waiting = [];
	/// <summary>How far the scenery has come, in seconds. It follows <see cref="Clock"/>.</summary>
	float _done;

	protected override void OnStart()
	{
		if ( Props.Count == 0 ) Props = [.. Riders.Select( Find )];
		foreach ( var part in Parts )
		{
			if ( part.Off ) _off.Add( part );
			if ( part.Kind == Kinds.Counter ) _values[part] = part.Value;
			if ( part.Kind == Kinds.Timer ) _waits[part] = part.Interval;
			if ( part.Kind == Kinds.Train && MakeTrain( part ) is { } train ) _trains[part.Name] = train;
		}
		// The map has the riders where they are on a train that isn't turned yet.
		_carried = [.. Riders.Select( rider => _trains.TryGetValue( rider.Train, out var train )
			? (train, new Transform( train.Part.Position ).ToLocal( rider.Place )) : default )];
		foreach ( var part in Parts.Where( part => part.Kind == Kinds.Start ) ) Cause( part, "OnMapSpawn" );
	}

	/// <summary>The prop of a rider: the one that stands where the map has it. It can be anywhere in the scene's tree of objects.</summary>
	GameObject Find( Rider rider )
	{
		var place = WorldTransform.PointToWorld( rider.Place.Position );
		return Scene.GetAllObjects( true ).FirstOrDefault( prop => prop.Tags.Has( "source1_entity" )
			&& prop.WorldPosition.AlmostEqual( place, 0.1f ) && prop.GetComponent<ModelRenderer>( true ).IsValid() );
	}

	Train MakeTrain( Part part )
	{
		var points = Parts.Where( other => other.Kind == Kinds.Point ).ToArray();
		if ( points.FirstOrDefault( point => IsNamed( point, part.Next ) ) is not { } first ) return null;
		var path = new List<Part> { first };
		while ( After( path[^1], points ) is { } next && !path.Contains( next ) ) path.Add( next );
		while ( points.FirstOrDefault( point => IsNamed( path[0], point.Next ) ) is { } before && !path.Contains( before ) )
			path.Insert( 0, before );
		if ( path.Count < 2 ) return null;

		var distances = new float[path.Count];
		for ( var i = 1; i < path.Count; i++ ) distances[i] = distances[i - 1] + path[i].Position.Distance( path[i - 1].Position );
		var train = new Train { Part = part, Path = [.. path], Distances = distances, Distance = distances[path.IndexOf( first )] };
		train.Settle();
		if ( part.Moves ) train.Speed = part.Speed;
		return train;
	}

	/// <summary>
	/// The point of a path that comes after another one, or null at its end. Depot and Tower have lost the point where the plane touches
	/// down, so in the game its path ends there, with the rest of it left over. If a next point is missing, the path goes on with the
	/// nearest other piece of a path that no point leads to.
	/// </summary>
	static Part After( Part point, Part[] points )
	{
		if ( string.IsNullOrEmpty( point.Next ) ) return null;
		bool Leads( Part other ) => points.Any( next => IsNamed( next, other.Next ) );
		return points.FirstOrDefault( next => IsNamed( next, point.Next ) )
			?? points.Where( other => other != point && Leads( other ) && !points.Any( before => IsNamed( other, before.Next ) ) )
				.MinBy( other => other.Position.DistanceSquared( point.Position ) );
	}

	static bool IsNamed( Part part, string name ) =>
		!string.IsNullOrEmpty( name ) && string.Equals( part.Name, name, StringComparison.OrdinalIgnoreCase );

	protected override void OnUpdate()
	{
		Clock += Time.Delta;
		if ( Application.IsDedicatedServer || _carried is null ) return;
		for ( var i = 0; i < MostSteps && _done < Clock; i++ ) Advance( MathF.Min( Step, Clock - _done ) );
		for ( var i = 0; i < _carried.Length; i++ )
		{
			var (train, offset) = _carried[i];
			// The host sends where a networked prop is.
			if ( train is null || !Props[i].IsValid() || Props[i].IsProxy ) continue;
			var place = WorldTransform.ToWorld( train.Place.ToWorld( offset ) );
			Props[i].WorldPosition = place.Position;
			Props[i].WorldRotation = place.Rotation;
		}
	}

	/// <summary>Does everything that happens in a short time.</summary>
	void Advance( float seconds )
	{
		_done += seconds;
		for ( var i = 0; i < _waiting.Count; i++ )
		{
			var (time, line, value) = _waiting[i];
			if ( time > _done ) continue;
			_waiting.RemoveAt( i-- );
			Tell( line, value );
		}
		foreach ( var timer in _waits.Keys.ToArray() )
		{
			if ( _off.Contains( timer ) || (_waits[timer] -= seconds) > 0 ) continue;
			_waits[timer] += MathF.Max( timer.Interval, Step );
			Cause( timer, "OnTimer" );
		}
		foreach ( var train in _trains.Values )
			if ( train.Speed != 0 ) Move( train, seconds );
	}

	/// <summary>Moves a train, and causes the events of the points that it passes. It stops at either end of its path.</summary>
	void Move( Train train, float seconds )
	{
		var from = train.Distance;
		var to = from + train.Speed * seconds;
		train.Distance = to.Clamp( 0, train.Distances[^1] );
		train.Settle();
		for ( var i = 0; i < train.Path.Length; i++ )
		{
			var at = train.Distances[i];
			if ( to > from ? at > from && at <= to : at < from && at >= to ) Cause( train.Path[i], "OnPass" );
		}
		if ( train.Distance != to ) train.Speed = 0;
	}

	/// <summary>Does the lines that a part has for an event, each after its delay.</summary>
	void Cause( Part part, string happened, string value = "" )
	{
		foreach ( var line in part.Lines )
		{
			if ( !line.Event.Equals( happened, StringComparison.OrdinalIgnoreCase ) || line.Once && !_spent.Add( line ) ) continue;
			var given = string.IsNullOrEmpty( line.Value ) ? value : line.Value;
			if ( line.Delay > 0 ) _waiting.Add( (_done + line.Delay, line, given) );
			else Tell( line, given );
		}
	}

	/// <summary>Tells the target of a line to do something.</summary>
	void Tell( Line line, string value )
	{
		var input = line.Input.ToLowerInvariant();
		float.TryParse( value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number );
		foreach ( var part in Parts )
			if ( IsNamed( part, line.Target ) ) Tell( part, input, number );
		if ( input != "setparent" || !_trains.TryGetValue( value, out var train ) || _carried is null ) return;
		for ( var i = 0; i < Riders.Count; i++ )
			if ( line.Target.Equals( Riders[i].Name, StringComparison.OrdinalIgnoreCase ) && _carried[i].Train is { } last )
				_carried[i] = (train, train.Place.ToLocal( last.Place.ToWorld( _carried[i].Offset ) ));
	}

	void Tell( Part part, string input, float number )
	{
		if ( input == "disable" ) _off.Add( part );
		else if ( input == "enable" )
		{
			if ( _off.Remove( part ) && part.Kind == Kinds.Timer ) _waits[part] = part.Interval;
		}
		else if ( part.Kind == Kinds.Train ) Drive( part, input, number );
		else if ( _off.Contains( part ) ) return;
		else if ( part.Kind == Kinds.Relay && input == "trigger" ) Cause( part, "OnTrigger" );
		else if ( part.Kind == Kinds.Counter ) Count( part, input, number );
		else if ( part.Kind == Kinds.Sound && input == "playsound" ) Play( part );
	}

	void Drive( Part part, string input, float number )
	{
		if ( !_trains.TryGetValue( part.Name, out var train ) ) return;
		train.Speed = input switch
		{
			"startforward" => part.Speed,
			"startbackward" => -part.Speed,
			"stop" => 0,
			// Both take a share of the full speed. Only the second one can turn the train around.
			"setspeed" => part.Speed * number.Clamp( 0, 1 ) * (train.Speed < 0 ? -1 : 1),
			"setspeeddir" => part.Speed * number.Clamp( -1, 1 ),
			_ => train.Speed
		};
	}

	void Count( Part part, string input, float number )
	{
		var value = input switch
		{
			"add" => _values[part] + number,
			"subtract" => _values[part] - number,
			"setvalue" => number,
			_ => float.NaN
		};
		if ( float.IsNaN( value ) ) return;
		_values[part] = part.Max > part.Min ? value.Clamp( part.Min, part.Max ) : value;
		Cause( part, "OutValue", _values[part].ToString( CultureInfo.InvariantCulture ) );
	}

	/// <summary>Plays a sound, unless this is only catching up.</summary>
	void Play( Part part )
	{
		if ( Clock - _done < 1 && SoundFile.Load( part.Sound ) is { } sound ) Sound.PlayFile( sound );
	}
}
