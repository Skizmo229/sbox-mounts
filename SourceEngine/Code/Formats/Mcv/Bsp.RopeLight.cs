using System;
using static Source1.BspWorldLightType;

namespace Source1;

internal partial class BspFile
{
	/// <summary>The light a rope has at one of its points, by the game's own rule: the color of the light from all sides together,
	/// as bright as from the brightest side, and never above 1.</summary>
	/// <returns>Nothing inside a wall, or if the map has no such light.</returns>
	internal Vector3? RopeLight( Vector3 position, BspLightingContext lighting )
	{
		if ( ambientLighting is null ) return null;
		int index = FindLeaf( position );
		var leaf = leaves[index];
		if ( (leaf.Contents & 1) != 0 ) return null;
		Span<Vector3> sides = stackalloc Vector3[6];
		ambientLighting.Evaluate( index, position, sides );
		foreach ( int candidate in ProbeLightCandidates( leaf, lighting ) )
		{
			var light = worldLights[candidate];
			var direction = light.Type == SkyLight ? -light.Normal : (light.Origin - position).Normal;
			if ( light.Type == SkyLight && !TraceOpaque( position, direction * (32768 * 1.74f), lighting ).Sky ) continue;
			var color = light.Intensity * ProbeLightStrength( light, position, lighting );
			for ( int side = 0; side < 6; side++ )
				sides[side] += color * Math.Max( 0, Vector3.Dot( direction, PropLightingState.Axes[side] ) );
		}

		var total = Vector3.Zero;
		float brightest = 0;
		foreach ( var side in sides )
		{
			total += side;
			brightest = Math.Max( brightest, side.Length );
		}
		var result = total.Normal * brightest;
		return result / Math.Max( 1, Math.Max( result.x, Math.Max( result.y, result.z ) ) );
	}
}
