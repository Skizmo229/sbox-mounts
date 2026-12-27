using System;
using System.Collections.Concurrent;
using System.IO;

namespace Source1.Mcv;

/// <summary>The soldiers' reload clips for one way of holding a gun, which the weapon scripts name in anim_prefix.</summary>
internal sealed class ReloadAnimationSet
{
	/// <summary>All soldiers' models have the same animations.</summary>
	const string SoldierModel = "models/player/soldier_us_head01.mdl";

	/// <summary>By hold. Also has the ones that are still being read.</summary>
	static readonly ConcurrentDictionary<string, Task<ReloadAnimationSet>> _cache = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>A soldier's hand in the model's rest pose: its bone, and the first joints of the index, middle and little finger.</summary>
	internal readonly record struct HandRestPose( Transform Wrist, Transform Index, Transform Middle, Transform Last );

	/// <summary>The clips for guns that are loaded one round at a time. Round repeats for each of them.</summary>
	internal sealed record PerRoundAnimations( ReloadAnimation Begin, ReloadAnimation Round, ReloadAnimation End );

	/// <summary>The clip that shows a whole reload, such as a change of the magazine, or null.</summary>
	internal ReloadAnimation FullReload { get; private init; }
	/// <summary>Null if the hold has none.</summary>
	internal PerRoundAnimations PerRoundReload { get; private init; }
	/// <summary>In place of End when the gun was empty, as a round has to go into the chamber. Null if the hold has none.</summary>
	internal ReloadAnimation PerRoundEndEmpty { get; private init; }
	internal HandRestPose Left { get; private init; }
	internal HandRestPose Right { get; private init; }

	/// <summary>Null while the clips are being read, or if the hold has none.</summary>
	/// <param name="hold">The anim_prefix in the script of the weapon.</param>
	internal static ReloadAnimationSet Get( SourceGameMount mount, string hold )
	{
		if ( !_cache.TryGetValue( hold, out var reading ) ) _cache[hold] = reading = Read( mount, hold );
		return reading.IsCompletedSuccessfully ? reading.Result : null;
	}

	static async Task<ReloadAnimationSet> Read( SourceGameMount mount, string hold )
	{
		try
		{
			var source = await mount.PrepareSourceModel( SoldierModel );
			await GameTask.WorkerThread();
			if ( source.Animations is not { } animations ) return null;
			var mdl = source.Source.Mdl;
			MdlFile.ImportedAnimation Find( string name ) => animations.Clips.FirstOrDefault( clip =>
				clip.Name.Equals( name, StringComparison.OrdinalIgnoreCase ) );
			var first = Find( $"{hold}_reload" ) ?? Find( $"{hold}_reload_loopstart" ) ?? Find( $"{hold}_reloadl_loopstart" );
			if ( first is null ) return null;

			// Every reload begins with the gun as it is held otherwise.
			var held = ReloadAnimation.GunOnChest( mdl, first.ReadFrames().Frames[0] );
			ReloadAnimation MakeAnimation( string name ) => Find( $"{hold}_{name}" ) is { } clip
				&& new ReloadAnimation( mdl, clip, held ) is { HasVisibleMotion: true } visible ? visible : null;
			// Some holds have an l after "reload" in the names of these clips.
			ReloadAnimation MakePerRoundAnimation( string name ) => MakeAnimation( $"reload_{name}" ) ?? MakeAnimation( $"reloadl_{name}" );
			var rest = SourceModelBuilder.GetBoneTransforms( mdl, null );
			HandRestPose Hand( char side )
			{
				Transform Finger( int digit ) => rest[ReloadAnimation.FindBone( mdl, $"ValveBiped.Bip01_{side}_Finger{digit}" )];
				return new( rest[ReloadAnimation.FindBone( mdl, $"ValveBiped.Bip01_{side}_Hand" )], Finger( 1 ), Finger( 2 ), Finger( 4 ) );
			}
			return new()
			{
				FullReload = MakeAnimation( "reload" ),
				PerRoundReload = MakePerRoundAnimation( "loopstart" ) is { } begin && MakePerRoundAnimation( "loop" ) is { } round
					&& MakePerRoundAnimation( "loopend" ) is { } end ? new( begin, round, end ) : null,
				PerRoundEndEmpty = MakePerRoundAnimation( "loopend_pump" ),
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
