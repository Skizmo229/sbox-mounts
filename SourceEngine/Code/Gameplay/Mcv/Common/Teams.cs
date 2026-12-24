using System;

namespace Source1.Mcv;

/// <summary>
/// Lets any character's component say which side the character captures flags for. This goes before the rules in
/// <see cref="Teams.SideOf"/>.
/// </summary>
public interface ICaptureTeam
{
	/// <summary>"US", "VC", "German", "Soviet" or "Zombies", or null for a character that can't capture flags.</summary>
	string CaptureTeam { get; }
}

/// <summary>
/// Says which side someone is on. Implemented by Soldier and Zombie (Npcs) and, for the uniform and the loadout of a player, by
/// PlayerSoldier (Objects). Asked for by <see cref="Teams"/>.
/// </summary>
internal interface ITeamMember
{
	/// <summary>The side, or null for none.</summary>
	Teams.FlagSide? Team { get; }
}

/// <summary>
/// Tells who is on which side: players by the uniform they wear or the loadout they carry, the game's soldiers and zombies, and any
/// character with <see cref="ICaptureTeam"/>. A player with neither uniform nor loadout is neutral.
/// </summary>
[Hide]
public sealed class Teams : Component
{
	/// <summary>
	/// The sides of the game's wars, which a flag can belong to. This type is inside a component because the engine only sends other
	/// players types that it knows, and it knows the public types of components.
	/// </summary>
	public enum FlagSide
	{
		Neutral,
		US,
		VC,
		Zombies,
		/// <summary>The Germans of the Second World War, who fight all the other sides.</summary>
		German,
		/// <summary>
		/// The Soviets of the Second World War, who fight the Germans and are at peace with both sides of the war in Vietnam.
		/// </summary>
		Soviet
	}

	/// <summary>Whether two sides leave each other and each other's flags alone.</summary>
	internal static bool AtPeace( FlagSide one, FlagSide other ) => one == other
		|| one == FlagSide.Soviet && other is FlagSide.US or FlagSide.VC
		|| other == FlagSide.Soviet && one is FlagSide.US or FlagSide.VC;

	public static Color ColorOf( FlagSide side ) => side switch
	{
		FlagSide.US => new Color( 0.35f, 0.6f, 1f ),
		FlagSide.VC => new Color( 1f, 0.3f, 0.25f ),
		FlagSide.Zombies => new Color( 0.55f, 0.85f, 0.3f ),
		FlagSide.German => new Color( 0.72f, 0.74f, 0.55f ),
		FlagSide.Soviet => new Color( 1f, 0.55f, 0.2f ),
		_ => new Color( 0.85f, 0.85f, 0.85f )
	};

	public static string NameOf( FlagSide side ) => side switch
	{
		FlagSide.US => "US",
		FlagSide.VC => "Viet Cong",
		FlagSide.Zombies => "Zombies",
		FlagSide.German => "Germans",
		FlagSide.Soviet => "Soviets",
		_ => "no one"
	};

	/// <summary>The side that a word stands for, or null if it stands for none.</summary>
	static FlagSide? Parse( string team ) => team?.Trim().ToLowerInvariant() switch
	{
		"us" or "usa" or "american" => FlagSide.US,
		"vc" or "viet cong" or "vietnamese" or "nva" => FlagSide.VC,
		"zombie" or "zombies" => FlagSide.Zombies,
		"german" or "germans" or "germany" => FlagSide.German,
		"soviet" or "soviets" or "ussr" => FlagSide.Soviet,
		_ => null
	};

	/// <summary>
	/// The side that someone captures flags for, or null for those who can't capture any: animals, characters of other games, and the dead.
	/// </summary>
	public static FlagSide? SideOf( GameObject go ) => go.IsValid() && Npcs.HealthOf( go ) is { Health: > 0 } ? TeamOf( go ) : null;

	/// <summary>The side that someone belongs to, alive or dead, or null for none.</summary>
	internal static FlagSide? TeamOf( GameObject go )
	{
		if ( !go.IsValid() ) return null;
		if ( go.Components.Get<ICaptureTeam>( FindMode.EnabledInSelf ) is { } own ) return Parse( own.CaptureTeam );
		if ( go.GetComponent<PlayerController>() is { } player ) return OfPlayer( player );
		return go.GetComponent<ITeamMember>()?.Team;
	}

	/// <summary>Everyone in a scene who may be on a side, once each.</summary>
	internal static IEnumerable<GameObject> People( Scene scene ) => scene.GetAllComponents<PlayerController>().Select( x => x.GameObject )
		.Concat( scene.GetAllComponents<ITeamMember>().OfType<Component>().Select( x => x.GameObject ) )
		.Concat( scene.GetAllComponents<ICaptureTeam>().OfType<Component>().Select( x => x.GameObject ) )
		.Distinct();

	/// <summary>The side a player is on by their uniform or loadout, or Neutral for a player with neither.</summary>
	internal static FlagSide OfPlayer( PlayerController player ) => player.GetComponent<ITeamMember>()?.Team ?? FlagSide.Neutral;
}
