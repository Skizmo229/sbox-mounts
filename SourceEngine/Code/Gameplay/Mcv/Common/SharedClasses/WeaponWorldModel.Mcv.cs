namespace Source1;

// The second gun of a pair, in the left hand, and guns that hang by their main bone.
public sealed partial class WeaponWorldModel
{
	BoneCollection.Bone LeftGunModelBone => _weapon is Weapon { LeftGunBone: { } name } ? Renderer.Model.Bones.GetBone( name ) : null;

	/// <summary>Puts the second gun in the left hand as the first gun is in the right one.</summary>
	Transform GetLeftGunTransform( GameObject hold )
	{
		var firstGun = Renderer.Model.Bones.GetBone( "ValveBiped.weapon_bone" )?.LocalTransform ?? global::Transform.Zero;
		return hold.WorldTransform.ToWorld( Renderer.LocalTransform.ToWorld( firstGun ) );
	}

	/// <summary>
	/// Whether the mount ignores the hand bone of the gun's model. The main bone is in the same place in all of the game's guns, so the gun
	/// needs no moving.
	/// </summary>
	bool AttachesByGunBone() =>
		Sandbox.Mounting.Directory.Get( MountContent.Of( Renderer.Model ) ) is SourceGameMount { IgnoresHandBones: true }
		&& Renderer.Model.Bones.GetBone( "ValveBiped.Bip01_R_Hand" ) is not null;
}
