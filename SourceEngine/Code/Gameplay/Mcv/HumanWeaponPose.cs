using Sandbox.Animation;

namespace Source1.Mcv;

/// <summary>The soldiers' own poses for what the Sandbox game's player has no good one for: a gun in each hand, blades and tools, and fists.</summary>
[WeaponHoldPose( "dualweapon", "dualshotty", "knife", "shovel", "crowbar", "katana", "fists" )]
public sealed class HumanWeaponPose : WeaponHoldPoseBuilder<MilitaryConflictVietnam>
{
	static IReadOnlyList<string> Holds => Game.TypeLibrary.GetType<HumanWeaponPose>().GetAttribute<WeaponHoldPoseAttribute>().Names;

	/// <summary>The pose for a weapon by its script's anim_prefix, or null for one that the player's own poses do.</summary>
	internal static string HoldName( string prefix ) => Holds.FirstOrDefault( hold => hold.Equals( prefix, System.StringComparison.OrdinalIgnoreCase ) );

	protected override Graph Build( string hold )
	{
		var donor = Model.Load( $"mount://{Host.Ident}/models/player/soldier_us_head01.mdl.vmdl" );
		var sequences = ModelSequences.Of( donor );
		string Clip( string action ) => sequences.Get( $"{hold}_{action}" )?.Name;
		var pair = hold.StartsWith( "dual" );
		// The first one is the right gun's or a quick swing, and the other the left gun's or a stab. Only the shotguns' are numbered that way round.
		var (first, other) = !pair ? ("melee_a", "stab_a") : hold == "dualshotty" ? ("fire", "fire2") : ("fire2", "fire");
		return HumanHoldGraph.Build( donor, Clip( "aim_idle" ), Clip( "aim_crouch_idle" ), Clip( first ), Clip( "reload" ) ?? "", pair,
			"ValveBiped.weapon_bone", source: Host.BuiltAnimations( donor.ResourcePath ), leftHandWeapon: pair, leftWeaponBone: "ValveBiped.weapon_bone_left",
			alternateAttack: hold != "fists" && Clip( other ) is { } alternate ? (alternate, null) : null,
			swings: hold == "fists" ? [(Clip( "stab_a" ), null), (Clip( "melee_a" ), null), (Clip( "charge_end_a" ), null)] : null,
			heldGesture: hold == "fists" ? Clip( "charge_loop_a" ) : null, aimsOnce: true );
	}

	/// <summary>Picks which of the punches the next one is, in the order the hold was given them.</summary>
	internal static void ChooseSwing( Weapon weapon, SkinnedModelRenderer body, int index )
	{
		if ( weapon.HoldGraph is not null && body.IsValid() ) body.Animation.Parameters.TrySet( "holdtype_attack", HumanHoldGraph.ComboAttackVariant( index ) );
	}

	/// <summary>Picks which of a hold's two attacks the next one is.</summary>
	internal static void Choose( Weapon weapon, SkinnedModelRenderer body, bool other )
	{
		if ( weapon.HoldGraph is not null && body.IsValid() ) body.Animation.Parameters.TrySet( "holdtype_attack", other ? HumanHoldGraph.AlternateAttackVariant : 0f );
	}
}
