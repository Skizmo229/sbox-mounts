using Sandbox.Animation;

namespace Source1.Mcv;

/// <summary>
/// Builds poses for players' bodies with the weapons that the Sandbox game has none for: a gun in each hand, blades and tools, and fists.
/// Pistols and machine pistols have them too, because in the Sandbox game's own pose the arm doesn't move for a shot that follows quickly.
/// They are taken from the game's own soldiers. The names of the holds are anim_prefix values of the weapon scripts.
/// </summary>
[WeaponHoldPose( "dualweapon", "dualshotty", "knife", "shovel", "crowbar", "katana", "fists",
	PistolHold, "revolver", "c96", "gyrojet", "type67pistol", "vcpistol", "welrod", "aps", "lacoste", "mac10uzi", "pm63", "vz61" )]
public sealed class HumanWeaponPose : WeaponHoldPoseBuilder<MilitaryConflictVietnam>
{
	static IReadOnlyList<string> HoldNames => Game.TypeLibrary.GetType<HumanWeaponPose>().GetAttribute<WeaponHoldPoseAttribute>().Names;

	const string PistolHold = "pistol";

	/// <summary>The hold for the anim_prefix in a weapon's script, or null if the player's own poses are good enough.</summary>
	internal static string FindHold( WeaponScriptData script )
	{
		var named = HoldNames.FirstOrDefault( hold =>
			hold.Equals( script.PlayerAnimationExtension, System.StringComparison.OrdinalIgnoreCase ) );
		// The soldiers have no animations for the prefix of a few machine pistols.
		return named ?? (script.WeaponType?.ToLowerInvariant() is "pistol" or "revolver" or "machinepistol" ? PistolHold : null);
	}

	protected override Graph Build( string hold )
	{
		var donor = Model.Load( $"mount://{Host.Ident}/models/player/soldier_us_head01.mdl.vmdl" );
		var sequences = ModelSequences.Of( donor );
		string Clip( string action ) => sequences.Get( $"{hold}_{action}" )?.Name;
		var isPair = hold.StartsWith( "dual" );
		var isFists = hold == "fists";
		var isBlade = hold is "knife" or "shovel" or "crowbar" or "katana";
		// A single gun reloads like all other guns, see ThirdPersonReload.
		var isSingleGun = !isPair && !isFists && !isBlade;
		// The first attack is the right gun's shot or a quick swing, and the other one the left gun's shot or a stab. The pair of shotguns
		// has its two shots numbered the other way around.
		string first, other;
		if ( isSingleGun ) (first, other) = ("fire", "");
		else if ( !isPair ) (first, other) = ("melee_a", "stab_a");
		else if ( hold == "dualshotty" ) (first, other) = ("fire", "fire2");
		else (first, other) = ("fire2", "fire");
		var reload = isSingleGun ? "" : Clip( "reload" ) ?? "";
		return HumanHoldGraph.Build( donor, Clip( "aim_idle" ), Clip( "aim_crouch_idle" ), Clip( first ), reload, isPair || isSingleGun,
			"ValveBiped.weapon_bone",
			source: Host.BuiltAnimations( donor.ResourcePath ),
			leftHandWeapon: isPair,
			leftWeaponBone: "ValveBiped.weapon_bone_left",
			alternateAttack: !isFists && Clip( other ) is { } alternate ? (alternate, null) : null,
			// The three punches, in the order of Melee.Punches.
			swings: isFists ? [(Clip( "stab_a" ), null), (Clip( "melee_a" ), null), (Clip( "charge_end_a" ), null)] : null,
			heldGesture: isFists ? Clip( "charge_loop_a" ) : null,
			aimsOnce: true,
			followsHandTargets: isSingleGun );
	}

	/// <summary>Sets which punch the body shows next.</summary>
	/// <param name="index">Index into the swings of the hold, as in <see cref="Melee.Punches"/>.</param>
	internal static void SelectSwing( Weapon weapon, SkinnedModelRenderer body, int index ) =>
		SetAttackVariant( weapon, body, HumanHoldGraph.ComboAttackVariant( index ) );

	/// <summary>Sets which of its hold's two attacks the body shows next.</summary>
	internal static void SelectAttack( Weapon weapon, SkinnedModelRenderer body, bool alternate ) =>
		SetAttackVariant( weapon, body, alternate ? HumanHoldGraph.AlternateAttackVariant : 0f );

	static void SetAttackVariant( Weapon weapon, SkinnedModelRenderer body, float variant )
	{
		if ( weapon.HoldGraph is not null && body.IsValid() ) body.Animation.Parameters.TrySet( "holdtype_attack", variant );
	}
}
