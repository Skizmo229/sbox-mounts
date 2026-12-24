using System;
using System.Buffers.Binary;

namespace Source1;

// What the reading of models needs for Military Conflict: Vietnam: animation layers that a pose parameter fades in, the hands' hold on a
// weapon under such layers, and whether a model stops anything.
internal sealed partial class MdlFile
{
	/// <summary>How many materials each of the model's skins lists.</summary>
	internal int SkinReferenceCount => _header.NumSkinRef;

	/// <summary>Whether a model's $contents have any that stop people or bullets. Reads only the model's header.</summary>
	internal static bool StopsAnything( Stream stream )
	{
		// MASK_PLAYERSOLID and MASK_SHOT together.
		const int mask = 0x1 | 0x2 | 0x8 | 0x4000 | 0x10000 | 0x2000000 | 0x4000000 | 0x40000000;
		return PeekVersion( stream ) == 53 || (LumpReader<Header>.ReadSingleFromStream( stream ).Contents & mask) != 0;
	}

	/// <summary>How a mount's animations are layered, where that differs from Source's own.</summary>
	/// <param name="FadesLayers">
	/// Whether layers that a pose parameter fades in are read (<see cref="Source1.FadedLayers.IsFadedIn"/>).
	/// </param>
	/// <param name="TwoFramePoses">Whether an aiming pose of two frames counts as a still pose, which is its first frame.</param>
	/// <param name="PlainLayers">
	/// Whether the hands' IK hold goes to the clip under the additive layers. Otherwise each layer has the hold, and the holds add up.
	/// </param>
	internal readonly record struct LayerRules( bool FadesLayers, bool TwoFramePoses, bool PlainLayers );

	private sealed partial class AnimationImporter
	{
		/// <summary>How the mount's animations are layered.</summary>
		internal LayerRules Rules { get; init; }
		/// <summary>
		/// The sequence, grid cell and pose parameters behind each clip that was made from a cell of a blend grid, by the clip's name.
		/// </summary>
		private readonly Dictionary<string,
			(AnimationSource Source, int Index, (int X, int Y) Cell, Dictionary<string, float> Parameters)> blendCells =
			new( StringComparer.OrdinalIgnoreCase );

		/// <summary>Whether an animation is a single pose.</summary>
		private bool IsStillPose( StudioAnimDesc animation ) => animation.NumFrames == 1 || Rules.TwoFramePoses && animation.NumFrames == 2;

		/// <summary>
		/// Notes which of a sequence's additive layers a pose parameter fades in (<see cref="SourceModelSequenceData.LayerParameters"/>),
		/// and which ones it fades out by fading in a whole pose on top of them (<see cref="SourceModelSequenceData.CoveredLayers"/>).
		/// </summary>
		private void FindFades( AnimationSource source, int index, SourceModelSequenceData metadata )
		{
			if ( !Rules.FadesLayers ) return;
			var faded = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
			var covered = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
			CollectFades( source, index, 0, null, [], faded, covered );
			if ( faded.Count > 0 ) metadata.LayerParameters = faded;
			if ( covered.Count > 0 ) metadata.CoveredLayers = covered;
		}

		/// <summary>Goes through a sequence's layers, and through theirs, in the same order as DeltaLayers.</summary>
		/// <param name="source">The model file that has the sequence.</param>
		/// <param name="index">The sequence's number in that file.</param>
		/// <param name="depth">How many layers deep the sequence is.</param>
		/// <param name="parameter">The pose parameter that fades in the sequence itself, or null.</param>
		/// <param name="layers">The additive layers found so far.</param>
		/// <param name="faded">Receives the pose parameter that fades in a layer, by the layer's name.</param>
		/// <param name="covered">Receives the pose parameter that fades out a layer, by the layer's name.</param>
		private void CollectFades( AnimationSource source, int index, int depth, string parameter,
			List<(AnimationSource Source, int Index)> layers, Dictionary<string, string> faded, Dictionary<string, string> covered )
		{
			var sequence = source.Sequences[index];
			for ( var i = 0; i < sequence.NumAutoLayers && i < 64 && depth <= 8; i++ )
			{
				var entry = source.SequenceData( index, sequence.AutoLayerIndex + i * 24L, 24 );
				int layer = BinaryPrimitives.ReadInt16LittleEndian( entry );
				if ( (uint)layer >= source.Sequences.Length || Defined( source, layer ) is not { } child )
					continue;
				var fade = FadeParameter( source, entry ) ?? parameter;
				if ( (child.Source.Sequences[child.Index].Flags & SequenceDelta) == 0 )
				{
					// Layers build up in order, so a whole pose that is faded in replaces the additive layers before it.
					if ( fade is not null && depth == 0 ) NoteFade( layers, fade, covered );
					CollectFades( child.Source, child.Index, depth + 1, fade, layers, faded, covered );
				}
				else if ( !layers.Contains( child ) )
				{
					layers.Add( child );
					if ( fade is not null ) NoteFade( [child], fade, faded );
				}
			}
		}

