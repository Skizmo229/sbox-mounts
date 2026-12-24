namespace Source1;

// The second gun of a pair, in the left hand.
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
}
