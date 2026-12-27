using System;

namespace Source1;

// Where people and animals are in the spawn menu's pictures, which have the center of the model's bounds in their middle.
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// The center of a body, by where most of its outline is. By its bounds, a rifle would push the soldier behind it out of the middle.
	/// </summary>
	/// <param name="yaw">Which way the camera looks, in degrees.</param>
	private static Vector3 FindOutlineCenter( List<Vector3> points, float yaw )
	{
		var bounds = BBox.FromPoints( points );
		var right = Rotation.FromYaw( yaw ).Right;
		// The outline in flat rows, each from its leftmost vertex to its rightmost one.
		const int RowCount = 32;
		var rows = Enumerable.Repeat( (From: float.MaxValue, To: float.MinValue), RowCount ).ToArray();
		foreach ( var point in points )
		{
			ref var row = ref rows[Math.Clamp( (int)((point.z - bounds.Mins.z) / bounds.Size.z * RowCount), 0, RowCount - 1 )];
			var side = point.Dot( right );
			row = (Math.Min( row.From, side ), Math.Max( row.To, side ));
		}
		float width = 0, moment = 0;
		foreach ( var (from, to) in rows )
		{
			if ( to <= from ) continue;
			width += to - from;
			moment += (to - from) * (from + to) / 2;
		}
		var center = bounds.Center;
		return width > 0 ? center + right * (moment / width - center.Dot( right )) : center;
	}

	/// <summary>The bounds to give a person or animal who faces ahead.</summary>
	/// <param name="bounds">What has to be inside.</param>
	/// <param name="center">What is to be in the middle from left to right. The height doesn't matter.</param>
	private static BBox GetStandingBounds( BBox bounds, Vector3 center )
	{
		// They stand on their own feet, even if the soles reach a little below the origin. A fish is as far below its origin as above it.
		if ( bounds.Mins.z > bounds.Size.z * -0.1f ) bounds.Mins.z = 0;
		// The menu also counts the box that they move in, which is wider than a person with their arms down. It mustn't stick out here.
		var minLength = bounds.Size.z * 0.3f;
		var length = Math.Max( Math.Max( bounds.Maxs.x - center.x, center.x - bounds.Mins.x ), minLength );
		// The menu turns a model that is longer than it is wide, and they would face sideways.
		var width = Math.Max( Math.Max( bounds.Maxs.y - center.y, center.y - bounds.Mins.y ), length + 1 );
		return new( new Vector3( center.x - length, center.y - width, bounds.Mins.z ),
			new Vector3( center.x + length, center.y + width, bounds.Maxs.z ) );
	}
}
