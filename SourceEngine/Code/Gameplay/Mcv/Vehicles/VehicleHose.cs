using System;

namespace Source1.Mcv;

/// <summary>
/// A rubber hose between something on a vehicle that moves and something that doesn't, such as the fuel line from a long-tail's motor,
/// which swings around on its post, to the can that it draws from. The hose leaves each end the way that it is fitted there, and sags
/// between them by as much as its length lets it, so that it hangs slacker as they come closer. It is drawn again as they move. Nothing
/// touches it.
/// </summary>
[Title( "Vehicle Hose" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleHose : Component
{
	/// <summary>What the hose starts at.</summary>
	[Property] public GameObject From { get; set; }
	/// <summary>Where the hose starts on that.</summary>
	[Property] public Vector3 Start { get; set; }
	/// <summary>Direction in which the hose leaves its start, seen from that.</summary>
	[Property] public Vector3 Leaving { get; set; }
	/// <summary>Where the hose ends on the vehicle.</summary>
	[Property] public Vector3 End { get; set; }
	/// <summary>Direction in which the hose sticks out of its end, seen from the vehicle.</summary>
	[Property] public Vector3 Entering { get; set; }
	/// <summary>Length of the hose in inches. If its ends are further apart than this, it runs straighter but never breaks.</summary>
	[Property] public float Length { get; set; }

	/// <summary>How many points the hose is drawn through.</summary>
	const int Points = 16;
	/// <summary>
	/// The share of the distance between the ends over which the hose keeps the direction in which it leaves each of them.
	/// </summary>
	const float Stiffness = 0.3f;

	LineRenderer _line;
	readonly List<Vector3> _points = new( Points );

	protected override void OnStart() => _line = GetComponent<LineRenderer>();

	protected override void OnUpdate()
	{
		if ( !_line.IsValid() || !From.IsValid() ) return;
		var start = From.WorldTransform.PointToWorld( Start );
		var end = WorldTransform.PointToWorld( End );
		var distance = start.Distance( end );
		// The hose is a curve that is drawn toward these two points on its way.
		var leaving = start + From.WorldRotation * Leaving.Normal * (distance * Stiffness);
		var entering = end + WorldRotation * Entering.Normal * (distance * Stiffness);
		// The middle of a slack hose sags by about this much for its length to fit between its ends.
		var sag = MathF.Sqrt( MathF.Max( 0, 3 * distance * (Length - distance) / 8 ) );
		_points.Clear();
		for ( var i = 0; i < Points; i++ )
		{
			var t = i / (Points - 1f);
			var u = 1 - t;
			var point = u * u * u * start + 3 * u * u * t * leaving + 3 * u * t * t * entering + t * t * t * end;
			_points.Add( point + Vector3.Down * (sag * 4 * t * u) );
		}
		_line.VectorPoints = _points;
	}
}
