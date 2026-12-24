using System;
using System.Buffers.Binary;

namespace Source1;

internal sealed partial class MdlFile
{
	internal int SkinReferenceCount => _header.NumSkinRef;

	/// <summary>Whether a model's $contents are any that stop people or bullets, without reading the rest of it.</summary>
	internal static bool StopsAnything( Stream stream )
	{
		// MASK_PLAYERSOLID and MASK_SHOT together.
		const int mask = 0x1 | 0x2 | 0x8 | 0x4000 | 0x10000 | 0x2000000 | 0x4000000 | 0x40000000;
		return PeekVersion( stream ) == 53 || (LumpReader<Header>.ReadSingleFromStream( stream ).Contents & mask) != 0;
	}

	/// <summary>How a mount's animations are layered where that differs from Source's own.</summary>
	/// <param name="FadesLayers">Reads the layers that a pose parameter fades in (<see cref="Source1.FadedLayers.IsFadedIn"/>).</param>
	/// <param name="TwoFramePoses">Takes an aiming pose stored as two frames for a still one, and its first frame for the pose.</param>
	/// <param name="PlainLayers">Gives the clip under its additive layers the hands' IK hold rather than each of the layers, whose holds would add up.</param>
	internal readonly record struct LayerRules( bool FadesLayers, bool TwoFramePoses, bool PlainLayers );

	private sealed partial class AnimationImporter
	{
		internal LayerRules Rules { get; init; }
		private readonly Dictionary<string, (AnimationSource Source, int Index, (int X, int Y) Cell, Dictionary<string, float> Parameters)> blendCells = new( StringComparer.OrdinalIgnoreCase );

		private bool IsStillPose( StudioAnimDesc animation ) => animation.NumFrames == 1 || Rules.TwoFramePoses && animation.NumFrames == 2;

		/// <summary>Notes which of a sequence's additive layers a pose parameter fades in, and which it covers with a whole pose.</summary>
		private void FindFades( AnimationSource source, int index, SourceModelSequenceData metadata )
		{
			if ( !Rules.FadesLayers ) return;
			var faded = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
			var covered = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
			FindFades( source, index, 0, null, [], faded, covered );
			if ( faded.Count > 0 ) metadata.LayerParameters = faded;
			if ( covered.Count > 0 ) metadata.CoveredLayers = covered;
		}

		// Goes through the layers in the order of DeltaLayers.
		private void FindFades( AnimationSource source, int index, int depth, string parameter, List<(AnimationSource Source, int Index)> layers,
			Dictionary<string, string> faded, Dictionary<string, string> covered )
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
					// Layers build up in order, so a whole pose faded in here replaces the ones before it.
					if ( fade is not null && depth == 0 )
						foreach ( var before in layers )
							if ( before.Source.SequenceName( before.Index ) is { Length: > 0 } name ) covered[name] = fade;
					FindFades( child.Source, child.Index, depth + 1, fade, layers, faded, covered );
				}
				else if ( !layers.Contains( child ) )
				{
					layers.Add( child );
					if ( fade is not null && child.Source.SequenceName( child.Index ) is { Length: > 0 } name ) faded[name] = fade;
				}
			}
		}

		// The pose parameter that fades a layer in, when one does.
		private string FadeParameter( AnimationSource source, ReadOnlySpan<byte> layer )
		{
			var flags = BinaryPrimitives.ReadInt32LittleEndian( layer[4..] );
			int parameter = BinaryPrimitives.ReadInt16LittleEndian( layer[2..] );
			return Rules.FadesLayers && (flags & LayerPose) != 0 && (uint)parameter < source.PoseParameters.Length && ReadRamp( layer, flags ).IsFadedIn()
				? source.PoseParameters[parameter].Name : null;
		}

		// A layer can go on fading in past the last column of the grid it is played over: Military Conflict: Vietnam's viewmodels blend to
		// halfway up by grid and the rest of the way by layer. The grid then needs a column for the end of the fade.
		private SourceModelSequenceData.BlendAxis WithFade( AnimationSource source, int index, SourceModelSequenceData.BlendAxis axis )
		{
			var sequence = source.Sequences[index];
			for ( var i = 0; i < sequence.NumAutoLayers && i < 64; i++ )
			{
				var layer = source.SequenceData( index, sequence.AutoLayerIndex + i * 24L, 24 );
				var tail = BinaryPrimitives.ReadSingleLittleEndian( layer[16..] );
				if ( FadeParameter( source, layer ) != axis.Parameter || tail <= axis.Positions[^1] || tail > axis.Max || axis.Positions[0] >= axis.Positions[^1] ) continue;
				return new() { Parameter = axis.Parameter, Min = axis.Min, Max = axis.Max, Loop = axis.Loop, Positions = [.. axis.Positions, tail] };
			}
			return axis;
		}

		/// <summary>The share of itself that a layer has at a pose, which is all of it for one that nothing fades in.</summary>
		private float FadedIn( AnimationSource source, ReadOnlySpan<byte> layer, SourceModelSequenceData.LayerRamp ramp, Dictionary<string, float> parameters ) =>
			Rules.FadesLayers && (BinaryPrimitives.ReadInt32LittleEndian( layer[4..] ) & LayerPose) != 0 && ramp.IsFadedIn()
				? ramp.FadeIn( ParameterValue( source, BinaryPrimitives.ReadInt16LittleEndian( layer[2..] ), parameters ) ) : 1;

		/// <summary>Bakes a stack whose last layer is one cell of a blend grid: its pose parameters hold for what is under it too.</summary>
		private BakedClip BakeCellStack( string[] layers, (AnimationSource Source, int Index, (int X, int Y) Cell, Dictionary<string, float> Parameters) last,
			Dictionary<string, float> parameters, int frames )
		{
			parameters = new( last.Parameters.Concat( parameters.Where( p => !last.Parameters.ContainsKey( p.Key ) ) ), StringComparer.OrdinalIgnoreCase );
			var stack = layers[..^1].Select( name => sequences[sequenceSlots[name]] ).ToArray();
			try { return Bake( last.Source, last.Index, frames, last.Cell, parameters, underlying: stack ); }
			finally { bakeFrames?.Clear(); }
		}

		/// <summary>Room for the IK hold of a clip that is played under its additive layers, for a mount with <see cref="LayerRules.PlainLayers"/>.</summary>
		private (List<IkRule>[] Rules, PoseBuffers Buffers) PlainHolds( HashSet<(AnimationSource, int)> omit ) =>
			Rules.PlainLayers && omit is { Count: > 0 } && NewIkContext() is { } rules ? (rules, new PoseBuffers( bind.Length )) : default;

		private void GatherHolds( (List<IkRule>[] Rules, PoseBuffers Buffers) holds, AnimationSource source, int index, float cycle, (int X, int Y)? cell, Dictionary<string, float> parameters )
		{
			if ( holds.Rules is null ) return;
			foreach ( var rules in holds.Rules ) rules.Clear();
			Accumulate( null, holds.Buffers, source, index, cycle, 1, 0, cell, parameters, ik: holds.Rules );
		}
	}
}
