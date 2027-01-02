using System;

namespace Source1.Mcv;

/// <summary>One reload in progress. It moves the gun's parts and the player's hands like a soldier's clip.</summary>
internal sealed class ThirdPersonReload
{
	/// <summary>
	/// Seconds until the parts begin to move. The player's IK takes a little longer than that to bring the hand to its target, and the
	/// magazine must not leave without it.
	/// </summary>
	const float HandReachTime = 0.3f;

	/// <summary>A bone of the gun that moves.</summary>
	/// <param name="Rest">In the space of the model.</param>
	/// <param name="Part">Index in <see cref="ReloadAnimation.PartBones"/>.</param>
	readonly record struct MovingBone( int Bone, Transform Rest, int Part );

	readonly WeaponWorldModel _worldModel;
	readonly Weapon _weapon;
	readonly SkinnedModelRenderer _body;
	readonly ReloadAnimationSet _animations;
	/// <summary>The gun's main bone in the space of its model.</summary>
	readonly Transform _gunBone;
	readonly MovingBone[] _movingBones;
	readonly ReloadHand _leftHand;
	/// <summary>Null while the left hand changes a magazine alone and the player's own animation keeps the right one on the gun.</summary>
	readonly ReloadHand _rightHand;
	/// <summary>The gun while it doesn't hang from the right hand, or null.</summary>
	readonly ChestAnchoredGun _anchoredGun;
	/// <summary>Whether the right hand leaves the gun.</summary>
	readonly bool _freesRightHand;
	/// <summary>The last clip for a gun that is loaded round by round. Null for a reload in one clip.</summary>
	readonly ReloadAnimation _endAnimation;

	/// <summary>The clip that plays, or null once the reload is over.</summary>
	ReloadAnimation _animation;
	TimeSince _sinceStart;
	float _startDelay, _playbackRate;
	int _loadedRounds;

	SkinnedModelRenderer Renderer => _worldModel.Renderer;
	/// <summary>Seconds into the clip.</summary>
	float AnimationTime => Math.Max( 0, _sinceStart - _startDelay ) * _playbackRate;

	/// <summary>Null unless there is a reload to show. Has the clips read for a gun that is only held, so that they are ready.</summary>
	internal static ThirdPersonReload TryStart( WeaponWorldModel model )
	{
		// In grenade mode the magazine isn't what is reloaded. A pair of guns plays the reload with the whole body.
		if ( model.Weapon is not Weapon { UsesAlternateModeClips: false } weapon || weapon is Firearm { IsPair: true } ) return null;
		if ( weapon.Setup.Data is not WeaponScriptData { PlayerAnimationExtension: { Length: > 0 } prefix } script ) return null;
		var hold = HumanWeaponPose.FindHold( script ) ?? prefix;
		if ( model.Renderer is not { IsValid: true, Model: { IsError: false } } renderer ) return null;
		if ( renderer.BoneMergeTarget.IsValid() ) return null;
		var body = model.GameObject.Parent?.Components.GetInAncestors<SkinnedModelRenderer>();
		if ( !body.IsValid() || Sandbox.Mounting.Directory.Get( McvMount.Ident ) is not SourceGameMount mount ) return null;
		if ( ReloadAnimationSet.Get( mount, hold ) is not { } clips || !weapon.IsReloading ) return null;
		var hasClip = weapon.IncrementalReloading ? clips.PerRoundReload is not null : clips.FullReload is not null;
		return hasClip ? new( model, weapon, body, clips ) : null;
	}

	ThirdPersonReload( WeaponWorldModel model, Weapon weapon, SkinnedModelRenderer body, ReloadAnimationSet clips )
	{
		(_worldModel, _weapon, _body, _animations) = (model, weapon, body, clips);
		var bones = Renderer.Model.Bones;
		_gunBone = bones.GetBone( ReloadAnimation.GunBone )?.LocalTransform ?? Transform.Zero;
		_movingBones =
		[
			.. bones.AllBones.Select( bone => new MovingBone( bone.Index, bone.LocalTransform, FindPart( bone ) ) )
				.Where( bone => bone.Part >= 0 )
		];
		_loadedRounds = weapon.Clip1;
		_leftHand = ReloadHand.Find( body, 'L', clips.Left );
		var byRounds = weapon.IncrementalReloading;
		if ( byRounds && clips.PerRoundReload is { } rounds )
		{
			_endAnimation = (_loadedRounds == 0 ? clips.PerRoundEndEmpty : null) ?? rounds.End;
			_freesRightHand = rounds.Begin.FreesRightHand || rounds.Round.FreesRightHand || _endAnimation.FreesRightHand;
			Play( rounds.Begin, weapon.ReloadStartTime > 0 ? weapon.ReloadStartTime : weapon.ReloadTime );
		}
		else
		{
			// The clip fills the time of the reload.
			_freesRightHand = clips.FullReload.FreesRightHand;
			var time = Math.Max( weapon.ReloadTime, HandReachTime * 2 ) - HandReachTime;
			(_animation, _sinceStart, _startDelay, _playbackRate) = (clips.FullReload, 0, HandReachTime, clips.FullReload.Duration / time);
		}
		// The player's own animation keeps the right hand on the gun during a magazine change. It takes the hand off for single rounds, and
		// has nothing for guns that are opened or belt-fed.
		var changesMagazine = !byRounds && clips.FullReload.MagazineOutTime is not null;
		if ( changesMagazine && !_freesRightHand ) return;
		_rightHand = ReloadHand.Find( body, 'R', clips.Right );
		_rightHand?.RememberGrip( Renderer.WorldTransform.ToWorld( _gunBone ) );
		if ( _rightHand is not null ) _anchoredGun = ChestAnchoredGun.TryCreate( Renderer, body, _gunBone );
		// Hands and gun are taken care of, and the body's own reload would only get in the way once this one is over.
		if ( _anchoredGun is not null ) weapon.EndBodyReload();
	}

