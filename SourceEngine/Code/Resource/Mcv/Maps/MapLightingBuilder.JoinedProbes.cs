using System;

namespace Source1;

internal sealed partial class MapLightingBuilder
{
	/// <summary>Light probes in as few volumes as the light allows. The shared loader makes one volume for each cell of the map.</summary>
	/// <param name="lightIds">The world lights that s&amp;box has as lights.</param>
	/// <param name="worldIndices">For each world light its place in <paramref name="lightIds"/>, or -1.</param>
	private PreparedProbes PrepareJoinedLightProbes( BspLightingContext lighting, int[] lightIds, int[] worldIndices )
	{
		var candidates = new Dictionary<int, int[]>();
		var cells = new List<LightProbeJoiner.Cell>();
		for ( var i = 0; i < bsp.leaves.Length; i++ )
		{
			var leaf = bsp.leaves[i];
			var isSolid = (leaf.Contents & 1) != 0;
			if ( isSolid || bsp.skyboxAreas.Contains( leaf.Area ) || leaf.Bounds.Size is not { x: > 0, y: > 0, z: > 0 } ) continue;
			candidates[i] = bsp.ProbeLightCandidates( leaf, lighting );
			cells.Add( new( i, leaf.Bounds, bsp.SelectProbeLights( i, candidates[i], worldIndices, lighting ) ) );
		}

		var joiner = new LightProbeJoiner( bsp, cells );
		var prepared = joiner.Join().Select( group =>
			PrepareGroup( group, joiner, [.. group.Cells.SelectMany( cell => candidates[cell.Leaf] ).Distinct()], worldIndices, lighting ) ).ToList();
		Log.Trace( $"{loader.FullPath}: joined {cells.Count} cells into {prepared.Count} light probe volumes." );
		return new PreparedProbes( lightIds, prepared );
	}

	/// <summary>A cell on its own gets the same probes as from the shared loader.</summary>
	/// <param name="candidates">The world lights that can reach any of its cells.</param>
	private PreparedLeaf PrepareGroup( LightProbeJoiner.Group group, LightProbeJoiner joiner, int[] candidates, int[] worldIndices,
		BspLightingContext lighting )
	{
		Span<Vector3> cube = stackalloc Vector3[6];
		Span<int> indices = stackalloc int[4];
		Span<float> strengths = stackalloc float[4];
		indices.Fill( -1 );
		for ( var i = 0; i < group.Lights.Length; i++ ) indices[i] = worldIndices[group.Lights[i]];

		var isJoined = group.Cells.Count > 1;
		var first = group.Cells[0].Leaf;
		var counts = isJoined ? LightProbeJoiner.CountProbes( group.Bounds ) : bsp.ProbeCounts( first, candidates.Length > 0 );
		var textures = new BspProbeTextureData( counts );
		var probe = 0;
		for ( var z = 0; z < counts.z; z++ )
			for ( var y = 0; y < counts.y; y++ )
				for ( var x = 0; x < counts.x; x++ )
				{
					var place = LightProbeJoiner.GetProbePosition( group.Bounds, counts, x, y, z );
					var (leaf, position) = isJoined ? joiner.FindLightSource( place, group.Cells ) : (first, place);
					bsp.ambientLighting.Evaluate( leaf, position, cube );
					strengths.Clear();
					foreach ( var index in candidates )
					{
						var light = bsp.worldLights[index];
						var strength = bsp.ProbeLightStrength( light, position, lighting );
						if ( strength <= 0 ) continue;
						var channel = Array.IndexOf( group.Lights, index );
						if ( channel >= 0 ) strengths[channel] = strength * IndexedLightScale( light );
						else AddToCube( cube, light, position, strength );
					}
					textures.Write( probe++, cube, indices, strengths );
				}
		return new PreparedLeaf( first, group.Bounds, counts, textures );
	}

	/// <summary>Adds a light that isn't among the four of the volume to the light from all around.</summary>
	private static void AddToCube( Span<Vector3> cube, in PropWorldLight light, Vector3 position, float strength )
	{
		var direction = light.Type == BspWorldLightType.SkyLight ? -light.Normal : (light.Origin - position).Normal;
		for ( var side = 0; side < 6; side++ )
			cube[side] += light.Intensity * strength * Math.Max( 0, Vector3.Dot( direction, PropLightingState.Axes[side] ) );
	}
}
