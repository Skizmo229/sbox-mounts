using System;

namespace Source1.Mcv;

/// <summary>
/// What each class of soldier can carry and wear, from resource/vietnam_loadout.txt, and the uniforms and hats that the game's bots wear
/// together, from resource/vietnam_loadout_outfits.txt. The weapons can come from another loadout file, or have those of a
/// <see cref="Ww2Arsenal"/> added. "section" is an army's name in these files (<see cref="Army.LoadoutSection"/>), "role" one of
/// <see cref="Roles"/>, "character" a soldier's name (<see cref="SoldierModels.GetCharacter"/>), and weapons go by their script names.
/// </summary>
internal sealed partial class Loadouts
{
	internal const string AmericanSection = "US";
	internal const string VietnameseSection = "VC";
	internal static readonly string[] Roles = ["assault", "medic", "gunner", "sniper", "engineer", "radioman"];

	readonly VmtNode _clothingFile;
	/// <summary>Which hats go with which uniforms. Null for the Second World War.</summary>
	readonly VmtNode _outfitFile;
	/// <summary>Usually the same as <see cref="_clothingFile"/>.</summary>
	readonly VmtNode _weaponFile;
	readonly Ww2Arsenal _arsenal;

	internal Loadouts( VmtNode loadout, VmtNode outfits ) : this( loadout, outfits, loadout, null ) { }

	Loadouts( VmtNode loadout, VmtNode outfits, VmtNode arms, Ww2Arsenal arsenal ) =>
		(_clothingFile, _outfitFile, _weaponFile, _arsenal) = (loadout, outfits, arms, arsenal);

	/// <summary>The same clothes, with the weapons of another loadout file.</summary>
	internal Loadouts With( VmtNode arms ) => new( _clothingFile, _outfitFile, arms, null );

	/// <summary>The same clothes and weapons, with those of an arsenal added.</summary>
	internal Loadouts With( Ww2Arsenal arsenal ) => new( _clothingFile, _outfitFile, _weaponFile, arsenal );

	/// <summary>A random entry, or null if there is none.</summary>
	string PickOne( IEnumerable<string> names ) =>
		(_arsenal?.PickOwnOrCaptured( names ) ?? names).ToArray() is { Length: > 0 } choices ? Game.Random.FromArray( choices ) : null;

	static string[] SplitList( string list ) =>
		list?.Split( ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries ) ?? [];

	static int ReadInt( VmtNode item, string key, int fallback = 0 ) =>
		int.TryParse( item?.Values.GetValueOrDefault( key ), out var number ) ? number : fallback;

	static VmtNode FindBlock( VmtNode node, params string[] path )
	{
		foreach ( var name in path ) node = node?.GetBlock( name );
		return node;
	}
}
