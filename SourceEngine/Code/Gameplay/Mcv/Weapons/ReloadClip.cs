using System;
using System.IO;

namespace Source1.Mcv;

/// <summary>
/// One of the soldiers' reload clips: how the gun, its parts and both hands move. Every place but the gun's own is in the space of the
/// gun's main bone, so that it fits a gun in anybody's hands.
/// </summary>
internal sealed class ReloadClip
{
	/// <summary>What the names of the bones start with.</summary>
	const string Prefix = "ValveBiped.";
	/// <summary>The main bone of a gun.</summary>
	internal const string Gun = $"{Prefix}weapon_bone";
	/// <summary>
	/// The bones of a gun's parts. The first one is the magazine, the rocket or the pump. The others are the cover or the bolt, and the belt
	/// of a machine gun.
	/// </summary>
	internal static readonly string[] Parts = [$"{Prefix}weapon_bone2", $"{Prefix}weapon_bone3", $"{Prefix}weapon_bone4"];
	/// <summary>The number of the cover or the bolt among the parts.</summary>
	internal const int Cover = 1;

	/// <summary>Where everything is at one moment.</summary>
	/// <param name="Parts">The parts of the gun, in the order of <see cref="ReloadClip.Parts"/>.</param>
	/// <param name="Left">The left hand.</param>
	/// <param name="Right">The right hand.</param>
	/// <param name="Gun">The gun, from where the soldier has it when no reload plays, in the space it has there.</param>
	internal readonly record struct Moment( Transform[] Parts, Transform Left, Transform Right, Transform Gun );

	readonly Moment[] _frames;
	readonly float _frameRate;

	/// <summary>How many seconds the clip has.</summary>
	internal float Duration => (_frames.Length - 1) / _frameRate;
	/// <summary>
	/// Seconds until nothing moves any more. The clips for single rounds end in a pose that is held until the next round.
	/// </summary>
	internal float Motion { get; }
	/// <summary>True if the right hand leaves its grip.</summary>
	internal bool FreesRightHand { get; }
	/// <summary>
	/// The moment at which the magazine or the rocket first moves far from its place in the gun, or null if it never does.
	/// </summary>
	internal float? PartLeaves { get; }
	/// <summary>True if anything moves enough to be seen.</summary>
	internal bool IsSeen { get; }

	/// <param name="mdl">The soldier's model.</param>
	/// <param name="clip">The clip in that model.</param>
	/// <param name="held">Where the soldier has the gun when no reload plays, in the space of the chest.</param>
	internal ReloadClip( MdlFile mdl, MdlFile.ImportedAnimation clip, Transform held )
	{
		var frames = clip.ReadFrames().Frames;
		_frameRate = clip.FrameRate;
		var (gun, chest) = (Bone( mdl, Gun ), Bone( mdl, Chest ));
		var (left, right) = (Bone( mdl, $"{Prefix}Bip01_L_Hand" ), Bone( mdl, $"{Prefix}Bip01_R_Hand" ));
		var parts = Parts.Select( part => Bone( mdl, part ) ).ToArray();
		_frames = [.. frames.Select( frame =>
		{
			var place = Place( mdl, frame, gun );
			Transform OnGun( int bone ) => place.ToLocal( Place( mdl, frame, bone ) );
			return new Moment( [.. parts.Select( OnGun )], OnGun( left ), OnGun( right ), held.ToLocal( GunOnChest( mdl, frame ) ) );
		} )];

		var last = _frames.Length - 1;
		while ( last > 0 && Change( _frames[last - 1], _frames[^1] ) < 0.05f ) last--;
		Motion = last / _frameRate;
		// Less than that is only a shake.
		const float least = 1;
		FreesRightHand = _frames.Any( frame => Travel( frame.Right, _frames[0].Right ) > least );
		IsSeen = _frames.Any( frame => Change( frame, _frames[0] ) > least );
		const float far = 10;
		var away = Array.FindIndex( _frames, frame => frame.Parts[0].Position.Length > least );
		if ( away >= 0 && _frames.Any( frame => frame.Parts[0].Position.Length > far ) ) PartLeaves = away / _frameRate;
	}

	/// <summary>The bone of the chest, from which the soldier's gun is measured.</summary>
	const string Chest = $"{Prefix}Bip01_Spine4";

	/// <summary>Where the gun is in a frame of the soldier's, in the space of the chest.</summary>
	internal static Transform GunOnChest( MdlFile mdl, Transform[] frame ) =>
		Place( mdl, frame, Bone( mdl, Chest ) ).ToLocal( Place( mdl, frame, Bone( mdl, Gun ) ) );

	static float Travel( Transform from, Transform to ) => from.Position.Distance( to.Position );

	/// <summary>How far the hand or the part that moves the most is from its other place.</summary>
	static float Change( Moment from, Moment to ) => Math.Max( Math.Max( Travel( from.Left, to.Left ), Travel( from.Right, to.Right ) ),
		from.Parts.Zip( to.Parts, Travel ).Max() );

	/// <summary>The number of a bone in the soldier's model.</summary>
	internal static int Bone( MdlFile mdl, string name )
	{
		for ( var bone = 0; bone < mdl.Bones.Length; bone++ )
			if ( mdl.GetBoneName( bone ).Equals( name, StringComparison.OrdinalIgnoreCase ) ) return bone;
		throw new InvalidDataException( $"The soldier has no bone {name}" );
	}

	/// <summary>Where a bone is in the model. A frame has each bone in the space of its parent.</summary>
	static Transform Place( MdlFile mdl, Transform[] frame, int bone )
	{
		var place = frame[bone];
		while ( (bone = mdl.Bones[bone].Parent) >= 0 ) place = frame[bone].ToWorld( place );
		return place;
	}

	/// <summary>Where everything is some seconds into the clip.</summary>
	internal Moment At( float time )
	{
		var frame = (time * _frameRate).Clamp( 0, _frames.Length - 1 );
		var (from, to, between) = (_frames[(int)frame], _frames[Math.Min( (int)frame + 1, _frames.Length - 1 )], frame % 1);
		Transform Mix( Transform one, Transform other ) => Transform.Lerp( one, other, between, true );
		return new( [.. from.Parts.Zip( to.Parts, Mix )], Mix( from.Left, to.Left ), Mix( from.Right, to.Right ), Mix( from.Gun, to.Gun ) );
	}
}
