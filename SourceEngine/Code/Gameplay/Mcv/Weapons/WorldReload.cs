using System;

namespace Source1.Mcv;

/// <summary>
/// Shows the reload of a gun in a player's hands to everyone who sees that player. The Sandbox game's body has one reload for all guns, in
/// which nothing on the gun moves. Here the magazine leaves the gun and comes back, and the left hand goes with it, as in the game's own
/// animation. Soldiers need none of this: their guns hang on the bones of that animation.
/// </summary>
public sealed class WorldReloads : GameObjectSystem<WorldReloads>
{
	readonly Dictionary<WeaponWorldModel, WorldReload> _running = [];

	// This runs before the engine poses the bodies.
	public WorldReloads( Scene scene ) : base( scene ) => Listen( Stage.StartUpdate, 0, Update, nameof( WorldReloads ) );

	void Update()
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var model in Scene.GetAll<WeaponWorldModel>() )
			if ( !_running.ContainsKey( model ) && WorldReload.Start( model ) is { } reload ) _running[model] = reload;
		foreach ( var (model, reload) in _running.ToArray() )
			if ( !reload.Update() ) _running.Remove( model );
	}
}

/// <summary>One reload that is shown.</summary>
internal sealed class WorldReload
{
	/// <summary>What the player's animation moves the left hand with.</summary>
	const string LeftHand = "ik.hand_left";
	/// <summary>The bone of the body that the left arm hangs from.</summary>
	const string Shoulder = "arm_upper_L";
	/// <summary>
	/// Seconds until the parts begin to move. The player's animation takes a little longer than that to bring the hand to where it's told
	/// to go, and the magazine must not leave without it.
	/// </summary>
	const float ReachTime = 0.3f;

	readonly WeaponWorldModel _model;
	readonly Weapon _weapon;
	readonly SkinnedModelRenderer _body;
	readonly ReloadClip _clip;
	/// <summary>The main bone of the gun, in the space of the model.</summary>
	readonly Transform _gun;
	/// <summary>
	/// The bones that move: the bone, where it is at rest in the space of the model, and the part in <see cref="ReloadClip.Parts"/> that it
	/// belongs to.
	/// </summary>
	readonly (int Bone, Transform Place, int Part)[] _bones;
	/// <summary>The hand of the body, or null for a body without one like a person's.</summary>
	readonly OwnHand? _hand;
	readonly TimeSince _age = 0;

	/// <summary>The left hand of a player's body.</summary>
	/// <param name="Carry">The turn from the soldier's hand to it.</param>
	/// <param name="Palm">The middle of its palm, in its own space.</param>
	/// <param name="SoldierPalm">The middle of the soldier's palm, in the space of the soldier's hand.</param>
	/// <param name="Reach">How far the wrist gets from the shoulder, in inches.</param>
	readonly record struct OwnHand( Rotation Carry, Vector3 Palm, Vector3 SoldierPalm, float Reach );

	SkinnedModelRenderer Renderer => _model.Renderer;

	/// <summary>
	/// Starts to show a reload, if the gun is being reloaded and there is a clip for it. For a gun that is only held it has the clip read,
	/// so that it's there in time.
	/// </summary>
	internal static WorldReload Start( WeaponWorldModel model )
	{
		// A gun that is set to its grenade reloads that and not the magazine. Weapons with a hold of the soldiers' play its reload with the
		// whole body.
		if ( model.Weapon is not Weapon { IncrementalReloading: false, UsesSwitchedClips: false, HoldGraph: null } weapon ) return null;
		if ( weapon.Setup.Data is not ScriptWeapon { PlayerAnimationExtension: { Length: > 0 } hold } ) return null;
		if ( model.Renderer is not { IsValid: true, Model: { IsError: false } } renderer || renderer.BoneMergeTarget.IsValid() ) return null;
		var body = model.GameObject.Parent?.Components.GetInAncestors<SkinnedModelRenderer>();
		if ( !body.IsValid() || Sandbox.Mounting.Directory.Get( "mcv" ) is not SourceGameMount mount ) return null;
		var clip = ReloadClip.Of( mount, hold );
		return clip is not null && weapon.IsReloading ? new( model, weapon, body, clip ) : null;
	}

	WorldReload( WeaponWorldModel model, Weapon weapon, SkinnedModelRenderer body, ReloadClip clip )
	{
		(_model, _weapon, _body, _clip) = (model, weapon, body, clip);
		var bones = Renderer.Model.Bones;
		_gun = bones.GetBone( ReloadClip.Gun )?.LocalTransform ?? Transform.Zero;
		_bones = [.. bones.AllBones.Select( bone => (bone.Index, bone.LocalTransform, PartOf( bone )) ).Where( bone => bone.Item3 >= 0 )];
		_hand = FindHand();
	}

