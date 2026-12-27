using System;

namespace Source1.Mcv;

/// <summary>
/// A hose between a moving and a fixed part of a vehicle, such as a long-tail motor's fuel line. It is drawn as a Bézier curve that sags by
/// as much as its length allows, and collides with nothing.
/// </summary>
[Title( "Vehicle Hose" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleHose : Component
{
	const int PointCount = 16;
	/// <summary>Distance of the curve's control points from the ends, as a fraction of the distance between the ends.</summary>
	const float Stiffness = 0.3f;

	/// <summary>The moving part that the hose starts at.</summary>
	[Property] public GameObject StartObject { get; set; }
	/// <summary>Where the hose starts on that part.</summary>
	[Property] public Vector3 Start { get; set; }
	/// <summary>Direction in which the hose leaves that part, in the part's space.</summary>
	[Property] public Vector3 StartDirection { get; set; }
	/// <summary>Where the hose ends on the vehicle.</summary>
	[Property] public Vector3 End { get; set; }
	/// <summary>Direction in which the hose sticks out of its end, in the vehicle's space.</summary>
	[Property] public Vector3 EndDirection { get; set; }
	/// <summary>Length in inches. If the ends are further apart than this, the hose is straight and never breaks.</summary>
	[Property] public float Length { get; set; }

	LineRenderer _line;
	readonly List<Vector3> _points = new( PointCount );

	protected override void OnStart() => _line = GetComponent<LineRenderer>();

	protected override void OnUpdate()
	{
		if ( !_line.IsValid() || !StartObject.IsValid() ) return;
		var start = StartObject.WorldTransform.PointToWorld( Start );
		var end = WorldTransform.PointToWorld( End );
		var distance = start.Distance( end );
		var startControl = start + StartObject.WorldRotation * StartDirection.Normal * (distance * Stiffness);
		var endControl = end + WorldRotation * EndDirection.Normal * (distance * Stiffness);
		// The sag of a parabola of this length between the ends, which is close to that of a hanging hose.
		var sag = MathF.Sqrt( MathF.Max( 0, 3 * distance * (Length - distance) / 8 ) );
		_points.Clear();
		for ( var i = 0; i < PointCount; i++ )
		{
			var t = i / (PointCount - 1f);
			var u = 1 - t;
			var point = u * u * u * start + 3 * u * u * t * startControl + 3 * u * t * t * endControl + t * t * t * end;
			_points.Add( point + Vector3.Down * (sag * 4 * t * u) );
		}
		_line.VectorPoints = _points;
	}
}
