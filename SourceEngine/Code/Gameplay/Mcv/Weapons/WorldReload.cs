using System;

namespace Source1.Mcv;

/// <summary>
/// Shows the reload of a gun in a player's hands to everyone who sees that player. The Sandbox game's body has one reload for all guns, in
/// which nothing on the gun moves. Here the magazine leaves the gun and comes back, rounds go in one after the other, and the hands go
/// along, as in the game's own animations. Soldiers need none of this: their guns hang on the bones of those animations.
/// </summary>
public sealed class WorldReloads : GameObjectSystem<WorldReloads>
{
	readonly Dictionary<WeaponWorldModel, WorldReload> _running = [];

	public WorldReloads( Scene scene ) : base( scene )
	{
		// The hands have to know where to go before the engine poses the bodies, and a gun that no hand holds follows the posed body.
		Listen( Stage.StartUpdate, 0, Update, nameof( WorldReloads ) );
		Listen( Stage.FinishUpdate, 40, PlaceGuns, $"{nameof( WorldReloads )} guns" );
	}

	void Update()
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var model in Scene.GetAll<WeaponWorldModel>() )
			if ( !_running.ContainsKey( model ) && WorldReload.Start( model ) is { } reload ) _running[model] = reload;
		foreach ( var (model, reload) in _running.ToArray() )
			if ( !reload.Update() ) _running.Remove( model );
	}

	void PlaceGuns()
	{
		foreach ( var reload in _running.Values ) reload.PlaceGun();
	}
}

/// <summary>One reload that is shown.</summary>
internal sealed class WorldReload
{
	/// <summary>
	/// Seconds until the parts begin to move. The player's animation takes a little longer than that to bring the hand to where it's told
	/// to go, and the magazine must not leave without it.
	/// </summary>
	const float ReachTime = 0.3f;

	readonly WeaponWorldModel _model;
	readonly Weapon _weapon;
	readonly SkinnedModelRenderer _body;
	readonly ReloadClips _clips;
	/// <summary>The main bone of the gun, in the space of the model.</summary>
	readonly Transform _bone;
	/// <summary>
	/// The bones that move: the bone, where it is at rest in the space of the model, and the part in <see cref="ReloadClip.Parts"/> that it
	/// belongs to.
	/// </summary>
	readonly (int Bone, Transform Place, int Part)[] _bones;
	/// <summary>
	/// The hands. The right one is null while a magazine is changed by the left alone, since the player's own animation keeps it on the gun.
	/// </summary>
	readonly ReloadHand _left, _right;
	/// <summary>The gun, if it doesn't hang from the right hand, or null.</summary>
	readonly FreeGun _free;
	/// <summary>True if the right hand leaves the gun.</summary>
	readonly bool _freesRight;
	/// <summary>The clip that comes last, for a gun that is loaded one round at a time. Null for one that changes its magazine.</summary>
	readonly ReloadClip _end;

	/// <summary>The clip that plays, how long it has done so, how long it waits before that, and how fast it is.</summary>
	ReloadClip _clip;
	TimeSince _age;
	float _wait, _speed;
	/// <summary>How many rounds are in the gun.</summary>
	int _rounds;

	SkinnedModelRenderer Renderer => _model.Renderer;
	/// <summary>How far into the clip it is, in seconds.</summary>
	float ClipTime => Math.Max( 0, _age - _wait ) * _speed;

	/// <summary>
	/// Starts to show a reload, if the gun is being reloaded and there is a clip for it. For a gun that is only held it has the clips read,
	/// so that they are there in time.
	/// </summary>
	internal static WorldReload Start( WeaponWorldModel model )
	{
		// A gun that is set to its grenade reloads that and not the magazine. Weapons with a hold of the soldiers' play its reload with the
		// whole body.
		if ( model.Weapon is not Weapon { UsesSwitchedClips: false, HoldGraph: null } weapon ) return null;
		if ( weapon.Setup.Data is not ScriptWeapon { PlayerAnimationExtension: { Length: > 0 } hold } ) return null;
		if ( model.Renderer is not { IsValid: true, Model: { IsError: false } } renderer || renderer.BoneMergeTarget.IsValid() ) return null;
		var body = model.GameObject.Parent?.Components.GetInAncestors<SkinnedModelRenderer>();
		if ( !body.IsValid() || Sandbox.Mounting.Directory.Get( "mcv" ) is not SourceGameMount mount ) return null;
		if ( ReloadClips.Of( mount, hold ) is not { } clips || !weapon.IsReloading ) return null;
		return (weapon.IncrementalReloading ? clips.Rounds is not null : clips.Whole is not null) ? new( model, weapon, body, clips ) : null;
	}

