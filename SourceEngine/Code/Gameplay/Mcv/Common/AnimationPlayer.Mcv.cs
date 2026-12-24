using System;
using Sandbox.Animation;

namespace Source1;

public sealed partial class AnimationPlayer
{
	/// <summary>Actions that play over another pose than <see cref="ActionBase"/>, such as a gun's shots while it rests on its bipod.</summary>
	internal Dictionary<string, string> ActionBases { get; } = new( StringComparer.OrdinalIgnoreCase );
	string BaseOf( string action ) => ActionBases.GetValueOrDefault( action ) ?? ActionBase;
	/// <summary>
	/// Additive actions play their own blend grid rather than its neutral cell, and a pose parameter spans the range of every
	/// sequence that reads it rather than only the first one's. For viewmodels whose shots are authored at the hip and aimed.
	/// </summary>
	public bool UseActionGrids { get; set; }

	/// <summary>A masked action blended by a pose parameter needs each of its cells filled in from the idle, as the whole clip is.</summary>
	HashSet<string> MaskedCells( IEnumerable<SourceModelSequenceData> actions ) => !UseActionGrids ? []
		: actions.Where( s => !s.Delta && s.BoneMask is not null ).SelectMany( s => s.BlendGrid ?? [] ).ToHashSet( StringComparer.OrdinalIgnoreCase );

	SourceModelSequenceData.BlendAxis SharedRange( SourceModelSequenceData.BlendAxis axis )
	{
		if ( !UseActionGrids || _axes.ContainsKey( axis.Parameter ) || axis.Loop != 0 ) return axis;
		var shared = _sequences.All.SelectMany( s => s.BlendAxes ?? [] ).Where( a => string.Equals( a.Parameter, axis.Parameter, StringComparison.OrdinalIgnoreCase ) ).ToArray();
		return new() { Parameter = axis.Parameter, Positions = axis.Positions, Min = shared.Min( a => a.Min ), Max = shared.Max( a => a.Max ) };
	}

	/// <summary>Adds what a masked action's mask leaves out, such as the recoil of a shot that also moves a bowstring.</summary>
	GraphBuilder.Node WithRemainder( GraphBuilder builder, GraphBuilder.Node pose, SourceModelSequenceData sequence, Func<string, GraphBuilder.Node> play )
	{
		if ( !UseActionGrids || sequence.AdditiveLayers.FirstOrDefault( layer => layer.StartsWith( "__additive/", StringComparison.Ordinal ) ) is not { } rest || !HasClip( rest ) ) return pose;
		var layers = builder.Layers( pose );
		layers.AddLayer( play( rest ), new() { BlendMode = GraphBuilder.LayerBlendMode.Additive, IgnoreEvents = true } );
		return layers;
	}

	/// <summary>What fades an additive layer of a sequence in or out, or null for one that is always on.</summary>
	static GraphBuilder.Node LayerWeight( GraphBuilder builder, SourceModelSequenceData sequence, string layer, Dictionary<string, GraphBuilder.Node> parameters ) =>
		sequence.LayerParameters?.GetValueOrDefault( layer ) is { } parameter ? parameters.GetValueOrDefault( parameter )
			: sequence.CoveredLayers?.GetValueOrDefault( layer ) is { } cover && parameters.GetValueOrDefault( cover ) is { } covering
				? builder.Remap( covering, new Vector2( 0, 1 ), new Vector2( 1, 0 ) ) : null;
}
