using System;
using System.Buffers.Binary;

namespace Source1;

// Animation layers that a pose parameter fades in, as in CS:GO's branch, and where the hands' IK goes under such layers.
internal sealed partial class MdlFile
{
	/// <summary>How a mount's animations are layered, where that differs from Source's own.</summary>
	/// <param name="ReadsFadedLayers">Reads layers that a pose parameter only fades in.</param>
	/// <param name="ReadsTwoFramePoses">An aiming pose of two frames counts as a still pose, which is its first frame.</param>
	/// <param name="AppliesHandIkOnce">
	/// The hands' IK goes to the clip under the additive layers. Otherwise that of each layer adds up.
	/// </param>
	internal readonly record struct LayerRules( bool ReadsFadedLayers, bool ReadsTwoFramePoses, bool AppliesHandIkOnce );

	private sealed partial class AnimationImporter
	{
		/// <summary>The cell of a sequence's blend grid that a clip was made from, and its pose parameters.</summary>
		private readonly record struct BlendCell(
			AnimationSource Source, int Index, (int X, int Y) Cell, Dictionary<string, float> Parameters );

		private readonly record struct HandIk( List<IkRule>[] Rules, PoseBuffers Buffers );

		private sealed class LayerFades
		{
			/// <summary>The additive layers in their order.</summary>
			internal readonly List<(AnimationSource Source, int Index)> Layers = [];
			/// <summary>The pose parameter that fades in a layer, by the layer's name.</summary>
			internal readonly Dictionary<string, string> FadeIns = new( StringComparer.OrdinalIgnoreCase );
			/// <summary>The pose parameter that fades out a layer, by the layer's name.</summary>
			internal readonly Dictionary<string, string> FadeOuts = new( StringComparer.OrdinalIgnoreCase );
		}

		internal LayerRules Rules { get; init; }
		/// <summary>By the clip's name.</summary>
		private readonly Dictionary<string, BlendCell> blendCells = new( StringComparer.OrdinalIgnoreCase );

		private bool IsStillPose( StudioAnimDesc animation ) =>
			animation.NumFrames == 1 || Rules.ReadsTwoFramePoses && animation.NumFrames == 2;

		/// <summary>Finds the layers that a pose parameter fades in, and those that it covers by fading in a whole pose.</summary>
		private void ReadLayerFades( AnimationSource source, int index, SourceModelSequenceData metadata )
		{
			if ( !Rules.ReadsFadedLayers ) return;
			var fades = new LayerFades();
			CollectLayerFades( source, index, 0, null, fades );
			if ( fades.FadeIns.Count > 0 ) metadata.FadeInParameters = fades.FadeIns;
			if ( fades.FadeOuts.Count > 0 ) metadata.FadeOutParameters = fades.FadeOuts;
		}

		/// <summary>In the same order as DeltaLayers.</summary>
		/// <param name="depth">How many layers deep the sequence is.</param>
		/// <param name="parameter">The pose parameter that fades in the sequence itself, or null.</param>
		private void CollectLayerFades( AnimationSource source, int index, int depth, string parameter, LayerFades fades )
		{
			var sequence = source.Sequences[index];
			for ( var i = 0; i < sequence.NumAutoLayers && i < 64 && depth <= 8; i++ )
			{
				var entry = source.SequenceData( index, sequence.AutoLayerIndex + i * 24L, 24 );
				int layer = BinaryPrimitives.ReadInt16LittleEndian( entry );
				if ( (uint)layer >= source.Sequences.Length || Defined( source, layer ) is not { } child )
					continue;
				var fade = FindFadeParameter( source, entry ) ?? parameter;
				if ( (child.Source.Sequences[child.Index].Flags & SequenceDelta) == 0 )
				{
					// A whole pose that is faded in replaces the additive layers before it
					if ( fade is not null && depth == 0 ) AddFade( fades.Layers, fade, fades.FadeOuts );
					CollectLayerFades( child.Source, child.Index, depth + 1, fade, fades );
				}
				else if ( !fades.Layers.Contains( child ) )
				{
					fades.Layers.Add( child );
					if ( fade is not null ) AddFade( [child], fade, fades.FadeIns );
				}
			}
		}

		private static void AddFade( List<(AnimationSource Source, int Index)> layers, string parameter, Dictionary<string, string> fades )
		{
			foreach ( var (source, index) in layers )
				if ( source.SequenceName( index ) is { Length: > 0 } name ) fades[name] = parameter;
		}

