using System;

namespace Source1.Mcv;

/// <summary>Shows the rounds that are left in a weapon, where its view model has bodygroups or poses for them.</summary>
public sealed partial class WeaponViewModel
{
	/// <summary>The bodygroups that are rounds, counted from 1.</summary>
	(string Name, int Round)[] _roundParts = [];

	void FindRoundParts( Model model ) => _roundParts =
	[
		.. model.Parts.All.Select( part => (part.Name, Round: ParseRoundNumber( part.Name )) ).Where( part => part.Round > 0 )
	];

	/// <summary>The number of the round that a bodygroup is, such as 3 for bullet3, or 0 for any other bodygroup.</summary>
	static int ParseRoundNumber( string part )
	{
		const string prefix = "bullet";
		if ( !part.StartsWith( prefix, StringComparison.OrdinalIgnoreCase ) ) return 0;
		return int.TryParse( part.AsSpan( prefix.Length ), out var round ) ? round : 0;
	}

	/// <summary>Shows the rounds and the grenade in the weapon, where its model has bodygroups or poses for them.</summary>
	void ShowLoadedRounds( Weapon weapon )
	{
		// During a reload, events in its clip move the rounds. In grenade mode Clip1 counts grenades, so the magazine stays as it was.
		if ( weapon is { UsesPrimaryClip: true, IsReloading: false } and not Firearm { GrenadeMode: true } )
			ShowRounds( weapon, weapon.Clip1 );
		// In a launcher's reload the hand brings the next round, but only some clips have an event that shows it. For the others, such as
		// the bazooka's, it shows from the start. Otherwise it would stay hidden until the reload is over.
		else if ( weapon is Launcher { IsReloading: true } && !HasPartEvents( Current ) )
			ShowBelt( Math.Min( weapon.Clip1 + weapon.Ammo1, weapon.PrimaryClipSize ) );

		if ( ClipSet == ClipSets.RifleGrenade ) SetPart( "grenade", weapon is { Clip1: 0, IsReloading: false } ? 0 : 1 );
		else if ( weapon is Firearm { GrenadeScriptName: not null, GrenadeClipSet: ClipSets.RifleGrenade } gun )
		{
			SetPart( "mount", gun.GrenadeMode ? 1 : 0 );
			SetPart( "grenade", gun.GrenadeMode && gun is not { Clip1: 0, IsReloading: false } ? 1 : 0 );
		}
	}

	/// <summary>Whether a clip has events that set bodygroups.</summary>
	bool HasPartEvents( string clip )
	{
		if ( clip is null || Renderer?.Model is not { } model ) return false;
		return ModelSequences.Of( model ).Get( clip )?.Events
			.Any( e => e.Name?.StartsWith( "AE_CL_BODYGROUP", StringComparison.Ordinal ) == true ) == true;
	}

	void ShowRounds( Weapon weapon, int rounds )
	{
		SetAmmoFraction( "ammo_fraction", weapon, rounds );
		SetAmmoFraction( "ammo_fraction1", weapon, rounds );
		SetAmmoFraction( "ammo_fraction2", weapon, rounds );
		// With one round left, one gun of a pair is empty and has its slide back. The pose for that is at a third.
		_poseParameters["empty"] = rounds == 0 ? 1 : rounds == 1 && weapon is Firearm { IsPair: true } ? 1 / 3f : 0;
		ShowBelt( rounds );
	}

	void SetAmmoFraction( string parameter, Weapon weapon, int rounds )
	{
		if ( weapon.PrimaryClipSize <= 0 ) return;
		// The guns of a pair share the weapon's count of rounds. A parameter that ends in 1 is for the right gun, and in 2 for the left
		// one, each with half of the pair's rounds.
		var shown = rounds;
		if ( parameter.EndsWith( '1' ) ) shown = Firearm.RoundsInGun( rounds, false ) * 2;
		else if ( parameter.EndsWith( '2' ) ) shown = Firearm.RoundsInGun( rounds, true ) * 2;
		_poseParameters[parameter] = Math.Clamp( (float)shown / weapon.PrimaryClipSize, 0, 1 );
	}

	/// <summary>Shows rounds of a belt, or rockets. The first choice of their bodygroups is the round, and the second is nothing.</summary>
	void ShowBelt( int rounds )
	{
		foreach ( var (name, round) in _roundParts ) Renderer.SetBodyGroup( name, rounds >= round ? 0 : 1 );
	}
}
