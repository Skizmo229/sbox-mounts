using System;

namespace Source1.Mcv;

/// <summary>
/// Settings of which loadouts the server gives its soldiers, and the component that picks the main weapon of a soldier who spawns while
/// those aren't the usual loadouts. It only has work to do then: normally <see cref="SpawnChoice"/> picks from the prefab's weapons, which
/// are those of the usual loadout. This component comes before that one and gives it the picked weapon as the only choice.
/// </summary>
[Title( "Military Conflict: Vietnam Soldier Arms" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class SoldierArms : Component, Component.INetworkSpawn
{
	const ConVarFlags Setting = ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting;

	/// <summary>The years that the game has loadouts for.</summary>
	public enum Years
	{
		[Title( "Any" )] Any,
		[Title( "1918" )] Year1918 = 1918,
		[Title( "1941" )] Year1941 = 1941,
		[Title( "1945" )] Year1945 = 1945,
		[Title( "1953" )] Year1953 = 1953,
		[Title( "1963" )] Year1963 = 1963,
		[Title( "1964" )] Year1964 = 1964,
		[Title( "1965" )] Year1965 = 1965,
		[Title( "1966" )] Year1966 = 1966,
		[Title( "1967" )] Year1967 = 1967,
		[Title( "1968" )] Year1968 = 1968,
		[Title( "1969" )] Year1969 = 1969,
		[Title( "1970" )] Year1970 = 1970
	}

	[Title( "Loadout Year" ), Group( "Military Conflict: Vietnam" ), Order( -3 )]
	[ConVar( "mcv_npc_loadout_year", Setting,
		Help = "Newly spawned US and VC soldiers only carry weapons first made by this year, from the game's own loadout for it." )]
	public static Years LoadoutYear { get; set; }

	[Title( "Special Loadout" ), Group( "Military Conflict: Vietnam" ), Order( -2 )]
	[ConVar( "mcv_npc_loadout_special", Setting,
		Help = "Newly spawned US and VC soldiers carry the game's special loadout, which has more and rarer weapons. "
			+ "It goes together with a year." )]
	public static bool SpecialLoadout { get; set; }

	[Title( "All WW2 Weapons" ), Group( "Military Conflict: Vietnam" ), Order( -1 )]
	[ConVar( "mcv_npc_ww2_all_weapons", Setting,
		Help = "Newly spawned WW2 American and German soldiers carry any weapon that their country made by 1945, "
			+ "and now and then a German has a captured one." )]
	public static bool AllWartimeWeapons { get; set; }

	/// <summary>The game's loadout file for the soldiers of the Vietnam War, by the settings, or null for the usual one.</summary>
	internal static string VietnamFile => (SpecialLoadout, LoadoutYear) switch
	{
		(false, Years.Any) => null,
		(true, Years.Any) => "resource/vietnam_loadout_special.txt",
		(var special, var year) => $"resource/loadouts/vietnam_loadout_{(special ? "special_" : "")}{(int)year}.txt"
	};

	bool _chosen;

	void INetworkSpawn.OnNetworkSpawn( Connection owner )
	{
		if ( Networking.IsHost ) Choose();
	}

	protected override void OnStart()
	{
		if ( Networking.IsHost && !_chosen ) Choose();
	}

	/// <summary>Picks the soldier's main weapon, unless their loadout is the usual one.</summary>
	void Choose()
	{
		_chosen = true;
		if ( GetComponent<Soldier>() is not { } soldier || Army.Of( soldier.Side ) is not { } army
			|| soldier.Renderer?.GetComponent<MountedModel>( true )?.SourceMount is not MilitaryConflictVietnam mount
			|| mount.LoadoutsOf( army ) is not { } loadouts || loadouts == mount.UsualLoadoutsOf( army ) ) return;
		if ( loadouts.ChooseMain( army.Section, soldier.Role, mount.SoldierGuns ) is { } gun
			&& GameObject.GetPrefab( Loadouts.PrefabPath( mount.Ident, gun ) ) is { } prefab )
			soldier.WeaponChoices = [prefab];
	}
}
