using System;
using System.Text.Json.Serialization;

namespace Source1;

// The additive layers of a sequence that pose parameters fade in and out.
public sealed partial class SourceModelSequenceData
{
	/// <summary>
	/// The pose parameter that fades in a layer of <see cref="AdditiveLayers"/>, by the layer's name. Layers that are always on aren't
	/// here.
	/// </summary>
	[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingDefault )]
	public Dictionary<string, string> LayerParameters { get; set; }
	/// <summary>
	/// The pose parameter that fades out a layer of <see cref="AdditiveLayers"/>, by the layer's name. The parameter fades in a whole pose
	/// on top of the layer, which covers it.
	/// </summary>
	[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingDefault )]
	public Dictionary<string, string> CoveredLayers { get; set; }
}

/// <summary>Reads the ramps of layers that a pose parameter fades in.</summary>
internal static class FadedLayers
{
	/// <summary>
	/// Whether a layer only fades in and never out again. CS:GO's branch writes such a layer with an end equal to its start: the layer goes
	/// from nothing at the start to its full strength at the tail. Its movement is mixed from walk, run and crouch layers this way.
	/// </summary>
	internal static bool IsFadedIn( this SourceModelSequenceData.LayerRamp ramp ) => ramp.Start == ramp.End && ramp.Tail > ramp.Start;

	/// <summary>The strength of such a layer at a value of its pose parameter, from 0 to 1.</summary>
	internal static float FadeIn( this SourceModelSequenceData.LayerRamp ramp, float parameter ) =>
		Math.Clamp( (parameter - ramp.Start) / (ramp.Tail - ramp.Start), 0, 1 );
}
