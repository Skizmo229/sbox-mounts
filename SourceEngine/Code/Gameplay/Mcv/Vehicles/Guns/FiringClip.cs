using System;
using System.Collections.Concurrent;

namespace Source1.Mcv;

/// <summary>
/// How the belt and the barrel of one of the game's machine guns move with a shot, read from the "fire" clip of the gun's model.
/// </summary>
internal sealed class FiringClip
{
	/// <summary>By the path of the model. Null for a gun without such a clip.</summary>
	static readonly ConcurrentDictionary<string, FiringClip> _cache = new( StringComparer.OrdinalIgnoreCase );

	readonly float _frameRate;
	/// <summary>
	/// How far each round is from where the model has it, by frame and round. One more frame at the end is the "idle" clip's first, for a
	/// gun at rest.
	/// </summary>
	readonly Transform[][] _linkOffsets;
	/// <summary>Degrees that the barrel is thrown up, by frame.</summary>
	readonly float[] _muzzleRise;

	/// <summary>Seconds.</summary>
	internal float Duration => (_muzzleRise.Length - 1) / _frameRate;

	/// <summary>Reads the clip of a gun, or finds it in the cache.</summary>
	/// <param name="belt">Names of the bones that the rounds hang from, starting at the gun.</param>
	/// <returns>Null for a gun without such a clip.</returns>
	internal static FiringClip Load( SourceGameMount mount, string path, string[] belt )
	{
		if ( _cache.TryGetValue( path, out var clip ) ) return clip;
		try
		{
			var source = mount.ReadSourceModel( path, animated: true );
			var (mdl, clips) = (source.Source.Mdl, source.Animations?.Clips ?? []);
			MdlFile.ImportedAnimation FindClip( string name ) =>
				clips.FirstOrDefault( other => other.Name.Equals( name, StringComparison.OrdinalIgnoreCase ) );
			if ( FindClip( "fire" ) is { } fire && FindClip( "idle" ) is { } idle ) clip = new( mdl, fire, idle, belt );
		}
		catch ( Exception e ) when ( MdlFile.IsDataError( e ) || e is IOException )
		{
			Log.Trace( $"{path}: no firing clip: {e.Message}" );
		}
		return _cache[path] = clip;
	}

	FiringClip( MdlFile mdl, MdlFile.ImportedAnimation fire, MdlFile.ImportedAnimation idle, string[] belt )
	{
		// Everything here is in the space of the model file.
		var rest = SourceModelBuilder.GetBoneTransforms( mdl, null );
		int Find( string name ) => Array.FindIndex(
			[.. Enumerable.Range( 0, mdl.Bones.Length )],
			i => mdl.GetBoneName( i ).Equals( name, StringComparison.OrdinalIgnoreCase ) );
		var bones = belt.Select( Find ).ToArray();
		var barrel = mdl.Bones[bones[0]].Parent;
		var around = mdl.Bones[barrel].Parent is >= 0 and var holder ? rest[holder].Rotation : Rotation.Identity;
		var shots = fire.ReadFrames().Frames;
		_frameRate = fire.FrameRate;
		_linkOffsets = [.. shots.Append( idle.ReadFrames().Frames[0] ).Select( frame =>
		{
			// The barrel's own movement is left out, as the vehicle moves it. Each round hangs from the one before it.
			var at = rest[barrel];
			return bones.Select( bone =>
			{
				at = at.ToWorld( frame[bone] );
				var turn = at.Rotation * rest[bone].Rotation.Inverse;
				return new Transform( at.Position - turn * rest[bone].Position, turn );
			} ).ToArray();
		} )];
		_muzzleRise = [.. shots.Select( frame =>
		{
			var turn = around * frame[barrel].Rotation * (around * shots[0][barrel].Rotation).Inverse;
			// In the model files, the guns point along -y.
			return MathF.Asin( (turn * new Vector3( 0, -1, 0 )).z.Clamp( -1, 1 ) ).RadianToDegree();
		} )];
	}

	/// <summary>How far a round has moved, some seconds after a shot.</summary>
	internal Transform GetLinkOffset( int link, float time )
	{
		if ( time >= Duration ) return _linkOffsets[^1][link];
		var frame = time * _frameRate;
		return Transform.Lerp( _linkOffsets[(int)frame][link], _linkOffsets[(int)frame + 1][link], frame % 1, true );
	}

	/// <summary>Degrees that the barrel is thrown up, some seconds after a shot.</summary>
	internal float GetMuzzleRise( float time )
	{
		if ( time >= Duration ) return 0;
		var frame = time * _frameRate;
		return MathX.Lerp( _muzzleRise[(int)frame], _muzzleRise[(int)frame + 1], frame % 1 );
	}
}
