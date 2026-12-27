using System;

namespace Source1.Mcv;

/// <summary>Missiles that are all alike, on rails side by side, in the model of their launcher.</summary>
internal sealed record MissileShape
{
	/// <summary>Path of the finished model of one missile in the mount. It points ahead, with its nose at the origin.</summary>
	public required string Path { get; init; }
	/// <summary>Tips of the missiles' noses once the launcher is level, in the order that they leave.</summary>
	public required Vector3[] NoseTips { get; init; }
	/// <summary>
	/// Box around a missile, relative to the tip of its nose. What lies wholly in it is the missile, except for <see cref="RailParts"/> and
	/// <see cref="OtherParts"/>.
	/// </summary>
	public required BBox Box { get; init; }
	/// <summary>Boxes of what isn't the missile, relative to the tip of its nose.</summary>
	public BBox[] RailParts { get; init; } = [];
	/// <summary>Boxes of what isn't a missile, on the level launcher.</summary>
	public BBox[] OtherParts { get; init; } = [];

	/// <summary>Number of the missile that a part of the launcher belongs to, or -1.</summary>
	/// <param name="level">Box around the part once the launcher is level.</param>
	public int IndexOf( BBox level )
	{
		if ( OtherParts.Any( box => box.Contains( level ) ) ) return -1;
		return Array.FindIndex( NoseTips, tip =>
			Box.Contains( level.Translate( -tip ) ) && !RailParts.Any( rail => rail.Contains( level.Translate( -tip ) ) ) );
	}
}
