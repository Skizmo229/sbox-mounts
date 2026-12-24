using System;

namespace Source1.Mcv;

/// <summary>
/// A rubber hose between something on a vehicle that moves and something that doesn't, such as the fuel line from a long-tail's engine, which swings
/// round on its post, to the can that it draws from. It leaves each end the way that it is fitted there, and sags between them by as much as its length
/// lets it, so that it hangs slacker as they come closer. It is drawn again as they move. Nothing touches it.
/// </summary>
[Title( "Vehicle Hose" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleHose : Component
{
	/// <summary>What one end of it is fitted to, where on that, and the way that it comes out of there, in that thing's own space.</summary>
	[Property] public GameObject From { get; set; }
	[Property] public Vector3 Start { get; set; }
	[Property] public Vector3 Leaving { get; set; }
	/// <summary>Where the other end goes in, and the way that it comes out of there, in this object's own space.</summary>
	[Property] public Vector3 End { get; set; }
	[Property] public Vector3 Entering { get; set; }
	/// <summary>How long it is. Pulled further apart than this, it runs straighter but never breaks.</summary>
	[Property] public float Length { get; set; }

	/// <summary>How many points it is drawn through, and how much of the way across it each end keeps the way that it leaves that.</summary>
	const int Points = 16;
	const float Stiffness = 0.3f;

	LineRenderer _line;
	readonly List<Vector3> _points = new( Points );

	protected override void OnStart() => _line = GetComponent<LineRenderer>();

	protected override void OnUpdate()
	{
		if ( !_line.IsValid() || !From.IsValid() ) return;
		var a = From.WorldTransform.PointToWorld( Start );
		var b = WorldTransform.PointToWorld( End );
		var chord = a.Distance( b );
		var (leaving, entering) = (a + From.WorldRotation * Leaving.Normal * (chord * Stiffness), b + WorldRotation * Entering.Normal * (chord * Stiffness));
		// The middle of a slack span sags by about this much for its length to fit between its ends.
		var sag = MathF.Sqrt( MathF.Max( 0, 3 * chord * (Length - chord) / 8 ) );
		_points.Clear();
		for ( var i = 0; i < Points; i++ )
		{
			var t = i / (Points - 1f);
			var u = 1 - t;
			_points.Add( u * u * u * a + 3 * u * u * t * leaving + 3 * u * t * t * entering + t * t * t * b + Vector3.Down * (sag * 4 * t * u) );
		}
		_line.VectorPoints = _points;
	}
}
