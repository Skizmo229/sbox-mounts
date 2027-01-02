using System;

namespace Source1.Mcv;

/// <summary>What the script of a weapon from an add-on says in a block of its own, which the game's scripts don't have.</summary>
public sealed partial class WeaponScriptData
{
	/// <param name="Base">Script name of the game's weapon whose special rules this one follows, such as weapon_m72.</param>
	/// <param name="Heading">Where the spawn menu lists the weapon.</param>
	/// <param name="RoundModel">What it fires, for a launcher or a rifle grenade. Null for the same as the base weapon.</param>
	/// <param name="HasVietnameseArms">Whose arms hold it, for a player who doesn't look like one of the game's soldiers.</param>
	/// <param name="PictureTilt">Tilt of its picture in the spawn menu, in degrees. Null for the same as others of its type.</param>
	internal sealed record AddOnSettings( string Base, string Heading, string RoundModel, bool HasVietnameseArms, float? PictureTilt );

	/// <summary>Null for the game's own weapons.</summary>
	internal AddOnSettings AddOn { get; private set; }

	/// <summary>The name by which the rules for single weapons know this one.</summary>
	internal string RulesName => AddOn?.Base ?? ClassName;

	void ReadAddOn( VmtNode root )
	{
		if ( root.GetBlock( "AddOn" ) is null ) return;
		var values = ReadBlock( root, "AddOn" );
		AddOn = new(
			ReadName( values, "base" ),
			ReadName( values, "heading" ) ?? "Other",
			ReadName( values, "round" ),
			"vietnamese".Equals( values.String( "arms" ), StringComparison.OrdinalIgnoreCase ),
			values.String( "tilt" ) is null ? null : values.Float( "tilt" ) );
	}
}
