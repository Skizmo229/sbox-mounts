using System;
using Sandbox.Animation;

namespace Source1;

// How view models' actions (shots, reloads) play over poses that are blended by pose parameters, such as from the hip to the sights.
public sealed partial class AnimationPlayer
{
	/// <summary>
	/// The pose that an action plays over, by the action's name, for actions that don't play over <see cref="ActionBase"/>. An example are
	/// a gun's shots while it rests on its bipod.
	/// </summary>
	internal Dictionary<string, string> ActionBases { get; } = new( StringComparer.OrdinalIgnoreCase );
	/// <summary>The pose that an action plays over.</summary>
	string BaseOf( string action ) => ActionBases.GetValueOrDefault( action ) ?? ActionBase;
	/// <summary>
	/// Additive actions play their own blend grid rather than its neutral cell, and a pose parameter spans the range of every
	/// sequence that reads it rather than only the first one's. For view models whose shots are made both from the hip and aimed.
	/// </summary>
	public bool UseActionGrids { get; set; }

	/// <summary>
	/// The clips in the blend grids of masked actions. Such an action only moves some bones, so each of these clips needs the other bones
	/// filled in from the idle, as an action that is a single clip does.
	/// </summary>
	HashSet<string> MaskedCells( IEnumerable<SourceModelSequenceData> actions ) => !UseActionGrids
		? []
		: actions.Where( s => !s.Delta && s.BoneMask is not null ).SelectMany( s => s.BlendGrid ?? [] )
			.ToHashSet( StringComparer.OrdinalIgnoreCase );

	/// <summary>An axis of a blend grid, widened to the range that all of the model's sequences together give its pose parameter.</summary>
	SourceModelSequenceData.BlendAxis SharedRange( SourceModelSequenceData.BlendAxis axis )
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

	/// <summary>
	/// Adds the movement that a masked action's mask leaves out, such as the recoil of a shot that also moves a bowstring.
	/// </summary>
	/// <param name="builder">The graph to build in.</param>
	/// <param name="pose">The masked action.</param>
	/// <param name="sequence">The action's sequence.</param>
	/// <param name="play">Makes a node that plays a clip.</param>
	GraphBuilder.Node WithRemainder( GraphBuilder builder, GraphBuilder.Node pose, SourceModelSequenceData sequence,
		Func<string, GraphBuilder.Node> play )
	{
		if ( !UseActionGrids
			|| sequence.AdditiveLayers
				.FirstOrDefault( layer => layer.StartsWith( "__additive/", StringComparison.Ordinal ) ) is not { } rest
			|| !HasClip( rest ) ) return pose;
		var layers = builder.Layers( pose );
		layers.AddLayer( play( rest ), new() { BlendMode = GraphBuilder.LayerBlendMode.Additive, IgnoreEvents = true } );
		return layers;
	}

	/// <summary>
	/// The strength of an additive layer of a sequence, from the pose parameter that fades it in or out, or null for a layer that is always
	/// on.
	/// </summary>
	static GraphBuilder.Node LayerWeight( GraphBuilder builder, SourceModelSequenceData sequence, string layer,
		Dictionary<string, GraphBuilder.Node> parameters )
	{
		if ( sequence.LayerParameters?.GetValueOrDefault( layer ) is { } fadesIn )
			return parameters.GetValueOrDefault( fadesIn );
		if ( sequence.CoveredLayers?.GetValueOrDefault( layer ) is { } fadesOut && parameters.GetValueOrDefault( fadesOut ) is { } cover )
			return builder.Remap( cover, new Vector2( 0, 1 ), new Vector2( 1, 0 ) );
		return null;
	}
}