		/// <param name="layer">Has its sequence (at byte 0), pose parameter (2), flags (4), and the four points of its ramp (8).</param>
		private string FindFadeParameter( AnimationSource source, ReadOnlySpan<byte> layer )
		{
			var flags = BinaryPrimitives.ReadInt32LittleEndian( layer[4..] );
			int parameter = BinaryPrimitives.ReadInt16LittleEndian( layer[2..] );
			return Rules.ReadsFadedLayers && (flags & LayerPose) != 0 && (uint)parameter < source.PoseParameters.Length
				&& ReadRamp( layer, flags ).IsFadeInOnly()
				? source.PoseParameters[parameter].Name
				: null;
		}

		/// <summary>
		/// Adds a column to a blend grid for the end of a layer's fade. Military Conflict: Vietnam's view models blend to halfway up by
		/// grid, and the rest of the way by layer.
		/// </summary>
		private SourceModelSequenceData.BlendAxis ExtendAxisByFade(
			AnimationSource source, int index, SourceModelSequenceData.BlendAxis axis )
		{
			var sequence = source.Sequences[index];
			for ( var i = 0; i < sequence.NumAutoLayers && i < 64; i++ )
			{
				var layer = source.SequenceData( index, sequence.AutoLayerIndex + i * 24L, 24 );
				var tail = BinaryPrimitives.ReadSingleLittleEndian( layer[16..] );
				if ( FindFadeParameter( source, layer ) != axis.Parameter
					|| tail <= axis.Positions[^1] || tail > axis.Max || axis.Positions[0] >= axis.Positions[^1] ) continue;
				return new()
				{
					Parameter = axis.Parameter,
					Min = axis.Min,
					Max = axis.Max,
					Loop = axis.Loop,
					Positions = [.. axis.Positions, tail]
				};
			}
			return axis;
		}

		/// <summary>1 for a layer that no parameter fades in.</summary>
		private float ComputeFadeInWeight( AnimationSource source, ReadOnlySpan<byte> layer, SourceModelSequenceData.LayerRamp ramp,
			Dictionary<string, float> parameters ) =>
			Rules.ReadsFadedLayers && (BinaryPrimitives.ReadInt32LittleEndian( layer[4..] ) & LayerPose) != 0 && ramp.IsFadeInOnly()
				? ramp.EvaluateFadeIn( ParameterValue( source, BinaryPrimitives.ReadInt16LittleEndian( layer[2..] ), parameters ) )
				: 1;

		/// <summary>The last clip of the stack is a cell of a blend grid. Its pose parameters hold for the clips under it too.</summary>
		private BakedClip BakeCellStack( string[] layers, BlendCell last, Dictionary<string, float> parameters, int frames )
		{
			var others = parameters.Where( p => !last.Parameters.ContainsKey( p.Key ) );
			parameters = new( last.Parameters.Concat( others ), StringComparer.OrdinalIgnoreCase );
			var stack = layers[..^1].Select( name => sequences[sequenceSlots[name]] ).ToArray();
			try { return Bake( last.Source, last.Index, frames, last.Cell, parameters, underlying: stack ); }
			finally { bakeFrames?.Clear(); }
		}

		/// <summary>
		/// Buffers to gather the hands' IK for a clip that is played under its additive layers, or default when that clip doesn't get it
		/// (<see cref="LayerRules.AppliesHandIkOnce"/>).
		/// </summary>
		/// <param name="omit">The additive layers that are left out of the clip, or null.</param>
		private HandIk CreateHandIk( HashSet<(AnimationSource, int)> omit ) =>
			Rules.AppliesHandIkOnce && omit is { Count: > 0 } && NewIkContext() is { } rules
				? new( rules, new PoseBuffers( bind.Length ) )
				: default;

		/// <summary>Gathers the IK rules of a sequence and all its layers at one moment, without posing anything.</summary>
		private void GatherHandIk( HandIk handIk, AnimationSource source, int index, float cycle, (int X, int Y)? cell,
			Dictionary<string, float> parameters )
		{
			if ( handIk.Rules is null ) return;
			foreach ( var rules in handIk.Rules ) rules.Clear();
			Accumulate( null, handIk.Buffers, source, index, cycle, 1, 0, cell, parameters, ik: handIk.Rules );
		}
	}
}