		/// <summary>Notes the pose parameter of each of some layers, by the layer's name.</summary>
		private static void NoteFade( List<(AnimationSource Source, int Index)> layers, string parameter, Dictionary<string, string> fades )
		{
			foreach ( var (source, index) in layers )
				if ( source.SequenceName( index ) is { Length: > 0 } name ) fades[name] = parameter;
		}

		/// <summary>The pose parameter that fades a layer in, or null when none does.</summary>
		/// <param name="source">The model file that has the layer.</param>
		/// <param name="layer">
		/// The layer's 24 bytes in the file: sequence (at byte 0), pose parameter (2), flags (4), and its ramp's four points (8).
		/// </param>
		private string FadeParameter( AnimationSource source, ReadOnlySpan<byte> layer )
		{
			var flags = BinaryPrimitives.ReadInt32LittleEndian( layer[4..] );
			int parameter = BinaryPrimitives.ReadInt16LittleEndian( layer[2..] );
			return Rules.FadesLayers && (flags & LayerPose) != 0 && (uint)parameter < source.PoseParameters.Length
				&& ReadRamp( layer, flags ).IsFadedIn()
				? source.PoseParameters[parameter].Name
				: null;
		}

		/// <summary>
		/// Adds a column to a blend grid for the end of a layer's fade. A layer can go on fading in past the last column of the grid that
		/// it is played over: Military Conflict: Vietnam's viewmodels blend to halfway up by grid, and the rest of the way by layer.
		/// </summary>
		private SourceModelSequenceData.BlendAxis WithFade( AnimationSource source, int index, SourceModelSequenceData.BlendAxis axis )
		{
			var sequence = source.Sequences[index];
			for ( var i = 0; i < sequence.NumAutoLayers && i < 64; i++ )
			{
				var layer = source.SequenceData( index, sequence.AutoLayerIndex + i * 24L, 24 );
				var tail = BinaryPrimitives.ReadSingleLittleEndian( layer[16..] );
				if ( FadeParameter( source, layer ) != axis.Parameter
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

		/// <summary>How far a layer is faded in at some pose parameters, from 0 to 1. 1 for a layer that no parameter fades in.</summary>
		private float FadedIn( AnimationSource source, ReadOnlySpan<byte> layer, SourceModelSequenceData.LayerRamp ramp,
			Dictionary<string, float> parameters ) =>
			Rules.FadesLayers && (BinaryPrimitives.ReadInt32LittleEndian( layer[4..] ) & LayerPose) != 0 && ramp.IsFadedIn()
				? ramp.FadeIn( ParameterValue( source, BinaryPrimitives.ReadInt16LittleEndian( layer[2..] ), parameters ) )
				: 1;

		/// <summary>
		/// Bakes a stack of clips whose last one is a cell of a blend grid. The cell's pose parameters hold for the clips under it too.
		/// </summary>
		private BakedClip BakeCellStack( string[] layers,
			(AnimationSource Source, int Index, (int X, int Y) Cell, Dictionary<string, float> Parameters) last,
			Dictionary<string, float> parameters, int frames )
		{
			var others = parameters.Where( p => !last.Parameters.ContainsKey( p.Key ) );
			parameters = new( last.Parameters.Concat( others ), StringComparer.OrdinalIgnoreCase );
			var stack = layers[..^1].Select( name => sequences[sequenceSlots[name]] ).ToArray();
			try { return Bake( last.Source, last.Index, frames, last.Cell, parameters, underlying: stack ); }
			finally { bakeFrames?.Clear(); }
		}

		/// <summary>
		/// Room to gather the hands' IK hold for a clip that is played under its additive layers, or default when the clip doesn't get the
		/// hold (<see cref="LayerRules.PlainLayers"/>).
		/// </summary>
		/// <param name="omit">The additive layers that are left out of the clip, or null.</param>
		private (List<IkRule>[] Rules, PoseBuffers Buffers) PlainHolds( HashSet<(AnimationSource, int)> omit ) =>
			Rules.PlainLayers && omit is { Count: > 0 } && NewIkContext() is { } rules ? (rules, new PoseBuffers( bind.Length )) : default;

		/// <summary>Gathers the IK hold of a sequence and all its layers at one moment, without posing anything.</summary>
		private void GatherHolds( (List<IkRule>[] Rules, PoseBuffers Buffers) holds, AnimationSource source, int index, float cycle,
			(int X, int Y)? cell, Dictionary<string, float> parameters )
		{
			if ( holds.Rules is null ) return;
			foreach ( var rules in holds.Rules ) rules.Clear();
			Accumulate( null, holds.Buffers, source, index, cycle, 1, 0, cell, parameters, ik: holds.Rules );
		}
	}
}