	WorldReload( WeaponWorldModel model, Weapon weapon, SkinnedModelRenderer body, ReloadClips clips )
	{
		(_model, _weapon, _body, _clips) = (model, weapon, body, clips);
		var bones = Renderer.Model.Bones;
		_bone = bones.GetBone( ReloadClip.Gun )?.LocalTransform ?? Transform.Zero;
		_bones = [.. bones.AllBones.Select( bone => (bone.Index, bone.LocalTransform, PartOf( bone )) ).Where( bone => bone.Item3 >= 0 )];
		_rounds = weapon.Clip1;
		_left = ReloadHand.Find( body, 'L', clips.Left );
		var byRounds = weapon.IncrementalReloading;
		if ( byRounds && clips.Rounds is { } rounds )
		{
			_end = (_rounds == 0 ? clips.EndEmpty : null) ?? rounds.End;
			_freesRight = rounds.Begin.FreesRightHand || rounds.Round.FreesRightHand || _end.FreesRightHand;
			Play( rounds.Begin, weapon.ReloadStartTime > 0 ? weapon.ReloadStartTime : weapon.ReloadTime );
		}
		else
		{
			// The whole clip fills the time of the reload.
			_freesRight = clips.Whole.FreesRightHand;
			var time = Math.Max( weapon.ReloadTime, ReachTime * 2 ) - ReachTime;
			(_clip, _age, _wait, _speed) = (clips.Whole, 0, ReachTime, clips.Whole.Duration / time);
		}
		// While a magazine is changed, the player's own animation keeps the right hand on the gun. For single rounds it lets go of it, and it
		// has nothing for guns that are opened or have a belt laid in.
		var changesMagazine = !byRounds && clips.Whole.PartLeaves is not null;
		if ( changesMagazine && !_freesRight ) return;
		_right = ReloadHand.Find( body, 'R', clips.Right );
		_right?.RememberGrip( Renderer.WorldTransform.ToWorld( _bone ) );
		if ( _right is not null ) _free = FreeGun.Take( Renderer, body, _bone );
		// Both hands and the gun are taken care of. The body's own reload would only get in the way once this one is over.
		if ( _free is not null ) weapon.EndBodyReload();
	}

	/// <summary>Plays a clip at its own speed, or faster if there isn't enough time for it.</summary>
	/// <param name="clip">The clip.</param>
	/// <param name="time">How many seconds there are.</param>
	void Play( ReloadClip clip, float time )
	{
		// The first clip gives the hand some time to get to the gun, if there is any left.
		var wait = _clip is null ? Math.Clamp( time - clip.Motion, 0, ReachTime ) : 0;
		(_clip, _age, _wait, _speed) = (clip, 0, wait, Math.Max( 1, clip.Motion / Math.Max( time - wait, 0.1f ) ));
	}

	/// <summary>The part of the gun that a bone belongs to, or -1 for none. The rounds of a belt hang from the bone of their part.</summary>
	static int PartOf( BoneCollection.Bone bone )
	{
		for ( ; bone is not null; bone = bone.Parent )
			if ( Array.IndexOf( ReloadClip.Parts, bone.Name ) is >= 0 and var part ) return part;
		return -1;
	}

	/// <summary>Moves everything on by a frame. False once the reload is over.</summary>
	internal bool Update()
	{
		if ( !_model.IsValid() || !Renderer.IsValid() || !_body.IsValid() || !_weapon.IsValid() || Renderer.BoneMergeTarget.IsValid() )
		{
			LetGo();
			_free?.Drop();
			return false;
		}
		if ( _clip is null || !(_end is null ? _weapon.IsReloading : FollowRounds()) )
		{
			LetGo();
			// The gun takes a moment to get back to the hand, and a new reload can begin meanwhile.
			_free?.Return();
			if ( _free is not { IsBack: false } || _weapon.IsReloading )
			{
				_free?.Drop();
				return false;
			}
			return true;
		}
		var now = _clip.At( ClipTime );
		var gun = _free?.Move( now.Gun ) ?? Renderer.WorldTransform.ToWorld( _bone );
		if ( _freesRight ) _right?.Move( gun, now.Right );
		else _right?.HoldGrip( gun );
		ShowParts( now, _left?.Move( gun, now.Left ) ?? default );
		return true;
	}

	/// <summary>Puts a gun that no hand holds in its place, once the body has its pose.</summary>
	internal void PlaceGun() => _free?.Place();

	/// <summary>
	/// Plays the next clip of a gun that is loaded one round at a time: one for each round that has gone in, and the last one at the end.
	/// False once that is over, or a shot has ended the reload.
	/// </summary>
	bool FollowRounds()
	{
		if ( _weapon.Clip1 < _rounds ) return false;
		var done = ClipTime >= _clip.Motion;
		if ( _weapon.Clip1 > _rounds ) Play( _clips.Rounds.Value.Round, _weapon.ReloadTime );
		else if ( _weapon.IsReloading ) return _clip != _end;
		else if ( done && _clip == _end ) return false;
		else if ( done ) Play( _end, _end.Motion );
		_rounds = _weapon.Clip1;
		return true;
	}

	/// <summary>Puts the parts of the gun where they are at a moment of the reload.</summary>
	/// <param name="now">That moment.</param>
	/// <param name="missing">How far the left hand is from where the soldier's would be, in the world.</param>
	void ShowParts( ReloadClip.Moment now, Vector3 missing )
	{
		if ( Renderer.SceneModel is not { } shown ) return;
		missing = Renderer.WorldTransform.ToLocal( new Transform( Renderer.WorldPosition + missing ) ).Position;
		// A launcher has no rocket on it until the hand brings a new one.
		var launched = _weapon.PrimaryClipSize == 1 && _rounds == 0 && _clip.PartLeaves is { } leaves && ClipTime < leaves;
		foreach ( var (bone, place, part) in _bones )
		{
			var move = now.Parts[part];
			var there = _bone.ToWorld( move.ToWorld( _bone.ToLocal( place ) ) );
			// What the hand carries goes along with it. Within a few inches of its place it goes over to the gun. The cover never leaves.
			const float carried = 6;
			if ( part != ReloadClip.Cover ) there.Position += missing * Math.Min( move.Position.Length / carried, 1 );
			if ( launched && part == 0 ) there.Scale = 0;
			shown.SetBoneOverride( bone, there );
		}
	}

	/// <summary>Puts the parts of the gun back in their places and leaves the hands to the player's own animation.</summary>
	void LetGo()
	{
		if ( _clip is null ) return;
		_clip = null;
		if ( _model.IsValid() && Renderer.IsValid() && Renderer.SceneModel is { } shown ) shown.ClearBoneOverrides();
		_left?.Release();
		_right?.Release();
	}
}
