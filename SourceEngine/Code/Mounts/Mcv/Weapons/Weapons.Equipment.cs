using System;

namespace Source1.Mcv;

/// <summary>Makes the prefabs of everything that isn't a gun or a launcher.</summary>
public sealed partial class MilitaryConflictVietnam
{
	IEnumerable<EntityDefinition> MakeGrenade( Blueprint blueprint, GrenadeWeapon.Payloads payload ) =>
		MakeSet<GrenadeWeapon>( blueprint, WeaponBucket.Explosive, "grenade", weapon =>
		{
			weapon.Payload = payload;
			// The two scripts of the M18 share its smokes: gray in one and the colors in the other.
			weapon.SmokeScripts = blueprint.Name is "m18" or "m18r" ? ["weapon_m18r", "weapon_m18"] : null;
			weapon.ProjectileModel = blueprint.Data.WorldModel;
			weapon.ProjectileDamage = blueprint.Data.ExplosionDamage;
			weapon.ExplosionRadius = blueprint.Data.ExplosionRadius;
			weapon.Npc = ThrowNpcUsage( weapon.Npc, 2048 );
		} );

	IEnumerable<EntityDefinition> MakeMelee( Blueprint blueprint ) =>
		MakeSet<Melee>( blueprint, WeaponBucket.Melee, "melee", weapon =>
		{
			ConfigureViewKick( weapon, blueprint.Data );
			weapon.Npc = weapon.Npc with
			{
				MinRange = 0,
				// Measured between the feet of both, so this adds the width of a body to the reach. With more, soldiers would stand and
				// swing at the air.
				MaxRange = blueprint.Data.MeleeRange + 26,
				BurstMin = 1,
				BurstMax = 2,
				RestMin = 0.5f,
				RestMax = 1.2f
			};
		} );

	IEnumerable<EntityDefinition> MakeFuelWeapon( Blueprint blueprint ) =>
		MakeSet<FuelWeapon>( blueprint, WeaponBucket.Explosive, "shotgun", weapon =>
		{
			ConfigureGun( weapon, blueprint.Data );
			weapon.PrimaryAutomatic = true;
			weapon.IsChainsaw = blueprint.Type == "chainsaw";
			weapon.Npc = weapon.Npc with { MaxRange = weapon.IsChainsaw ? FuelWeapon.ChainsawReach : 440, BurstMin = 10, BurstMax = 25 };
		} );

	/// <summary>The prefabs of something that isn't a weapon. Null for one that this mount doesn't support.</summary>
	IEnumerable<EntityDefinition> MakeEquipment( Blueprint blueprint )
	{
		if ( blueprint.Name.StartsWith( "binoculars", StringComparison.Ordinal ) ) return MakeBinoculars( blueprint );
		if ( blueprint.Name.StartsWith( "gasmask", StringComparison.Ordinal ) ) return MakeGasMask( blueprint );
		return blueprint.Name switch
		{
			"ammobox_us" or "ammobox_vc" => MakeSupplies( weapon => weapon.IsBox = true ),
			"medicbox_us" or "medicbox_vc" => MakeSupplies( weapon => weapon.IsBox = weapon.Heals = true ),
			"morphine" => WithIconCard( blueprint, MakeSupplies( weapon => weapon.Heals = true ) ),
			_ => null
		};

		IEnumerable<EntityDefinition> MakeSupplies( Action<SupplyItem> configure ) =>
			MakeSet( blueprint, WeaponBucket.Equipment, "slam", configure );
	}

	IEnumerable<EntityDefinition> MakeBinoculars( Blueprint blueprint ) =>
		MakeSet<Binoculars>( blueprint, WeaponBucket.Equipment, "slam", weapon =>
		{
			ConfigureGun( weapon, blueprint.Data );
			weapon.PrimaryAutomatic = false;
			weapon.CanChangeStrike = blueprint.Name is "binoculars_us" or "binoculars_vc";
			weapon.StrikeKind = blueprint.Name switch
			{
				// As the game's hints say: an air strike for the Americans, an artillery strike for the Viet Cong.
				"binoculars_us" => Strike.Kinds.Napalm,
				"binoculars_vc" => Strike.Kinds.Artillery,
				"binoculars_artillery" => Strike.Kinds.Artillery,
				"binoculars_barrage" => Strike.Kinds.Barrage,
				"binoculars_napalm" => Strike.Kinds.Napalm,
				"binoculars_phosphorus" => Strike.Kinds.Phosphorus,
				_ => Strike.Kinds.None
			};
			weapon.UsesAmmo = weapon.StrikeKind != Strike.Kinds.None && !weapon.CanChangeStrike;
		} );

	IEnumerable<EntityDefinition> MakeGasMask( Blueprint blueprint ) =>
		MakeSet<GasMask>( blueprint, WeaponBucket.Equipment, "slam", weapon => weapon.UsesAmmo = weapon.PrimaryAutomatic = false );
}
