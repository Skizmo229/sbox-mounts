using System;

namespace Source1.Mcv;

/// <summary>
/// What sets the kinds of <see cref="Strike"/> apart. The numbers and names come from the game's own table of strikes (server.dll), and
/// those of the barrage from the settings that have the table's numbers as their defaults.
/// </summary>
readonly struct StrikeProfile
{
	internal string Title { get; init; }
	internal string KillIconName { get; init; }
	internal string RadioCallSound { get; init; }

	/// <summary>Seconds from the call until the first round is dropped.</summary>
	internal float FirstRoundDelay { get; init; } = 6;
	internal int RoundCount { get; init; } = 1;
	/// <summary>
	/// The time between two rounds is a random number of seconds between this and <see cref="MaxInterval"/>, plus whatever part of it
	/// exceeds 0.99 s.
	/// </summary>
	internal float MinInterval { get; init; }
	internal float MaxInterval { get; init; }
	/// <summary>How far a round may land from its mark along each axis.</summary>
	internal float Scatter { get; init; }

	internal float Damage { get; init; }
	internal float Radius { get; init; }
	/// <summary>As in <see cref="BlastEffects.FindParticle"/>.</summary>
	internal string ExplosionType { get; init; }
	/// <summary>Null for the default one.</summary>
	internal string ExplosionSound { get; init; }
	internal bool Ignites { get; init; }
	/// <summary>How far the blast shakes the view, as a multiple of its radius.</summary>
	internal float ShakeReach { get; init; }

	public StrikeProfile() { }

	internal static StrikeProfile Get( Strike.Kinds kind ) => kind switch
	{
		Strike.Kinds.Napalm => new()
		{
			Title = "Napalm Strike",
			KillIconName = KillIcon.Napalm,
			RadioCallSound = "NapalmStrike.Incoming",
			Damage = 175,
			Radius = 384,
			ExplosionType = "napamstrike_main",
			Ignites = true,
			ShakeReach = 4
		},
		Strike.Kinds.Phosphorus => new()
		{
			Title = "Phosphorus Strike",
			KillIconName = KillIcon.Phosphorus,
			RadioCallSound = "PhosphorusStrike.Incoming",
			Damage = 175,
			Radius = 384,
			ExplosionType = "phosphorus",
			ExplosionSound = "PhosphorusStrike.PhosphorusBombExplode",
			Ignites = true,
			ShakeReach = 3
		},
		Strike.Kinds.Barrage => new()
		{
			Title = "Creeping Barrage Strike",
			KillIconName = KillIcon.Barrage,
			RadioCallSound = "BarrageStrike.Incoming",
			FirstRoundDelay = Math.Max( Strike.BarrageDelay, 0 ),
			RoundCount = Math.Max( Strike.BarrageShells, 1 ),
			MinInterval = Math.Max( Math.Min( Strike.BarrageGapMin, Strike.BarrageGapMax ), 0 ),
			MaxInterval = Math.Max( Math.Max( Strike.BarrageGapMin, Strike.BarrageGapMax ), 0 ),
			Scatter = Strike.BarrageSpread,
			Damage = Strike.BarrageDamage,
			Radius = Strike.BarrageRadius,
			ExplosionType = "mortarshell",
			ExplosionSound = "BarrageStrike.MortarStrikeExplode",
			ShakeReach = 1.7f
		},
		_ => new()
		{
			Title = "Artillery Strike",
			KillIconName = KillIcon.Artillery,
			RadioCallSound = "Airstrike.IncomingIntro",
			RoundCount = 5,
			MinInterval = 1.48f,
			MaxInterval = 2.02f,
			Scatter = 544,
			Damage = 150,
			Radius = 544,
			ExplosionType = "artillery",
			ShakeReach = 2
		}
	};
}
