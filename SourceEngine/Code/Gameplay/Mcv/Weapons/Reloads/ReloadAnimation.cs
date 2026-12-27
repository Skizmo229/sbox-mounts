using System;
using System.IO;

namespace Source1.Mcv;

/// <summary>
/// One of the soldiers' reload clips, reduced to the gun, its moving parts and both hands. All but the gun itself is in the space of the
/// gun's main bone, so that it fits a gun in anybody's hands.
/// </summary>
internal sealed class ReloadAnimation
{
	const string BonePrefix = "ValveBiped.";
	const string ChestBone = $"{BonePrefix}Bip01_Spine4";
	/// <summary>The main bone of a gun.</summary>
	internal const string GunBone = $"{BonePrefix}weapon_bone";
	/// <summary>The bones of a gun's parts: the magazine, rocket or pump, then the cover or bolt, then the belt of a machine gun.</summary>
	internal static readonly string[] PartBones = [$"{BonePrefix}weapon_bone2", $"{BonePrefix}weapon_bone3", $"{BonePrefix}weapon_bone4"];
	/// <summary>Index of the cover or bolt in <see cref="PartBones"/>.</summary>
	internal const int CoverPart = 1;

	/// <summary>Transforms at one moment of the clip.</summary>
	/// <param name="Parts">In the order of <see cref="ReloadAnimation.PartBones"/>.</param>
	/// <param name="Gun">The gun's movement from where the soldier holds it without a reload, in the space it has there.</param>
	internal readonly record struct Pose( Transform[] Parts, Transform Left, Transform Right, Transform Gun );

	readonly Pose[] _frames;
	readonly float _frameRate;

	/// <summary>In seconds.</summary>
	internal float Duration => (_frames.Length - 1) / _frameRate;
	/// <summary>Seconds until nothing moves any more. Clips for single rounds end in a pose that is held until the next round.</summary>
	internal float MotionDuration { get; }
	/// <summary>Whether the right hand leaves its grip.</summary>
	internal bool FreesRightHand { get; }
	/// <summary>Seconds until the magazine or rocket is an inch from its place. Null if it never gets 10 inches away.</summary>
	internal float? MagazineOutTime { get; }
	internal bool HasVisibleMotion { get; }

	/// <param name="held">Where the soldier holds the gun without a reload, in the space of the chest.</param>
	internal ReloadAnimation( MdlFile mdl, MdlFile.ImportedAnimation clip, Transform held )
	{
		var frames = clip.ReadFrames().Frames;
		_frameRate = clip.FrameRate;
		var gun = FindBone( mdl, GunBone );
		var (left, right) = (FindBone( mdl, $"{BonePrefix}Bip01_L_Hand" ), FindBone( mdl, $"{BonePrefix}Bip01_R_Hand" ));
		var parts = PartBones.Select( part => FindBone( mdl, part ) ).ToArray();
		_frames = [.. frames.Select( frame =>
		{
			var place = ComputeModelTransform( mdl, frame, gun );
			Transform OnGun( int bone ) => place.ToLocal( ComputeModelTransform( mdl, frame, bone ) );
			return new Pose( [.. parts.Select( OnGun )], OnGun( left ), OnGun( right ), held.ToLocal( GunOnChest( mdl, frame ) ) );
		} )];

		var last = _frames.Length - 1;
		while ( last > 0 && MaxDistance( _frames[last - 1], _frames[^1] ) < 0.05f ) last--;
		MotionDuration = last / _frameRate;
		// In inches. Anything less is only a shake.
		const float minVisible = 1;
		FreesRightHand = _frames.Any( frame => Distance( frame.Right, _frames[0].Right ) > minVisible );
		HasVisibleMotion = _frames.Any( frame => MaxDistance( frame, _frames[0] ) > minVisible );
		const float minRemoved = 10;
		var firstOut = Array.FindIndex( _frames, frame => frame.Parts[0].Position.Length > minVisible );
		if ( firstOut >= 0 && _frames.Any( frame => frame.Parts[0].Position.Length > minRemoved ) ) MagazineOutTime = firstOut / _frameRate;
	}

	/// <summary>The gun's main bone in a frame of the soldier's, in the space of the chest.</summary>
	internal static Transform GunOnChest( MdlFile mdl, Transform[] frame ) =>
		ComputeModelTransform( mdl, frame, FindBone( mdl, ChestBone ) )
			.ToLocal( ComputeModelTransform( mdl, frame, FindBone( mdl, GunBone ) ) );

	static float Distance( Transform from, Transform to ) => from.Position.Distance( to.Position );

	/// <summary>Distance of the hand or part that moves the most between two poses.</summary>
	static float MaxDistance( Pose from, Pose to ) =>
		Math.Max( Math.Max( Distance( from.Left, to.Left ), Distance( from.Right, to.Right ) ),
			from.Parts.Zip( to.Parts, Distance ).Max() );

	internal static int FindBone( MdlFile mdl, string name )
	{
		for ( var bone = 0; bone < mdl.Bones.Length; bone++ )
			if ( mdl.GetBoneName( bone ).Equals( name, StringComparison.OrdinalIgnoreCase ) ) return bone;
		throw new InvalidDataException( $"The soldier has no bone {name}" );
	}

	/// <summary>A bone's transform in model space. A frame has each bone in the space of its parent.</summary>
	static Transform ComputeModelTransform( MdlFile mdl, Transform[] frame, int bone )
	{
		var place = frame[bone];
		while ( (bone = mdl.Bones[bone].Parent) >= 0 ) place = frame[bone].ToWorld( place );
		return place;
	}

	/// <summary>The pose at a time in seconds, blended between two frames.</summary>
	internal Pose Sample( float time )
	{
		var frame = (time * _frameRate).Clamp( 0, _frames.Length - 1 );
		var (from, to, fraction) = (_frames[(int)frame], _frames[Math.Min( (int)frame + 1, _frames.Length - 1 )], frame % 1);
		Transform Mix( Transform one, Transform other ) => Transform.Lerp( one, other, fraction, true );
		return new( [.. from.Parts.Zip( to.Parts, Mix )], Mix( from.Left, to.Left ), Mix( from.Right, to.Right ), Mix( from.Gun, to.Gun ) );
	}
}
