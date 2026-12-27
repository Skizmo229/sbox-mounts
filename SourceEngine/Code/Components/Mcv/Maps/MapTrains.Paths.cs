using System;

namespace Source1;

// Paths, and where the trains are on them.
public sealed partial class MapTrains
{
	sealed class Train
	{
		const float DefaultWheelBase = 100;

		internal TrainEntity Entity;
		internal TrainEntity[] Path;
		/// <summary>Along the path, in the order of <see cref="Path"/>.</summary>
		internal float[] PointDistances;
		/// <summary>Along the path.</summary>
		internal float Distance;
		/// <summary>Negative when the train goes backward.</summary>
		internal float Speed;
		internal Transform Transform;

		/// <summary>The path goes straight on past both ends.</summary>
		Vector3 GetPosition( float distance )
		{
			var i = 0;
			while ( i < Path.Length - 2 && distance > PointDistances[i + 1] ) i++;
			var length = PointDistances[i + 1] - PointDistances[i];
			var fraction = length > 0 ? (distance - PointDistances[i]) / length : 0;
			return Vector3.Lerp( Path[i].Position, Path[i + 1].Position, fraction, clamp: false ) + Vector3.Up * Entity.HeightAbovePath;
		}

		/// <summary>Turns the train along the line between its wheels.</summary>
		internal void UpdateTransform()
		{
			var wheelBase = Entity.WheelBase > 0 ? Entity.WheelBase : DefaultWheelBase;
			var position = GetPosition( Distance );
			var ahead = Speed < 0 ? position - GetPosition( Distance - wheelBase ) : GetPosition( Distance + wheelBase ) - position;
			Transform = new( position, ahead.IsNearlyZero() ? Transform.Rotation : Rotation.LookAt( ahead ) );
		}
	}

	/// <summary>Null if the train has no path.</summary>
	Train CreateTrain( TrainEntity entity )
	{
		var points = Entities.Where( other => other.Kind == TrainEntityKind.PathPoint ).ToArray();
		if ( points.FirstOrDefault( point => IsNamed( point, entity.NextPoint ) ) is not { } first ) return null;
		var path = new List<TrainEntity> { first };
		while ( FindNextPoint( path[^1], points ) is { } next && !path.Contains( next ) ) path.Add( next );
		while ( points.FirstOrDefault( point => IsNamed( path[0], point.NextPoint ) ) is { } previous && !path.Contains( previous ) )
			path.Insert( 0, previous );
		if ( path.Count < 2 ) return null;

		var distances = new float[path.Count];
		for ( var i = 1; i < path.Count; i++ ) distances[i] = distances[i - 1] + path[i].Position.Distance( path[i - 1].Position );
		var train = new Train
		{
			Entity = entity,
			Path = [.. path],
			PointDistances = distances,
			Distance = distances[path.IndexOf( first )]
		};
		train.UpdateTransform();
		if ( entity.StartsMoving ) train.Speed = entity.MaxSpeed;
		return train;
	}

	/// <summary>
	/// The next point of a path, or null at its end. Depot and Tower have lost the point where the plane touches down, so in the game its
	/// path ends there. If a point is missing, the path goes on with the nearest other piece that no point leads to.
	/// </summary>
	static TrainEntity FindNextPoint( TrainEntity point, TrainEntity[] points )
	{
		if ( string.IsNullOrEmpty( point.NextPoint ) ) return null;
		return points.FirstOrDefault( next => IsNamed( next, point.NextPoint ) )
			?? points.Where( other => other != point && StartsPiece( other ) )
				.MinBy( other => other.Position.DistanceSquared( point.Position ) );

		bool StartsPiece( TrainEntity other ) =>
			points.Any( next => IsNamed( next, other.NextPoint ) ) && !points.Any( previous => IsNamed( other, previous.NextPoint ) );
	}

	static bool IsNamed( TrainEntity entity, string name ) =>
		!string.IsNullOrEmpty( name ) && string.Equals( entity.Name, name, StringComparison.OrdinalIgnoreCase );
}
