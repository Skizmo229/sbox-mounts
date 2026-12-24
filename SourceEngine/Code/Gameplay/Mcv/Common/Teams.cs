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
/// Says which side someone is on. Implemented by Soldier and Zombie (Npcs) and by the uniform of a player, PlayerSoldier (Objects), and
/// asked for by <see cref="Teams"/> and Soldier (Npcs).
/// </summary>
internal interface ITeamMember
{
	/// <summary>The side, or null for none.</summary>
	Teams.FlagSide? Team { get; }
}

/// <summary>
/// Tells who is on which side: players by the uniform they wear or the side they picked, the game's soldiers and zombies, and any character
/// with <see cref="ICaptureTeam"/>.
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

	[ConVar( "mcv_team", ConVarFlags.Saved, Help = "The side you capture Military Conflict: Vietnam flags for: us or vc." )]
	public static string PlayerTeam { get; set; } = "us";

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

	// Players pick a side with mcv_team. The host reads its own setting, and every other machine sends its setting to the host.

	/// <summary>On the host: the side that each other player picked, by their connection.</summary>
	static readonly Dictionary<Guid, FlagSide> _chosen = [];
	/// <summary>On other machines: the setting that was last sent, and the host that it was sent to.</summary>
	static (Guid Host, string Team) _sent;

	/// <summary>Tells the host which side this machine's player picked, unless the host already knows.</summary>
	internal static void TellHost()
	{
		if ( Networking.IsHost || Connection.Host is not { } host || _sent == (host.Id, PlayerTeam) ) return;
		_sent = (host.Id, PlayerTeam);
		Choose( PlayerTeam );
	}

	/// <summary>The side a player is on: that of the uniform they wear, or else the one they picked.</summary>
	internal static FlagSide OfPlayer( PlayerController player )
	{
		if ( player.GetComponent<ITeamMember>()?.Team is { } worn ) return worn;
		var owner = player.Network.Owner;
		if ( owner is null || owner == Connection.Local ) return PlayersSide( PlayerTeam );
		return _chosen.TryGetValue( owner.Id, out var side ) ? side : FlagSide.US;
	}

	/// <summary>The side that a player's mcv_team stands for: the VC, or the US for anything else.</summary>
	static FlagSide PlayersSide( string team ) => Parse( team ) is FlagSide.VC ? FlagSide.VC : FlagSide.US;

	[Rpc.Host]
	static void Choose( string team )
	{
		if ( Rpc.Caller is { } caller ) _chosen[caller.Id] = PlayersSide( team );
	}
}
