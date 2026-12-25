using System;
using System.Collections.Concurrent;
using System.IO;

namespace Source1.Mcv;

/// <summary>All the clips with which the game's soldiers reload guns that are held in one way.</summary>
internal sealed class ReloadClips
{
	/// <summary>A soldier's model. All of them have the same animations.</summary>
	const string Soldier = "models/player/soldier_us_head01.mdl";

	/// <summary>The clips that were read or are being read, by the names of their holds.</summary>
	static readonly ConcurrentDictionary<string, Task<ReloadClips>> _known = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>One of the soldier's hands at rest: its bone, and the first joints of its index, middle and little finger.</summary>
	internal readonly record struct RestHand( Transform Wrist, Transform Index, Transform Middle, Transform Last );

	/// <summary>The clip that changes a whole magazine, or null.</summary>
	internal ReloadClip Whole { get; private init; }
	/// <summary>The clips for guns that are loaded one round at a time: what comes first, one round, and what comes last. Or null.</summary>
	internal (ReloadClip Begin, ReloadClip Round, ReloadClip End)? Rounds { get; private init; }
	/// <summary>What comes last when the gun was empty, so that a round has to go into the chamber.</summary>
	internal ReloadClip EndEmpty { get; private init; }
	internal RestHand Left { get; private init; }
	internal RestHand Right { get; private init; }

	/// <summary>The clips for a hold, or null while they are being read or if there are none.</summary>
	/// <param name="mount">The game's mount.</param>
	/// <param name="hold">The anim_prefix in the script of the weapon.</param>
	internal static ReloadClips Of( SourceGameMount mount, string hold )
	{
		if ( !_known.TryGetValue( hold, out var reading ) ) _known[hold] = reading = Read( mount, hold );
		return reading.IsCompletedSuccessfully ? reading.Result : null;
	}

	static async Task<ReloadClips> Read( SourceGameMount mount, string hold )
	{
		try
		{
			var source = await mount.PrepareSourceModel( Soldier );
			await GameTask.WorkerThread();
			if ( source.Animations is not { } animations ) return null;
			var mdl = source.Source.Mdl;
			MdlFile.ImportedAnimation Find( string name ) => animations.Clips.FirstOrDefault( clip =>
				clip.Name.Equals( name, StringComparison.OrdinalIgnoreCase ) );
			var first = Find( $"{hold}_reload" ) ?? Find( $"{hold}_reload_loopstart" ) ?? Find( $"{hold}_reloadl_loopstart" );
			if ( first is null ) return null;

			// Every reload begins with the gun as it is held otherwise.
			var held = ReloadClip.GunOnChest( mdl, first.ReadFrames().Frames[0] );
			ReloadClip Clip( string name ) => Find( $"{hold}_{name}" ) is { } clip && new ReloadClip( mdl, clip, held ) is { IsSeen: true } seen
				? seen : null;
			// Some holds have the names of these clips with one letter more.
			ReloadClip Part( string name ) => Clip( $"reload_{name}" ) ?? Clip( $"reloadl_{name}" );
			var rest = SourceModelBuilder.GetBoneTransforms( mdl, null );
			RestHand Hand( char side )
			{
				Transform Finger( int digit ) => rest[ReloadClip.Bone( mdl, $"ValveBiped.Bip01_{side}_Finger{digit}" )];
				return new( rest[ReloadClip.Bone( mdl, $"ValveBiped.Bip01_{side}_Hand" )], Finger( 1 ), Finger( 2 ), Finger( 4 ) );
			}
			return new()
			{
				Whole = Clip( "reload" ),
				Rounds = Part( "loopstart" ) is { } begin && Part( "loop" ) is { } round && Part( "loopend" ) is { } end
					? (begin, round, end) : null,
				EndEmpty = Part( "loopend_pump" ),
				Left = Hand( 'L' ),
				Right = Hand( 'R' )
			};
		}
		catch ( Exception e ) when ( MdlFile.IsDataError( e ) || e is IOException )
		{
			Log.Trace( $"{hold}: no reload clips: {e.Message}" );
			return null;
		}
	}
}
