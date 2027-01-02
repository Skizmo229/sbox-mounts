using System;

namespace Source1.Mcv;

/// <summary>
/// The lid of the game's rifle crate, and how a weapon comes to rest on it. Two battens lie across the lid, so a weapon that is longer than
/// the space between them lies with one end on a batten. Lengths are in inches, from the middle of the crate's floor.
/// </summary>
static class CrateLid
{
	const float LidHeight = 14;
	const float BattenHeight = 15;
	/// <summary>How far to either side of the middle each batten starts and ends.</summary>
	const float BattenStart = 18;
	const float BattenEnd = 22.2f;
	/// <summary>How far to either side of the middle the lid reaches.</summary>
	const float LidEnd = 25.5f;
	/// <summary>Degrees that weapons are out of line with the crate.</summary>
	const float Yaw = 6;
	/// <summary>The underside of a weapon is looked at in slices of this length.</summary>
	const float SliceLength = 0.5f;

	/// <summary>
	/// The underside of a weapon along the crate: its height at the middle of each slice. Slices are counted from the crate's middle.
	/// </summary>
	readonly record struct Underside( int FirstSlice, float[] Heights )
	{
		internal float GetPosition( int slice ) => (FirstSlice + slice + 0.5f) * SliceLength;
	}

	/// <summary>
	/// Where a weapon lies on its side on the lid. Like a real one, it comes to rest where its weight is lowest. So this tries how far it can
	/// roll, tip over and lie to either side without anything of it being in the crate.
	/// </summary>
	/// <param name="points">Points on the weapon's surface. Upright, it points along y.</param>
	internal static Transform FindRest( IReadOnlyList<Vector3> points )
	{
		// Degrees.
		const float MaxRoll = 30;
		const float MaxTilt = 4;
		// With the magazine to the front.
		var onSide = Rotation.FromYaw( 180 + Yaw ) * Rotation.FromAxis( Vector3.Left, 90 );
		var alongWeapon = Rotation.FromYaw( Yaw ).Left;
		// The weight is taken to be spread like the points.
		var weightCenter = points.Aggregate( Vector3.Zero, ( sum, point ) => sum + point ) / points.Count;

		var best = (Height: float.MaxValue, Rotation: onSide, Shift: 0f);
		for ( var roll = -MaxRoll; roll <= MaxRoll; roll += 2 )
		{
			var rolled = Rotation.FromAxis( alongWeapon, roll ) * onSide;
			var (underside, center) = (FindUnderside( points, rolled ), rolled * weightCenter);
			foreach ( var shift in GetShifts( underside ) )
				for ( var tilt = -MaxTilt; tilt <= MaxTilt; tilt += 0.25f )
				{
					var slope = MathF.Tan( tilt.DegreeToRadian() );
					var height = FindHeight( underside, shift, slope ) + center.z + center.y * slope;
					if ( height < best.Height ) best = (height, Rotation.FromAxis( Vector3.Forward, tilt ) * rolled, shift);
				}
		}

		var middle = BBox.FromPoints( points.Select( point => best.Rotation * point ) ).Center.x;
		return new( new( -middle, best.Shift, FindHeight( FindUnderside( points, best.Rotation ), best.Shift, 0 ) ), best.Rotation );
	}

	/// <summary>
	/// How far a weapon may be moved along the crate: to the middle, or with either end just beside a batten if it is too long to lie between
	/// both.
	/// </summary>
	static IEnumerable<float> GetShifts( Underside weapon )
	{
		const float Gap = 0.3f;
		var (start, end) = (weapon.GetPosition( 0 ), weapon.GetPosition( weapon.Heights.Length - 1 ));
		yield return -(start + end) / 2;
		if ( end - start <= BattenStart * 2 ) yield break;
		// Neither end may hang over the edge.
		if ( end - start > BattenStart + LidEnd ) yield break;
		yield return BattenStart - Gap - end;
		yield return Gap - BattenStart - start;
	}

	static Underside FindUnderside( IReadOnlyList<Vector3> points, Rotation rotation )
	{
		var lowest = new SortedDictionary<int, float>();
		foreach ( var point in points )
		{
			var turned = rotation * point;
			var slice = (int)MathF.Floor( turned.y / SliceLength );
			lowest[slice] = MathF.Min( lowest.GetValueOrDefault( slice, float.MaxValue ), turned.z );
		}
		// A barrel only has points at its ends, so the slices in between are on the line from one to the next.
		var (slices, first) = (lowest.ToArray(), lowest.First().Key);
		var heights = new float[slices[^1].Key - first + 1];
		heights[0] = slices[0].Value;
		for ( var i = 1; i < slices.Length; i++ )
			for ( var slice = slices[i - 1].Key + 1; slice <= slices[i].Key; slice++ )
			{
				var fraction = (slice - slices[i - 1].Key) / (float)(slices[i].Key - slices[i - 1].Key);
				heights[slice - first] = MathX.Lerp( slices[i - 1].Value, slices[i].Value, fraction );
			}
		return new( first, heights );
	}

	/// <summary>How far up a weapon has to be for its underside to touch the crate but not be in it.</summary>
	/// <param name="shift">How far it is moved along the crate.</param>
	/// <param name="slope">How much it rises for each inch along the crate.</param>
	static float FindHeight( Underside weapon, float shift, float slope )
	{
		var height = float.MinValue;
		for ( var i = 0; i < weapon.Heights.Length; i++ )
		{
			var position = weapon.GetPosition( i );
			var below = MathF.Abs( position + shift ) switch
			{
				> LidEnd => float.MinValue,
				>= BattenStart and <= BattenEnd => BattenHeight,
				_ => LidHeight
			};
			height = MathF.Max( height, below - weapon.Heights[i] - position * slope );
		}
		return height;
	}
}
