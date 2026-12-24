using System;
using System.Text.Json.Serialization;

namespace Source1;

public sealed partial class SourceModelSequenceData
{
	/// <summary>The pose parameter that fades in one of the <see cref="AdditiveLayers"/>, for those that aren't always on.</summary>
	[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingDefault )]
	public Dictionary<string, string> LayerParameters { get; set; }
	/// <summary>The pose parameter that fades out one of the <see cref="AdditiveLayers"/>, by fading in a whole pose authored on top of it.</summary>
	[JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingDefault )]
	public Dictionary<string, string> CoveredLayers { get; set; }
}

internal static class FadedLayers
{
	/// <summary>
	/// CS:GO's branch authors a layer that a pose parameter fades in with no end: from nothing at the start to all of it
	/// at the tail. Its movement is mixed from walk, run and crouch layers this way.
	/// </summary>
	internal static bool IsFadedIn( this SourceModelSequenceData.LayerRamp ramp ) => ramp.Start == ramp.End && ramp.Tail > ramp.Start;
	internal static float FadeIn( this SourceModelSequenceData.LayerRamp ramp, float parameter ) => Math.Clamp( (parameter - ramp.Start) / (ramp.Tail - ramp.Start), 0, 1 );
}
