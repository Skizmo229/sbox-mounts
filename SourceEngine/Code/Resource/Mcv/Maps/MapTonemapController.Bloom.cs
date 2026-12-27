using System;

namespace Source1;

// Passes the map's inputs on to MapBloom.
public sealed partial class MapTonemapController
{
	/// <summary>They set the exposure on a map with Source's own bloom.</summary>
	[Property] public List<MapBloom> WeightedBlooms { get; set; } = [];

	void ForEachWeightedBloom( Action<MapBloom> change )
	{
		foreach ( var bloom in WeightedBlooms.Where( x => x.IsValid() ) )
			change( bloom );
	}
}
