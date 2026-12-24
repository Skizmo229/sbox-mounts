using System;

namespace Source1.Mcv;

/// <summary>
/// Lets any character say which side it captures flags for, instead of the rules in <see cref="Teams.SideOf"/>.
/// Return "US", "VC", "German", "Soviet" or "Zombies", or null for one that doesn't count.
/// </summary>
public interface ICaptureTeam
{
	string CaptureTeam { get; }
}

/// <summary>One of the game's own people, or a player's uniform, that says which side they are on, or null for none.</summary>
internal interface ITeamMember
{
	Teams.FlagSide? Team { get; }
}

/// <summary>Who is on which side: the players, by what they wear or picked, the game's soldiers and zombies, and whoever says so.</summary>
[Hide]
public sealed class Teams : Component
{
	/// <summary>The sides of the game's wars, which a flag can belong to. It's in here because the engine only sends other players a type that it knows, such as a public one of a component.</summary>
	public enum FlagSide
	{
		Neutral,
		US,
		VC,
		Zombies,
		/// <summary>The one army of the Second World War that fights all the others.</summary>
		German,
		/// <summary>Fight the Germans, and are at peace with both sides of the war in Vietnam.</summary>
		Soviet
	}

	/// <summary>Whether two sides leave each other alone, and the flags that the other holds.</summary>
	internal static bool AtPeace( FlagSide one, FlagSide other ) => one == other
		|| one == FlagSide.Soviet && other is FlagSide.US or FlagSide.VC || other == FlagSide.Soviet && one is FlagSide.US or FlagSide.VC;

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

	static FlagSide? Parse( string team ) => team?.Trim().ToLowerInvariant() switch
	{
		"us" or "usa" or "american" => FlagSide.US,
		"vc" or "viet cong" or "vietnamese" or "nva" => FlagSide.VC,
		"zombie" or "zombies" => FlagSide.Zombies,
		"german" or "germans" or "germany" => FlagSide.German,
		"soviet" or "soviets" or "ussr" => FlagSide.Soviet,
		_ => null
	};

	/// <summary>The side someone captures for, or null for anyone who doesn't: animals, other games' characters, the dead.</summary>
	public static FlagSide? SideOf( GameObject go ) => go.IsValid() && Npcs.HealthOf( go ) is { Health: > 0 } ? TeamOf( go ) : null;

	/// <summary>The side someone belongs to, alive or dead.</summary>
	internal static FlagSide? TeamOf( GameObject go )
	{
		if ( !go.IsValid() ) return null;
		if ( go.Components.Get<ICaptureTeam>( FindMode.EnabledInSelf ) is { } own ) return Parse( own.CaptureTeam );
		if ( go.GetComponent<PlayerController>() is { } player ) return OfPlayer( player );
		return go.GetComponent<ITeamMember>()?.Team;
	}

	/// <summary>Everyone who might count, once each.</summary>
	internal static IEnumerable<GameObject> People( Scene scene ) => scene.GetAllComponents<PlayerController>().Select( x => x.GameObject )
		.Concat( scene.GetAllComponents<ITeamMember>().OfType<Component>().Select( x => x.GameObject ) )
		.Concat( scene.GetAllComponents<ICaptureTeam>().OfType<Component>().Select( x => x.GameObject ) )
		.Distinct();

	// Players pick a side with mcv_team. The host reads its own; every other machine tells the host what its says.
	static readonly Dictionary<Guid, FlagSide> _chosen = [];
	static (Guid Host, string Team) _sent;

	/// <summary>Lets the host know which side this machine's player is on, when it doesn't yet.</summary>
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
		if ( owner is null || owner == Connection.Local ) return Parse( PlayerTeam ) is FlagSide.VC ? FlagSide.VC : FlagSide.US;
		return _chosen.TryGetValue( owner.Id, out var side ) ? side : FlagSide.US;
	}

	[Rpc.Host]
	static void Choose( string team )
	{
		if ( Rpc.Caller is { } caller ) _chosen[caller.Id] = Parse( team ) is FlagSide.VC ? FlagSide.VC : FlagSide.US;
	}
}
