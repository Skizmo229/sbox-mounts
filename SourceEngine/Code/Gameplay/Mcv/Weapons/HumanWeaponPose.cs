using Sandbox.Animation;

namespace Source1.Mcv;

/// <summary>
/// How a player's body holds and uses the weapons for which the Sandbox game has no good poses: a gun in each hand, blades and tools, and
/// fists. The poses are taken from the game's own soldiers.
/// </summary>
[WeaponHoldPose( "dualweapon", "dualshotty", "knife", "shovel", "crowbar", "katana", "fists" )]
public sealed class HumanWeaponPose : WeaponHoldPoseBuilder<MilitaryConflictVietnam>
{
	/// <summary>The names of the holds above, which are the anim_prefix of the weapons' scripts.</summary>
	static IReadOnlyList<string> Holds => Game.TypeLibrary.GetType<HumanWeaponPose>().GetAttribute<WeaponHoldPoseAttribute>().Names;

	/// <summary>
	/// The hold for a weapon by the anim_prefix in its script, or null for a weapon that the player's own poses are good enough for.
	/// </summary>
	internal static string HoldName( string prefix ) =>
		Holds.FirstOrDefault( hold => hold.Equals( prefix, System.StringComparison.OrdinalIgnoreCase ) );

	/// <summary>Builds the animation graph of a hold from the clips of a soldier.</summary>
	protected override Graph Build( string hold )
	{
		var donor = Model.Load( $"mount://{Host.Ident}/models/player/soldier_us_head01.mdl.vmdl" );
		var sequences = ModelSequences.Of( donor );
		string Clip( string action ) => sequences.Get( $"{hold}_{action}" )?.Name;
		var isPair = hold.StartsWith( "dual" );
		var isFists = hold == "fists";
		// The first attack is the right gun's shot or a quick swing, and the other one the left gun's shot or a stab. The pair of shotguns
		// has its two shots numbered the other way around.
		string first, other;
		if ( !isPair ) (first, other) = ("melee_a", "stab_a");
		else if ( hold == "dualshotty" ) (first, other) = ("fire", "fire2");
		else (first, other) = ("fire2", "fire");
		return HumanHoldGraph.Build( donor, Clip( "aim_idle" ), Clip( "aim_crouch_idle" ), Clip( first ), Clip( "reload" ) ?? "", isPair,
			"ValveBiped.weapon_bone",
			source: Host.BuiltAnimations( donor.ResourcePath ),
			leftHandWeapon: isPair,
			leftWeaponBone: "ValveBiped.weapon_bone_left",
			alternateAttack: !isFists && Clip( other ) is { } alternate ? (alternate, null) : null,
			// The three punches, in the order of Melee.Punches.
			swings: isFists ? [(Clip( "stab_a" ), null), (Clip( "melee_a" ), null), (Clip( "charge_end_a" ), null)] : null,
			heldGesture: isFists ? Clip( "charge_loop_a" ) : null,
			aimsOnce: true );
	}

	/// <summary>Sets which punch the body shows next.</summary>
	/// <param name="weapon">The fists.</param>
	/// <param name="body">The body of their holder.</param>
	/// <param name="index">The place of the punch among the swings of the hold.</param>
	internal static void ChooseSwing( Weapon weapon, SkinnedModelRenderer body, int index ) =>
		SetAttack( weapon, body, HumanHoldGraph.ComboAttackVariant( index ) );

	/// <summary>Sets which of the two attacks of its hold the body shows next: the first one, or the other one.</summary>
	internal static void Choose( Weapon weapon, SkinnedModelRenderer body, bool other ) =>
		SetAttack( weapon, body, other ? HumanHoldGraph.AlternateAttackVariant : 0f );

	static void SetAttack( Weapon weapon, SkinnedModelRenderer body, float variant )
	{
		if ( weapon.HoldGraph is not null && body.IsValid() ) body.Animation.Parameters.TrySet( "holdtype_attack", variant );
	}
}
