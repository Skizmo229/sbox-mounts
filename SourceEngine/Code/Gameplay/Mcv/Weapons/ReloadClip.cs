using System;
using System.Collections.Concurrent;
using System.IO;

namespace Source1.Mcv;

/// <summary>
/// How the parts of a gun and the left hand move while one of the game's soldiers reloads it. Every place is in the space of the gun's
/// main bone, so that it fits a gun in anybody's hands.
/// </summary>
internal sealed class ReloadClip
{
	/// <summary>A soldier's model. All of them have the same animations.</summary>
	const string Soldier = "models/player/soldier_us_head01.mdl";
	/// <summary>What the names of the bones start with.</summary>
	const string Prefix = "ValveBiped.";
	/// <summary>The main bone of a gun.</summary>
	internal const string Gun = $"{Prefix}weapon_bone";
	/// <summary>
	/// The bones of a gun's parts. The first one is the magazine or the rocket. The others are the cover and the belt of a machine gun.
	/// </summary>
	internal static readonly string[] Parts = [$"{Prefix}weapon_bone2", $"{Prefix}weapon_bone3", $"{Prefix}weapon_bone4"];
	/// <summary>The number of the cover among the parts.</summary>
	internal const int Cover = 1;

	/// <summary>The clips that were read or are being read, by the names of their holds.</summary>
	static readonly ConcurrentDictionary<string, Task<ReloadClip>> _known = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>Where each part is, by frame and by part.</summary>
	readonly Transform[][] _parts;
	/// <summary>Where the left hand is, by frame.</summary>
	readonly Transform[] _hand;

	/// <summary>The soldier's left hand at rest: its bone, and the first joints of its index, middle and little finger.</summary>
	internal (Transform Wrist, Transform Index, Transform Middle, Transform Last) RestHand { get; }

	/// <summary>
	/// The clip for a hold, or null while it is being read. It stays null for a hold without a clip in which a part of the gun moves, such
	/// as that of a revolver.
	/// </summary>
	/// <param name="mount">The game's mount.</param>
	/// <param name="hold">The anim_prefix in the script of the weapon.</param>
	internal static ReloadClip Of( SourceGameMount mount, string hold )
	{
		if ( !_known.TryGetValue( hold, out var reading ) ) _known[hold] = reading = Read( mount, hold );
		return reading.IsCompletedSuccessfully ? reading.Result : null;
	}

	static async Task<ReloadClip> Read( SourceGameMount mount, string hold )
	{
		try
		{
			var source = await mount.PrepareSourceModel( Soldier );
			await GameTask.WorkerThread();
			var clip = source.Animations?.Clips
				.FirstOrDefault( clip => clip.Name.Equals( $"{hold}_reload", StringComparison.OrdinalIgnoreCase ) );
			if ( clip is null ) return null;
			var reload = new ReloadClip( source.Source.Mdl, clip.ReadFrames().Frames );
			// Less than that is only a shake of the gun.
			const float least = 1;
			return reload._parts.Any( frame => frame.Any( part => part.Position.Length > least ) ) ? reload : null;
		}
		catch ( Exception e ) when ( MdlFile.IsDataError( e ) || e is IOException )
		{
			Log.Trace( $"{hold}: no reload clip: {e.Message}" );
			return null;
		}
	}

	ReloadClip( MdlFile mdl, Transform[][] frames )
	{
		var names = Enumerable.Range( 0, mdl.Bones.Length ).Select( mdl.GetBoneName ).ToArray();
		int Find( string name ) => Array.FindIndex( names, other => other.Equals( name, StringComparison.OrdinalIgnoreCase ) ) is >= 0 and var bone
			? bone : throw new InvalidDataException( $"The soldier has no bone {name}" );
		var parts = Parts.Select( Find ).ToArray();
		var (gun, hand) = (Find( Gun ), Find( $"{Prefix}Bip01_L_Hand" ));
		_parts = [.. frames.Select( frame => parts.Select( part => Place( frame, gun ).ToLocal( Place( frame, part ) ) ).ToArray() )];
		_hand = [.. frames.Select( frame => Place( frame, gun ).ToLocal( Place( frame, hand ) ) )];

		var rest = SourceModelBuilder.GetBoneTransforms( mdl, null );
		Transform Finger( int digit ) => rest[Find( $"{Prefix}Bip01_L_Finger{digit}" )];
		RestHand = (rest[hand], Finger( 1 ), Finger( 2 ), Finger( 4 ));

		// Where a bone is in the model. A frame has each bone in the space of its parent.
		Transform Place( Transform[] frame, int bone )
		{
			var place = frame[bone];
			while ( (bone = mdl.Bones[bone].Parent) >= 0 ) place = frame[bone].ToWorld( place );
			return place;
		}
	}

	/// <summary>Where a part of the gun is.</summary>
	/// <param name="part">The number of the part in <see cref="Parts"/>.</param>
	/// <param name="share">How much of the reload is done, from 0 to 1.</param>
	internal Transform Part( int part, float share )
	{
		var (from, to, between) = At( share );
		return Transform.Lerp( _parts[from][part], _parts[to][part], between, true );
	}

	/// <summary>Where the soldier's left hand is.</summary>
	/// <param name="share">How much of the reload is done, from 0 to 1.</param>
	internal Transform Hand( float share )
	{
		var (from, to, between) = At( share );
		return Transform.Lerp( _hand[from], _hand[to], between, true );
	}

	/// <summary>The two frames that a moment is between, and how far it is from the first one to the second.</summary>
	(int From, int To, float Between) At( float share )
	{
		var frame = share.Clamp( 0, 1 ) * (_hand.Length - 1);
		return ((int)frame, Math.Min( (int)frame + 1, _hand.Length - 1 ), frame % 1);
	}
}
