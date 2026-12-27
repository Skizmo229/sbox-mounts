namespace Source1.Mcv;

/// <summary>
/// The settings of the creeping barrage. The defaults are those of the game's mortar strike: the first shell is dropped 6 s after the call,
/// and each further one a step farther along the caller's line of sight, scattered by up to 0.7 of a step along each axis.
/// </summary>
public sealed partial class Strike
{
	const ConVarFlags SettingFlags = ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting;

	[Group( "Military Conflict: Vietnam" ), Range( 1, 30 ), Step( 1 )]
	[ConVar( "mcv_barrage_shells", SettingFlags, Help = "Shells in a creeping barrage." )]
	public static int BarrageShells { get; set; } = 7;

	[Group( "Military Conflict: Vietnam" ), Range( 0, 2000 ), Step( 1 )]
	[ConVar( "mcv_barrage_step", SettingFlags,
		Help = "Units each creeping barrage shell lands beyond the one before, along the caller's line of sight." )]
	public static float BarrageStep { get; set; } = 384;

	[Group( "Military Conflict: Vietnam" ), Range( 0, 1000 ), Step( 0.1f )]
	[ConVar( "mcv_barrage_spread", SettingFlags,
		Help = "Units a creeping barrage shell may land to either side of, and before or past, its step." )]
	public static float BarrageSpread { get; set; } = 268.8f;

	[Group( "Military Conflict: Vietnam" ), Range( 0, 30 ), Step( 0.1f )]
	[ConVar( "mcv_barrage_delay", SettingFlags, Help = "Seconds from the call to the creeping barrage's first shell." )]
	public static float BarrageDelay { get; set; } = 6;

	[Group( "Military Conflict: Vietnam" ), Range( 0, 5 ), Step( 0.05f )]
	[ConVar( "mcv_barrage_gap_min", SettingFlags, Help = "Fewest seconds between creeping barrage shells." )]
	public static float BarrageGapMin { get; set; } = 0.4f;

	[Group( "Military Conflict: Vietnam" ), Range( 0, 5 ), Step( 0.05f )]
	[ConVar( "mcv_barrage_gap_max", SettingFlags, Help = "Most seconds between creeping barrage shells." )]
	public static float BarrageGapMax { get; set; } = 0.6f;

	[Group( "Military Conflict: Vietnam" ), Range( 0, 1000 ), Step( 1 )]
	[ConVar( "mcv_barrage_damage", SettingFlags, Help = "Damage at the center of a creeping barrage shell's blast." )]
	public static float BarrageDamage { get; set; } = 125;

	[Group( "Military Conflict: Vietnam" ), Range( 0, 2000 ), Step( 1 )]
	[ConVar( "mcv_barrage_radius", SettingFlags, Help = "Radius in units of a creeping barrage shell's blast." )]
	public static float BarrageRadius { get; set; } = 384;
}
