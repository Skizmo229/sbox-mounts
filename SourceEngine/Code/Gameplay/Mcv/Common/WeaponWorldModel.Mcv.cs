namespace Source1;

public sealed partial class WeaponWorldModel
{
	/// <summary>The bone of <see cref="Weapon.LeftGunBone"/>, on a model that has it.</summary>
	BoneCollection.Bone SecondGun => _weapon is Weapon { LeftGunBone: { } name } ? Renderer.Model.Bones.GetBone( name ) : null;

	/// <summary>As far from the left hand as the right gun is from the right one.</summary>
	Transform SecondGunPlace( GameObject hold ) =>
		hold.WorldTransform.ToWorld( Renderer.LocalTransform.ToWorld( Renderer.Model.Bones.GetBone( "ValveBiped.weapon_bone" )?.LocalTransform ?? global::Transform.Zero ) );
}
