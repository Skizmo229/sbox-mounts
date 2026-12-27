using System;

namespace Source1.Mcv;

/// <summary>
/// Tells who is on which side: players by the uniform that they wear or the loadout that they carry, the game's soldiers and zombies, and
/// any character with <see cref="ICaptureTeam"/>. A player with neither uniform nor loadout is neutral.
/// </summary>
[Hide]
public sealed class Teams : Component
{
	/// <summary>
	/// The sides of the game's wars, which a flag can belong to. Nested in a component because the engine only sends types that it knows to
	/// other players, among them the public types of components.
	/// </summary>
	public enum FlagSide
	{
		Neutral,
		US,
		VC,
		Zombies,
		/// <summary>Second World War. They fight all other sides.</summary>
		German,
		/// <summary>Second World War. They fight the Germans, and are at peace with both sides of the war in Vietnam.</summary>
		Soviet
	}

	/// <summary>Whether two sides leave each other and each other's flags alone.</summary>
	internal static bool AreAtPeace( FlagSide one, FlagSide other ) => one == other
		|| one == FlagSide.Soviet && other is FlagSide.US or FlagSide.VC
		|| other == FlagSide.Soviet && one is FlagSide.US or FlagSide.VC;

	public static Color GetTeamColor( FlagSide side ) => side switch
	{
		FlagSide.US => new Color( 0.35f, 0.6f, 1f ),
		FlagSide.VC => new Color( 1f, 0.3f, 0.25f ),
		FlagSide.Zombies => new Color( 0.55f, 0.85f, 0.3f ),
		FlagSide.German => new Color( 0.72f, 0.74f, 0.55f ),
		FlagSide.Soviet => new Color( 1f, 0.55f, 0.2f ),
		_ => new Color( 0.85f, 0.85f, 0.85f )
	};

	public static string GetTeamName( FlagSide side ) => side switch
	{
		FlagSide.US => "US",
		FlagSide.VC => "Viet Cong",
		FlagSide.Zombies => "Zombies",
		FlagSide.German => "Germans",
		FlagSide.Soviet => "Soviets",
		_ => "no one"
	};

	/// <summary>The side that someone captures flags for. Null for animals, characters of other games, and the dead.</summary>
	public static FlagSide? GetCaptureTeam( GameObject go ) =>
		go.IsValid() && Npcs.HealthOf( go ) is { Health: > 0 } ? GetTeam( go ) : null;

	/// <summary>The side of someone alive or dead, or null for none.</summary>
	internal static FlagSide? GetTeam( GameObject go )
	{
		if ( !go.IsValid() ) return null;
		if ( go.Components.Get<ICaptureTeam>( FindMode.EnabledInSelf ) is { } own ) return Parse( own.CaptureTeam );
		if ( go.GetComponent<PlayerController>() is { } player ) return GetPlayerTeam( player );
		return go.GetComponent<ITeamMember>()?.Team;
	}

	internal static FlagSide GetPlayerTeam( PlayerController player ) => player.GetComponent<ITeamMember>()?.Team ?? FlagSide.Neutral;

	static FlagSide? Parse( string team ) => team?.Trim().ToLowerInvariant() switch
	{
		"us" or "usa" or "american" => FlagSide.US,
		"vc" or "viet cong" or "vietnamese" or "nva" => FlagSide.VC,
		"zombie" or "zombies" => FlagSide.Zombies,
		"german" or "germans" or "germany" => FlagSide.German,
		"soviet" or "soviets" or "ussr" => FlagSide.Soviet,
		_ => null
	};

	/// <summary>Everyone who may be on a side.</summary>
	internal static IEnumerable<GameObject> FindMembers( Scene scene ) => scene.GetAllComponents<PlayerController>()
		.Select( x => x.GameObject )
		.Concat( scene.GetAllComponents<ITeamMember>().OfType<Component>().Select( x => x.GameObject ) )
		.Concat( scene.GetAllComponents<ICaptureTeam>().OfType<Component>().Select( x => x.GameObject ) )
		.Distinct();
}

/// <summary>Lets any component say which side its character captures flags for, before all other rules of <see cref="Teams"/>.</summary>
public interface ICaptureTeam
{
	/// <summary>"US", "VC", "German", "Soviet" or "Zombies", or null for a character that can't capture flags.</summary>
	string CaptureTeam { get; }
}

/// <summary>
/// Someone on a side: Soldier and Zombie (Npcs), and PlayerSoldier (Objects) for a player's uniform and loadout. For <see cref="Teams"/>.
/// </summary>
internal interface ITeamMember
{
	Teams.FlagSide? Team { get; }
}
