namespace Source1.Mcv;

/// <summary>The bayonet and the bipod.</summary>
public partial class Firearm
{
	[Sync] public bool BayonetFixed { get; set; }
	[Sync] public bool BipodDown { get; set; }
	/// <summary>Whether the holder was crouched when they set up the bipod.</summary>
	bool _bipodSetUpDucked;

	/// <summary>Sets up or folds the bipod, or fixes or removes the bayonet.</summary>
	void ToggleAttachment( WeaponScriptData script )
	{
		if ( BipodDown ) FoldBipod();
		else if ( script.HasBipod )
		{
			if ( !CanSetUpBipod() )
			{
				Hint.Show( Scene, "The bipod needs something to stand on: a ledge in front of you, or the ground when you crouch" );
				return;
			}
			BipodDown = true;
			_bipodSetUpDucked = Owner.IsDucking;
			PlayAction( FindClip( "ACT_VM_IDLETODEPLOY" ) );
			AttachmentSound( true );
		}
		else
		{
			BayonetFixed = !BayonetFixed;
			PlayAction( FindClip( BayonetFixed ? "ACT_VM_BAYONET_EQUIP" : "ACT_VM_BAYONET_UNEQUIP" ) );
			AttachmentSound( BayonetFixed );
		}
	}

	/// <summary>The bipod folds when the holder jumps, falls, stands up or crouches.</summary>
	void UpdateBipod()
	{
		if ( BipodDown && (!Owner.IsOnGround || Owner.IsDucking != _bipodSetUpDucked) ) FoldBipod();
	}

	void FoldBipod()
	{
		if ( !BipodDown ) return;
		BipodDown = false;
		PlayAction( FindClip( "ACT_VM_DEPLOYTOIDLE" ) );
		AttachmentSound( false );
	}

	/// <summary>Whether there is a ledge just under the gun, or the ground while the holder is crouched.</summary>
	bool CanSetUpBipod()
	{
		if ( !Owner.IsOnGround ) return false;
		var eye = Owner.EyeTransform.Position;
		var ahead = eye + Rotation.FromYaw( Owner.EyeAngles.yaw ).Forward * 30;
		SceneTrace TraceSolid( Vector3 from, Vector3 to ) => Scene.Trace.Ray( from, to ).IgnoreGameObjectHierarchy( AimIgnoreRoot )
			.WithoutTags( TraceTags.NonGround );
		if ( TraceSolid( eye, ahead ).Run().Hit ) return false;
		var maxDrop = Owner.IsDucking ? eye.z - Owner.WorldPosition.z + 8 : 24;
		var support = TraceSolid( ahead, ahead + Vector3.Down * maxDrop ).Run();
		return support.Hit && support.Normal.z > 0.7f;
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void AttachmentSound( bool on ) => Foley.PlayForOthers( this, on ? "player_equipment_on" : "player_equipment_off" );
}