	/// <summary>Plays a clip at its own speed, or faster to fit into the time there is, in seconds.</summary>
	void Play( ReloadAnimation animation, float availableTime )
	{
		// The first clip waits for the hand to get to the gun, if there is time for that.
		var startDelay = _animation is null ? Math.Clamp( availableTime - animation.MotionDuration, 0, HandReachTime ) : 0;
		var playbackRate = Math.Max( 1, animation.MotionDuration / Math.Max( availableTime - startDelay, 0.1f ) );
		(_animation, _sinceStart, _startDelay, _playbackRate) = (animation, 0, startDelay, playbackRate);
	}

	/// <summary>Index of the part that a bone belongs to, or -1. The bones of a belt's rounds hang from the bone of their part.</summary>
	static int FindPart( BoneCollection.Bone bone )
	{
		for ( ; bone is not null; bone = bone.Parent )
			if ( Array.IndexOf( ReloadAnimation.PartBones, bone.Name ) is >= 0 and var part ) return part;
		return -1;
	}

	/// <summary>Runs every frame. False once the reload is over.</summary>
	internal bool Update()
	{
		if ( !_worldModel.IsValid() || !Renderer.IsValid() || !_body.IsValid() || !_weapon.IsValid() || Renderer.BoneMergeTarget.IsValid() )
		{
			EndAnimation();
			_anchoredGun?.SnapToHand();
			return false;
		}
		if ( _animation is null || !(_endAnimation is null ? _weapon.IsReloading : AdvancePerRoundReload()) )
		{
			EndAnimation();
			// The gun takes a moment to get back to the hand, and a new reload can begin meanwhile.
			_anchoredGun?.ReturnToHand();
			if ( _anchoredGun is not { HasReturned: false } || _weapon.IsReloading )
			{
				_anchoredGun?.SnapToHand();
				return false;
			}
			return true;
		}
		var pose = _animation.Sample( AnimationTime );
		var gun = _anchoredGun?.SetOffset( pose.Gun ) ?? Renderer.WorldTransform.ToWorld( _gunBone );
		if ( _freesRightHand ) _rightHand?.FollowSoldier( gun, pose.Right );
		else _rightHand?.HoldGrip( gun );
		MoveParts( pose, _leftHand?.FollowSoldier( gun, pose.Left ) ?? default );
		return true;
	}

	/// <summary>Runs once the bodies have their pose for this frame.</summary>
	internal void UpdateGunTransform() => _anchoredGun?.UpdateTransform();

	/// <summary>Plays Round for each round that goes in, then the last clip. False once that or a shot has ended the reload.</summary>
	bool AdvancePerRoundReload()
	{
		if ( _weapon.Clip1 < _loadedRounds ) return false;
		var done = AnimationTime >= _animation.MotionDuration;
		if ( _weapon.Clip1 > _loadedRounds ) Play( _animations.PerRoundReload.Round, _weapon.ReloadTime );
		else if ( _weapon.IsReloading ) return _animation != _endAnimation;
		else if ( done && _animation == _endAnimation ) return false;
		else if ( done ) Play( _endAnimation, _endAnimation.MotionDuration );
		_loadedRounds = _weapon.Clip1;
		return true;
	}

	/// <param name="handOffset">How far the left hand is from where the soldier's would be, in world space.</param>
	void MoveParts( ReloadAnimation.Pose pose, Vector3 handOffset )
	{
		if ( Renderer.SceneModel is not { } sceneModel ) return;
		handOffset = Renderer.WorldTransform.ToLocal( new Transform( Renderer.WorldPosition + handOffset ) ).Position;
		// A launcher has no rocket on it until the hand brings a new one.
		var launched = _weapon.PrimaryClipSize == 1 && _loadedRounds == 0 && _animation.MagazineOutTime is { } magazineOutTime
			&& AnimationTime < magazineOutTime;
		foreach ( var (bone, rest, part) in _movingBones )
		{
			var move = pose.Parts[part];
			var target = _gunBone.ToWorld( move.ToWorld( _gunBone.ToLocal( rest ) ) );
			// The player's hand can't always reach the soldier's, so what it carries is moved along with it. Within this many inches of its
			// place on the gun, that fades out. The cover never leaves the gun.
			const float handoverDistance = 6;
			if ( part != ReloadAnimation.CoverPart ) target.Position += handOffset * Math.Min( move.Position.Length / handoverDistance, 1 );
			if ( launched && part == 0 ) target.Scale = 0;
			sceneModel.SetBoneOverride( bone, target );
		}
	}

	/// <summary>Puts the gun's parts back in place and leaves the hands to the player's own animation.</summary>
	void EndAnimation()
	{
		if ( _animation is null ) return;
		_animation = null;
		if ( _worldModel.IsValid() && Renderer.IsValid() && Renderer.SceneModel is { } shown ) shown.ClearBoneOverrides();
		_leftHand?.Release();
		_rightHand?.Release();
	}
}
