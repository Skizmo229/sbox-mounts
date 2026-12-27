using System;
using System.Text.Json.Serialization;

namespace Source1;

// Additive layers of a sequence that pose parameters fade in and out.
public sealed partial class SourceModelSequenceData
{
	/// <summary>The pose parameters that fade in <see cref="AdditiveLayers"/>, by the layer. One that is always on isn't here.</summary>
	[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingDefault )]
	public Dictionary<string, string> FadeInParameters { get; set; }
	/// <summary>The pose parameters that fade out a layer, by the layer. They do so by fading in a whole pose on top of it.</summary>
	[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingDefault )]
	public Dictionary<string, string> FadeOutParameters { get; set; }
}

/// <summary>Reads the ramps of layers that a pose parameter only fades in.</summary>
internal static class LayerRampExtensions
{
	/// <summary>
	/// CS:GO's branch writes a layer that never fades out with an end equal to its start. It has its full strength from the tail on.
	/// Movement is mixed from walk, run and crouch layers this way.
	/// </summary>
	internal static bool IsFadeInOnly( this SourceModelSequenceData.LayerRamp ramp ) => ramp.Start == ramp.End && ramp.Tail > ramp.Start;

	/// <summary>The layer's strength, from 0 to 1.</summary>
	internal static float EvaluateFadeIn( this SourceModelSequenceData.LayerRamp ramp, float parameter ) =>
		Math.Clamp( (parameter - ramp.Start) / (ramp.Tail - ramp.Start), 0, 1 );
}