	/// <summary>The part of the gun that a bone belongs to, or -1 for none. The rounds of a belt hang from the bone of their part.</summary>
	static int PartOf( BoneCollection.Bone bone )
	{
		for ( ; bone is not null; bone = bone.Parent )
			if ( Array.IndexOf( ReloadClip.Parts, bone.Name ) is >= 0 and var part ) return part;
		return -1;
	}

	/// <summary>Compares the body's left hand with the soldier's, as both are at rest.</summary>
	OwnHand? FindHand()
	{
		Transform? Rest( string name ) => _body.Model.Bones.GetBone( name )?.LocalTransform;
		if ( Rest( "hand_L" ) is not { } wrist || Rest( "finger_index_0_L" ) is not { } index || Rest( "finger_middle_0_L" ) is not { } middle )
			return null;
		// Some bodies have four fingers on a hand.
		if ( (Rest( "finger_pinky_0_L" ) ?? Rest( "finger_ring_0_L" )) is not { } last ) return null;
		if ( Rest( Shoulder ) is not { } shoulder || Rest( "arm_lower_L" ) is not { } elbow ) return null;

		// A straight arm looks stiff, so it stays a little bent.
		const float bent = 0.97f;
		var reach = (shoulder.Position.Distance( elbow.Position ) + elbow.Position.Distance( wrist.Position )) * bent;
		var soldier = _clip.RestHand;
		var turn = ArmsPose.Palm( soldier.Wrist, soldier.Index, soldier.Last ) * ArmsPose.Palm( wrist, index, last ).Inverse;
		return new( soldier.Wrist.Rotation.Inverse * turn * wrist.Rotation,
			wrist.PointToLocal( middle.Position ) / 2, soldier.Wrist.PointToLocal( soldier.Middle.Position ) / 2, reach );
	}

	/// <summary>Moves everything on by a frame. False once the reload is over.</summary>
	internal bool Update()
	{
		if ( !_model.IsValid() || !Renderer.IsValid() || !_body.IsValid() || !_weapon.IsValid() || !_weapon.IsReloading
			|| Renderer.BoneMergeTarget.IsValid() )
		{
			End();
			return false;
		}
		var time = Math.Max( _weapon.ReloadTime, ReachTime * 2 );
		var share = Math.Max( 0, _age - ReachTime ) / (time - ReachTime);
		ShowParts( share, MoveHand( share ) );
		return true;
	}

	/// <summary>Puts the parts of the gun where they are at a moment of the reload.</summary>
	/// <param name="missing">How far the hand is from where the soldier's would be, in the world.</param>
	void ShowParts( float share, Vector3 missing )
	{
		if ( Renderer.SceneModel is not { } shown ) return;
		missing = Renderer.WorldTransform.ToLocal( new Transform( Renderer.WorldPosition + missing ) ).Position;
		foreach ( var (bone, place, part) in _bones )
		{
			var move = _clip.Part( part, share );
			var now = _gun.ToWorld( move.ToWorld( _gun.ToLocal( place ) ) );
			// What the hand carries goes along with it. Within a few inches of its place it goes over to the gun. The cover never leaves.
			const float carried = 6;
			if ( part != ReloadClip.Cover ) now.Position += missing * Math.Min( move.Position.Length / carried, 1 );
			shown.SetBoneOverride( bone, now );
		}
	}

	/// <summary>Moves the hand to where the soldier's is, as far as the arm reaches.</summary>
	/// <returns>How far that is from where the soldier's hand would be, in the world.</returns>
	Vector3 MoveHand( float share )
	{
		if ( _hand is not { } hand ) return default;
		var soldier = _clip.Hand( share );
		var turn = soldier.Rotation * hand.Carry;
		// The palms are in the same place, whatever the size of the hands.
		var place = new Transform( soldier.PointToWorld( hand.SoldierPalm ) - turn * hand.Palm, turn );
		var target = Renderer.WorldTransform.ToWorld( _gun ).ToWorld( place );
		var wanted = target.Position;
		if ( _body.TryGetBoneTransform( Shoulder, out var shoulder ) )
			target.Position = shoulder.Position + (wanted - shoulder.Position).ClampLength( hand.Reach * _body.WorldScale.x );
		var parameters = _body.Animation.Parameters;
		if ( parameters.TrySet( LeftHand, _body.WorldTransform.ToLocal( target ).WithScale( 1 ) ) )
			parameters.TrySet( $"{LeftHand}.enabled", true );
		return target.Position - wanted;
	}

	/// <summary>Puts the parts of the gun back in their places and leaves the hand to the player's own animation.</summary>
	void End()
	{
		if ( _model.IsValid() && Renderer.IsValid() && Renderer.SceneModel is { } shown ) shown.ClearBoneOverrides();
		if ( _hand is not null && _body.IsValid() ) _body.Animation.Parameters.TrySet( $"{LeftHand}.enabled", false );
	}
}
