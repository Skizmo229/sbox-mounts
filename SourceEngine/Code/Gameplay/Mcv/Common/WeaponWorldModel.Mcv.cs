namespace Source1;

// The second gun of a pair, in the left hand, and guns that hang by their main bone.
public sealed partial class WeaponWorldModel
{
	/// <summary>The bone that carries the second gun (<see cref="Weapon.LeftGunBone"/>), or null for a model without it.</summary>
	BoneCollection.Bone SecondGun => _weapon is Weapon { LeftGunBone: { } name } ? Renderer.Model.Bones.GetBone( name ) : null;

	/// <summary>Where the second gun goes: placed in the left hand as the first gun is in the right one.</summary>
	/// <param name="hold">The left hand's hold.</param>
	Transform SecondGunPlace( GameObject hold )
	{
		var firstGun = Renderer.Model.Bones.GetBone( "ValveBiped.weapon_bone" )?.LocalTransform ?? global::Transform.Zero;
		return hold.WorldTransform.ToWorld( Renderer.LocalTransform.ToWorld( firstGun ) );
	}

	/// <summary>
	/// Whether the gun's model has a hand bone that its mount ignores (<see cref="SourceGameMount.IgnoresHandBones"/>). Its main bone is in
	/// the same place as that of the game's other guns, so it needs no moving.
	/// </summary>
	bool HangsByGunBone() =>
		Sandbox.Mounting.Directory.Get( MountContent.Of( Renderer.Model ) ) is SourceGameMount { IgnoresHandBones: true }
		&& Renderer.Model.Bones.GetBone( "ValveBiped.Bip01_R_Hand" ) is not null;
}
