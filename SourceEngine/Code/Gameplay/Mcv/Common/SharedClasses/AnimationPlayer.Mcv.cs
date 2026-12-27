using System;
using Sandbox.Animation;

namespace Source1;

// How view models' actions (shots, reloads) play over poses that pose parameters blend, such as from the hip to the sights.
public sealed partial class AnimationPlayer
{
	/// <summary>
	/// Plays additive actions by their own blend grid and not only its neutral cell, and gives a pose parameter the range of all sequences
	/// that read it. For view models that have both shots from the hip and aimed ones.
	/// </summary>
	public bool UseActionGrids { get; set; }

	/// <summary>The poses under actions that don't play over <see cref="ActionBase"/>, such as shots from a bipod, by the action.</summary>
	internal Dictionary<string, string> ActionBases { get; } = new( StringComparer.OrdinalIgnoreCase );
	string GetActionBase( string action ) => ActionBases.GetValueOrDefault( action ) ?? ActionBase;

	/// <summary>The clips in the blend grids of masked actions, which need the other bones filled in from the idle.</summary>
	HashSet<string> FindMaskedCells( IEnumerable<SourceModelSequenceData> actions ) => !UseActionGrids
		? []
		: actions.Where( s => !s.Delta && s.BoneMask is not null ).SelectMany( s => s.BlendGrid ?? [] )
			.ToHashSet( StringComparer.OrdinalIgnoreCase );

	/// <summary>Widens an axis of a blend grid to the range that all sequences together give its pose parameter.</summary>
	SourceModelSequenceData.BlendAxis WidenToSharedRange( SourceModelSequenceData.BlendAxis axis )
	{
		if ( !UseActionGrids || _axes.ContainsKey( axis.Parameter ) || axis.Loop != 0 ) return axis;
		var shared = _sequences.All.SelectMany( s => s.BlendAxes ?? [] )
			.Where( a => string.Equals( a.Parameter, axis.Parameter, StringComparison.OrdinalIgnoreCase ) ).ToArray();
		return new()
		{
			Parameter = axis.Parameter,
			Positions = axis.Positions,
			Min = shared.Min( a => a.Min ),
			Max = shared.Max( a => a.Max )
		};
	}

	/// <summary>Adds the movement outside of a masked action's mask, such as the recoil of a shot that also moves a bowstring.</summary>
	GraphBuilder.Node AddUnmaskedMotion( GraphBuilder builder, GraphBuilder.Node pose, SourceModelSequenceData sequence,
		Func<string, GraphBuilder.Node> createClipNode )
	{
		if ( !UseActionGrids
			|| sequence.AdditiveLayers
				.FirstOrDefault( layer => layer.StartsWith( "__additive/", StringComparison.Ordinal ) ) is not { } unmaskedLayer
			|| !HasClip( unmaskedLayer ) ) return pose;
		var layers = builder.Layers( pose );
		layers.AddLayer( createClipNode( unmaskedLayer ), new() { BlendMode = GraphBuilder.LayerBlendMode.Additive, IgnoreEvents = true } );
		return layers;
	}

	/// <summary>From the pose parameter that fades an additive layer in or out. Null for a layer that is always on.</summary>
	static GraphBuilder.Node CreateLayerWeight( GraphBuilder builder, SourceModelSequenceData sequence, string layer,
		Dictionary<string, GraphBuilder.Node> parameters )
	{
		if ( sequence.FadeInParameters?.GetValueOrDefault( layer ) is { } fadeInParameter )
			return parameters.GetValueOrDefault( fadeInParameter );
		if ( sequence.FadeOutParameters?.GetValueOrDefault( layer ) is { } fadeOutParameter
			&& parameters.GetValueOrDefault( fadeOutParameter ) is { } fadeOutNode )
			return builder.Remap( fadeOutNode, new Vector2( 0, 1 ), new Vector2( 1, 0 ) );
		return null;
	}
}
