using System;

namespace Source1;

/// <summary>
/// Runs the scenery that moves along paths in a map (func_tracktrain and path_track), such as the plane that lands behind the airfield of
/// Military Conflict: Vietnam's Depot and later leaves again. Points of the path start timers, timers change counters, and counters set the
/// speed. These entities only affect each other, so every machine simulates them by itself from the moment it loads the map. Someone who
/// joins later sees them from the start.
/// </summary>
[Title( "Source Map Trains" ), Category( "Source Engine" )]
public sealed partial class MapTrains : Component
{
	/// <summary>In seconds.</summary>
	const float MaxTimeStep = 0.05f;
	/// <summary>Keeps the game from freezing while a loaded scene catches up.</summary>
	const int MaxStepsPerFrame = 5000;

	[Property] public List<TrainEntity> Entities { get; set; } = [];
	[Property] public List<CarriedProp> CarriedProps { get; set; } = [];
	/// <summary>The object of each carried prop, found at the start.</summary>
	[Property] public List<GameObject> PropObjects { get; set; } = [];
	/// <summary>Seconds since the start. A saved scene goes on from there.</summary>
	[Property] public float ElapsedTime { get; set; }

	/// <summary>The train that carries a prop now, or null, and the prop's transform on it.</summary>
	readonly record struct Attachment( Train Train, Transform Offset );

	readonly Dictionary<string, Train> _trains = new( StringComparer.OrdinalIgnoreCase );
	/// <summary>In the order of <see cref="CarriedProps"/>.</summary>
	Attachment[] _attachments;
	/// <summary>Follows <see cref="ElapsedTime"/>.</summary>
	float _simulatedTime;

	protected override void OnStart()
	{
		if ( PropObjects.Count == 0 ) PropObjects = [.. CarriedProps.Select( FindPropObject )];
		foreach ( var entity in Entities )
		{
			if ( entity.StartsDisabled ) _disabled.Add( entity );
			if ( entity.Kind == TrainEntityKind.Counter ) _counterValues[entity] = entity.InitialValue;
			if ( entity.Kind == TrainEntityKind.Timer ) _timerRemaining[entity] = entity.Interval;
			if ( entity.Kind == TrainEntityKind.Train && CreateTrain( entity ) is { } train ) _trains[entity.Name] = train;
		}
		// The map places the props relative to a train that isn't turned yet
		_attachments = [.. CarriedProps.Select( prop => _trains.TryGetValue( prop.TrainName, out var train )
			? new Attachment( train, new Transform( train.Entity.Position ).ToLocal( prop.InitialTransform ) ) : default )];
		foreach ( var entity in Entities.Where( entity => entity.Kind == TrainEntityKind.MapSpawn ) ) FireOutput( entity, "OnMapSpawn" );
	}

	/// <summary>The prop that stands where the map placed it, anywhere in the scene's tree of objects.</summary>
	GameObject FindPropObject( CarriedProp carried )
	{
		var position = WorldTransform.PointToWorld( carried.InitialTransform.Position );
		return Scene.GetAllObjects( true ).FirstOrDefault( prop => prop.Tags.Has( "source1_entity" )
			&& prop.WorldPosition.AlmostEqual( position, 0.1f ) && prop.GetComponent<ModelRenderer>( true ).IsValid() );
	}

	protected override void OnUpdate()
	{
		ElapsedTime += Time.Delta;
		if ( Application.IsDedicatedServer || _attachments is null ) return;
		for ( var i = 0; i < MaxStepsPerFrame && _simulatedTime < ElapsedTime; i++ )
			Advance( MathF.Min( MaxTimeStep, ElapsedTime - _simulatedTime ) );
		for ( var i = 0; i < _attachments.Length; i++ )
		{
			var (train, offset) = _attachments[i];
			// The host sends the transform of a networked prop
			if ( train is null || !PropObjects[i].IsValid() || PropObjects[i].IsProxy ) continue;
			var transform = WorldTransform.ToWorld( train.Transform.ToWorld( offset ) );
			PropObjects[i].WorldPosition = transform.Position;
			PropObjects[i].WorldRotation = transform.Rotation;
		}
	}

	void Advance( float seconds )
	{
		_simulatedTime += seconds;
		SendPendingInputs();
		RunTimers( seconds );
		foreach ( var train in _trains.Values )
			if ( train.Speed != 0 ) MoveTrain( train, seconds );
	}

	/// <summary>Fires the outputs of the points that the train passes. It stops at either end of its path.</summary>
	void MoveTrain( Train train, float seconds )
	{
		var from = train.Distance;
		var to = from + train.Speed * seconds;
		train.Distance = to.Clamp( 0, train.PointDistances[^1] );
		train.UpdateTransform();
		for ( var i = 0; i < train.Path.Length; i++ )
		{
			var pointDistance = train.PointDistances[i];
			var hasPassed = to > from ? pointDistance > from && pointDistance <= to : pointDistance < from && pointDistance >= to;
			if ( hasPassed ) FireOutput( train.Path[i], "OnPass" );
		}
		if ( train.Distance != to ) train.Speed = 0;
	}
}
