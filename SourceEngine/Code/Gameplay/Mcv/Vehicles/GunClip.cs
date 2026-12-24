using System;
using System.Collections.Concurrent;

namespace Source1.Mcv;

/// <summary>What the rounds on the belt of one of the game's guns do in the gun's firing clip, and what its barrel does.</summary>
internal sealed class GunClip
{
	/// <summary>The clips that were read, by the paths of their models. A gun without such a clip has null.</summary>
	static readonly ConcurrentDictionary<string, GunClip> _known = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>Frames of the clip per second.</summary>
	readonly float _rate;
	/// <summary>
	/// How far each round has moved from where the model has it, by frame and by round. The last frame is for a gun that doesn't fire.
	/// </summary>
	readonly Transform[][] _frames;
	/// <summary>How far the barrel is thrown up in every frame, in degrees.</summary>
	readonly float[] _jolts;

	/// <summary>Length of the clip in seconds.</summary>
	internal float Duration => (_jolts.Length - 1) / _rate;

	/// <summary>Reads the clip of a gun.</summary>
	/// <param name="mount">The game's mount.</param>
	/// <param name="path">Path of the gun's model in the game.</param>
	/// <param name="belt">Names of the bones that the rounds hang from, starting at the gun.</param>
	/// <returns>Null for a gun without such a clip.</returns>
	internal static GunClip Of( SourceGameMount mount, string path, string[] belt )
	{
		if ( _known.TryGetValue( path, out var clip ) ) return clip;
		try
		{
			var source = mount.ReadSourceModel( path, animated: true );
			var (mdl, clips) = (source.Source.Mdl, source.Animations?.Clips ?? []);
			MdlFile.ImportedAnimation Clip( string name ) =>
				clips.FirstOrDefault( other => other.Name.Equals( name, StringComparison.OrdinalIgnoreCase ) );
			if ( Clip( "fire" ) is { } fire && Clip( "idle" ) is { } idle ) clip = new( mdl, fire, idle, belt );
		}
		catch ( Exception e ) when ( MdlFile.IsDataError( e ) || e is IOException )
		{
			Log.Trace( $"{path}: no firing clip: {e.Message}" );
		}
		return _known[path] = clip;
	}

	GunClip( MdlFile mdl, MdlFile.ImportedAnimation fire, MdlFile.ImportedAnimation idle, string[] belt )
	{
		// Everything is worked out in the space of the gun's file.
		var rest = SourceModelBuilder.GetBoneTransforms( mdl, null );
		int Find( string name ) => Array.FindIndex(
			[.. Enumerable.Range( 0, mdl.Bones.Length )],
			i => mdl.GetBoneName( i ).Equals( name, StringComparison.OrdinalIgnoreCase ) );
		var bones = belt.Select( Find ).ToArray();
		var barrel = mdl.Bones[bones[0]].Parent;
		var around = mdl.Bones[barrel].Parent is >= 0 and var holder ? rest[holder].Rotation : Rotation.Identity;
		var shots = fire.ReadFrames().Frames;
		_rate = fire.FrameRate;
		_frames = [.. shots.Append( idle.ReadFrames().Frames[0] ).Select( frame =>
		{
			// The barrel itself moves with the vehicle's own gun. Each round hangs from the one before it.
			var at = rest[barrel];
			return bones.Select( bone =>
			{
				at = at.ToWorld( frame[bone] );
				var turn = at.Rotation * rest[bone].Rotation.Inverse;
				return new Transform( at.Position - turn * rest[bone].Position, turn );
			} ).ToArray();
		} )];
		_jolts = [.. shots.Select( frame =>
		{
			var turn = around * frame[barrel].Rotation * (around * shots[0][barrel].Rotation).Inverse;
			// In their files, the guns point along -y.
			return MathF.Asin( (turn * new Vector3( 0, -1, 0 )).z.Clamp( -1, 1 ) ).RadianToDegree();
		} )];
	}

	/// <summary>How far a round has moved, that many seconds after a shot.</summary>
	internal Transform Move( int link, float time )
	{
		if ( time >= Duration ) return _frames[^1][link];
		var frame = time * _rate;
		return Transform.Lerp( _frames[(int)frame][link], _frames[(int)frame + 1][link], frame % 1, true );
	}

	/// <summary>How far the barrel is thrown up, that many seconds after a shot, in degrees.</summary>
	internal float Jolt( float time )
	{
		if ( time >= Duration ) return 0;
		var frame = time * _rate;
		return MathX.Lerp( _jolts[(int)frame], _jolts[(int)frame + 1], frame % 1 );
	}
}
