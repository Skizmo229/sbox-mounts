using System;
using System.Collections.Concurrent;

namespace Source1.Mcv;

/// <summary>
/// The belt of a machine gun on a vehicle, which goes into it a round at a time as it fires. The gun is one of those that the game has on tripods,
/// and this moves its rounds as its own firing clip does.
/// </summary>
[Title( "Vehicle Gun Belt" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleGunBelt : Component
{
	[Property] public string MountName { get; set; }
	/// <summary>The model that the gun is from.</summary>
	[Property] public string Gun { get; set; }
	/// <summary>The bones of that which the rounds hang from, and those that they hang from here.</summary>
	[Property] public List<string> Bones { get; set; } = [];
	[Property] public List<GameObject> Links { get; set; } = [];
	/// <summary>Where that model would be for its gun to be where this is, from the point that it goes up and down about.</summary>
	[Property] public Transform Place { get; set; }

	GunClip _clip;
	TimeSince _fired = 100;
	bool _isResting;

	internal void Fire() => _fired = 0;

	/// <summary>How far a shot throws the barrel up now, in degrees.</summary>
	internal float Jolt => _clip?.Jolt( _fired ) ?? 0;

	protected override void OnEnabled()
	{
		foreach ( var link in Links ) link.Flags |= GameObjectFlags.ProceduralBone;
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer || Sandbox.Mounting.Directory.Get( MountName ) is not SourceGameMount mount ) return;
		_clip ??= GunClip.Of( mount, Gun, [.. Bones] );
		if ( _clip is null ) return;
		var isResting = _fired > _clip.Duration;
		if ( isResting && _isResting ) return;
		_isResting = isResting;
		for ( var i = 0; i < Links.Count; i++ )
			if ( Links[i].IsValid() ) Links[i].LocalTransform = Moved( _clip.Move( i, _fired ) );
	}

	/// <summary>Something that moves in the gun's own file, as it moves here.</summary>
	Transform Moved( Transform move )
	{
		var turn = Place.Rotation * move.Rotation * Place.Rotation.Inverse;
		return new( Place.Position - turn * Place.Position + Place.Rotation * move.Position * Place.UniformScale, turn );
	}
}

/// <summary>What the rounds on the belt of one of the game's guns do in its firing clip, and its barrel.</summary>
internal sealed class GunClip
{
	static readonly ConcurrentDictionary<string, GunClip> _known = new( StringComparer.OrdinalIgnoreCase );

	readonly float _rate;
	/// <summary>How each has moved from where the model has it, in every frame and at last when it doesn't fire.</summary>
	readonly Transform[][] _frames;
	readonly float[] _jolts;

	internal float Duration => (_jolts.Length - 1) / _rate;

	/// <summary>Null for a gun without such a clip.</summary>
	internal static GunClip Of( SourceGameMount mount, string path, string[] belt )
	{
		if ( _known.TryGetValue( path, out var clip ) ) return clip;
		try
		{
			var source = mount.ReadSourceModel( path, animated: true );
			var (mdl, clips) = (source.Source.Mdl, source.Animations?.Clips ?? []);
			MdlFile.ImportedAnimation Clip( string name ) => clips.FirstOrDefault( other => other.Name.Equals( name, StringComparison.OrdinalIgnoreCase ) );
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
		var rest = SourceModelBuilder.GetBoneTransforms( mdl, null );
		var bones = belt.Select( name => Array.FindIndex( [.. Enumerable.Range( 0, mdl.Bones.Length )], i => mdl.GetBoneName( i ).Equals( name, StringComparison.OrdinalIgnoreCase ) ) ).ToArray();
		var barrel = mdl.Bones[bones[0]].Parent;
		var around = mdl.Bones[barrel].Parent is >= 0 and var holder ? rest[holder].Rotation : Rotation.Identity;
		var shots = fire.ReadFrames().Frames;
		_rate = fire.FrameRate;
		_frames = [.. shots.Append( idle.ReadFrames().Frames[0] ).Select( frame =>
		{
			// The barrel itself moves with the vehicle's own gun. Each round hangs from the one before.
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
			// The guns point along -y in their files.
			return MathF.Asin( (turn * new Vector3( 0, -1, 0 )).z.Clamp( -1, 1 ) ).RadianToDegree();
		} )];
	}

	internal Transform Move( int link, float time )
	{
		if ( time >= Duration ) return _frames[^1][link];
		var frame = time * _rate;
		return Transform.Lerp( _frames[(int)frame][link], _frames[(int)frame + 1][link], frame % 1, true );
	}

	internal float Jolt( float time )
	{
		if ( time >= Duration ) return 0;
		var frame = time * _rate;
		return MathX.Lerp( _jolts[(int)frame], _jolts[(int)frame + 1], frame % 1 );
	}
}
