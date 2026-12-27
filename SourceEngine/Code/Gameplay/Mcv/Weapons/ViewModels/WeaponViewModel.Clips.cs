using System;

namespace Source1.Mcv;

/// <summary>Which of a view model's clips play for a weapon. The names in capitals are activities of the game's models.</summary>
public sealed partial class WeaponViewModel
{
	/// <summary>For blades, supplies and mines, firing all barrels of a gun at once, and the end of a flamethrower's burst.</summary>
	static readonly string[] ActionActivities =
	[
		"ACT_VM_SLASH", "ACT_VM_STAB", "ACT_VM_MISSCENTER", "ACT_VM_MISSCENTER1", "ACT_VM_MISSCENTER2", "ACT_VM_HITCENTER",
		"ACT_VM_SECONDARYATTACK", "ACT_VM_GIVE", "ACT_VM_SELF", "ACT_VM_PLACEMINE", "ACT_VM_PLACESTICK", "ACT_VM_RECOIL1", "ACT_VM_RECOIL2"
	];

	/// <summary>For drawing a tool or a fist back for a heavy swing, and for throwing knives and boxes.</summary>
	static readonly string[] WindUpActivities =
	[
		"ACT_VM_FISTS_CHARGE_START", "ACT_VM_FISTS_CHARGE_LOOP", "ACT_VM_FISTS_CHARGE_END",
		"ACT_VM_THROW", "ACT_VM_THROW_START", "ACT_VM_THROW_LOOP", "ACT_VM_THROW_END"
	];

	/// <summary>For what a gun's holder does besides ordinary shots and reloads.</summary>
	static readonly string[] HandlingActivities =
	[
		"ACT_VM_BASH", "ACT_VM_BASH_BAYONET", "ACT_VM_BAYONET_EQUIP", "ACT_VM_BAYONET_UNEQUIP",
		"ACT_VM_FIREMODE", "ACT_VM_FIREMODE1", "ACT_VM_FIREMODE2", "ACT_VM_FIREMODE_DEPLOY",
		"ACT_VM_PRIMARYATTACK1", "ACT_VM_PRIMARYATTACK2",
		"ACT_VM_IDLETONEARWALL", "ACT_VM_NEARWALL", "ACT_VM_NEARWALLTOIDLE",
		"ACT_VM_IDLETODEPLOY", "ACT_VM_DEPLOY", "ACT_VM_RELOAD_DEPLOYED", "ACT_VM_RELOADEMPTY_DEPLOYED", "ACT_VM_DEPLOYTOIDLE",
		// For a pair of guns. The secondary ones are for the left gun, or for both guns in a reload.
		"ACT_VM_PRIMARYSHOOTLAST", "ACT_VM_SECONDARYSHOOTLAST", "ACT_VM_SECONDARYATTACK2", "ACT_VM_SECONDARY_RELOAD",
		"ACT_VM_SECONDARY_RELOADEMPTY"
	];

	/// <summary>Shots of the only gun, or of the right one of a pair.</summary>
	SourceModelSequenceData[] _shotClips = [];
	SourceModelSequenceData[] _leftShotClips = [];
	SourceModelSequenceData[] _bipodShotClips = [];
	/// <summary>The set to look up in place of <see cref="ClipSet"/>, while the clips for a rifle's grenade are resolved.</summary>
	ClipSets? _resolvingSet;
	/// <summary>The clips of a rifle in grenade mode, or null for any other weapon.</summary>
	WeaponClips _grenadeClips;
	bool _keepsBoltOpen;

	internal override bool UsesAdditiveActions => true;
	internal override bool PumpSetsFireRate => false;
	private protected override bool EmptyReloadFillsMagazine => true;
	// A rifle that has clips of its own for its last round leaves the bolt for the reload.
	private protected override bool PumpsAfterShot => HeldWeapon is not { UsesPrimaryClip: true, Clip1: 0 } || !_keepsBoltOpen;

	internal override AnimationPlayer CreatePlayer( ModelSequences sequences, string idle ) =>
		new() { UseBlendGrids = true, UseActionGrids = true };

	internal override SourceModelSequenceData[] ActionVariants( ModelSequences lookup, ModelClips clips, string name ) =>
		FindMaskedAction( lookup, name ) is { } part ? [part] : base.ActionVariants( lookup, clips, name );

	/// <summary>The clip for an activity among a model's sequences, or null.</summary>
	internal static string FindClip( ModelSequences sequences, string activity ) =>
		sequences.FindActivity( activity ) ?? sequences.FindGesture( activity );

	/// <summary>The clip for an activity in a weapon's view model. Null if it has none or the weapon isn't set up yet.</summary>
	internal static string FindClip( Weapon weapon, string activity ) =>
		weapon.Setup.ViewModel is { } model ? FindClip( ModelSequences.Of( model ), activity ) : null;

	/// <summary>The clips that the shared code doesn't know. Also finds the clips for shots.</summary>
	protected override IEnumerable<(string Name, bool Loop)> InteractionClips( ModelSequences sequences )
	{
		_keepsBoltOpen = sequences.FindGesture( "ACT_VM_SHOOTLAST" ) is not null
			|| sequences.FindActivity( "ACT_VM_SHOTGUN_RELOADEMPTY_START" ) is not null;

		SourceModelSequenceData[] FindShotClips( string activity ) => ClipSet != ClipSets.Standard ? [] : sequences.WithActivity( activity )
			.Where( s => s.Delta && Renderer.Model.AnimationClips().ContainsKey( s.Name ) ).ToArray();
		_shotClips = FindShotClips( "ACT_VM_PRIMARYATTACK" );
		_leftShotClips = HeldWeapon is Firearm { IsPair: true } ? FindShotClips( "ACT_VM_SECONDARYATTACK" ) : [];
		_bipodShotClips = FindShotClips( "ACT_VM_DEPLOYSHOOT" );

		var firstDraw = HeldWeapon is Firearm { PlaysFirstDraw: true } or Melee { PlaysFirstDraw: true } ? FirstDraw.Activity : "";
		return
		[
			.. _shotClips.Concat( _leftShotClips ).Concat( _bipodShotClips ).Select( shot => (shot.Name, false) ),
			.. ActionActivities.Select( activity => (FindClip( sequences, activity ), false) ),
			(FindClip( sequences, firstDraw ), false),
			.. HeldWeapon is Melee
				? WindUpActivities.Select( activity => (FindClip( sequences, activity ), activity.EndsWith( "_LOOP" )) )
				: [],
			.. HandlingClips( sequences )
		];
	}

	/// <summary>The clips for <see cref="HandlingActivities"/>. None for weapons that aren't guns.</summary>
	IEnumerable<(string Name, bool Loop)> HandlingClips( ModelSequences sequences )
	{
		if ( HeldWeapon is not Firearm gun ) return [];
		string[] switches = gun.GrenadeScriptName is not null ? ["ACT_VM_IDLETOGL", "ACT_VM_GLTOIDLE"] : [];
		// Clips with the launcher under the barrel in hand end in _GL. A rifle that switches to its launcher and back plays both sets.
		string[] suffixes = [""];
		if ( ClipSet == ClipSets.Underbarrel ) suffixes = ["_GL"];
		else if ( gun is { GrenadeScriptName: not null, GrenadeClipSet: ClipSets.Underbarrel } ) suffixes = ["", "_GL"];
		return
		[
			.. switches.Select( activity => (FindClip( sequences, activity ), false) ),
			.. suffixes.SelectMany( suffix => HandlingActivities.Select( activity =>
				(FindClip( sequences, activity + suffix ), activity is "ACT_VM_NEARWALL" or "ACT_VM_DEPLOY") ) )
		];
	}

	/// <summary>
	/// The pose under an additive clip, where that isn't the idle: a gun on its bipod shoots over its resting pose, and a rifle in grenade
	/// mode over the idle for that.
	/// </summary>
	internal override string GetActionBase( ModelSequences sequences, string clip )
	{
		if ( _bipodShotClips.Any( shot => shot.Name == clip ) ) return FindClip( sequences, "ACT_VM_DEPLOY" );
		return _grenadeClips is not null && (clip == _grenadeClips.Fire || clip == _grenadeClips.Reload) ? _grenadeClips.Idle : null;
	}

	/// <summary>The next shot's clip in the gun's current mode, at random if there are several, or null for the shared code's.</summary>
	internal string PickShotClip( Firearm gun ) => gun switch
	{
		{ GrenadeMode: true } => null,
		{ IsPair: true } => PickPairShotClip( gun ),
		{ BipodDown: true } when _bipodShotClips.Length > 0 => PickSequence( _bipodShotClips ),
		{ FireMode: FireModes.DoubleAction } => gun.FindClip( "ACT_VM_PRIMARYATTACK2" ),
		{ FireMode: FireModes.Fanning } => gun.FindClip( "ACT_VM_PRIMARYATTACK1" ),
		_ => _shotClips.Length > 1 ? PickSequence( _shotClips ) : null
	};

	string PickPairShotClip( Firearm gun )
	{
		var hand = gun.LeftGunFired ? "ACT_VM_SECONDARY" : "ACT_VM_PRIMARY";
		if ( gun.FireMode == FireModes.DoubleAction && gun.FindClip( hand + "ATTACK2" ) is { } slow ) return slow;
		if ( Firearm.RoundsInGun( gun.Clip1, gun.LeftGunFired ) == 0 && gun.FindClip( hand + "SHOOTLAST" ) is { } last ) return last;
		var shots = gun.LeftGunFired ? _leftShotClips : _shotClips;
		return shots.Length > 0 ? PickSequence( shots ) : null;
	}

	internal override WeaponClips ResolveAlternateModeClips( Model model )
	{
		_grenadeClips = null;
		if ( HeldWeapon is not Firearm { GrenadeScriptName: not null } gun ) return null;
		_resolvingSet = gun.GrenadeClipSet;
		_grenadeClips = WeaponClips.Resolve( model, this );
		_resolvingSet = null;
		return _grenadeClips;
	}

	/// <summary>Finds the clips that this game's view models name differently from what the shared code expects.</summary>
	internal override WeaponClips ConfigureClips( Model model, WeaponClips clips )
	{
		var lookup = ModelSequences.Of( model );
		string Clip( string activity, string fallback = null ) => WeaponViewModel.FindClip( lookup, activity ) ?? fallback;
		var set = _resolvingSet ?? ClipSet;

		if ( set == ClipSets.Underbarrel )
			return new()
			{
				Idle = Clip( "ACT_VM_GL", clips.Idle ),
				Draw = Clip( "ACT_VM_GL_DRAW", clips.Draw ),
				Fire = Clip( "ACT_VM_SECONDARYATTACK" ),
				Reload = Clip( "ACT_VM_RELOAD_SECONDARY", clips.Reload )
			};
		if ( set == ClipSets.RifleGrenade )
			return new()
			{
				Idle = Clip( "ACT_VM_GRENADE", clips.Idle ),
				Draw = Clip( "ACT_VM_GRENADE_DRAW", clips.Draw ),
				EmptyDraw = Clip( "ACT_VM_GRENADE_DRAW_EMPTY" ),
				Fire = Clip( "ACT_VM_GRENADE_SHOOT" ),
				Reload = Clip( "ACT_VM_GRENADE_RELOAD", clips.Reload )
			};

		var fire = Clip( "ACT_VM_PRIMARYATTACK", clips.Fire );
		clips = clips with
		{
			Fire = clips.Throws ? clips.Fire : fire,
			Recoil = [],
			LastShot = Clip( "ACT_VM_SHOOTLAST", clips.LastShot ),
			EmptyDraw = Clip( "ACT_VM_EMPTY_DRAW" ),
			Pump = Clip( "ACT_VM_BOLTPULL" )
		};
		if ( !clips.Incremental ) return clips;

		var insert = Clip( "ACT_VM_SHOTGUN_RELOAD", clips.ReloadInsert );
		var closing = Clip( "ACT_SHOTGUN_RELOAD_FINISH" );
		return clips with
		{
			ReloadInsert = insert,
			ReloadEnd = closing,
			// The reload of an empty tube starts and ends differently, to leave a round in the chamber.
			EmptyTube = (Clip( "ACT_VM_SHOTGUN_RELOADEMPTY_START", clips.Reload ), insert, Clip( "ACT_SHOTGUN_PUMP", closing )),
			EmptyReload = UsesStripperClips( lookup, Parts ) ? clips.EmptyReload : null
		};
	}

	/// <summary>Bolt-action rifles load an empty magazine from a stripper clip, unless a scope is mounted above the magazine.</summary>
	static bool UsesStripperClips( ModelSequences lookup, Dictionary<string, int> parts )
	{
		// The first choice of the scope's bodygroup is the mounted scope.
		var hasScope = parts?.TryGetValue( "scope", out var scope ) == true && scope == 0;
		return !hasScope && lookup.FindActivity( "ACT_VM_SHOTGUN_RELOAD" ) is not null
			&& lookup.FindActivity( "ACT_VM_RELOADEMPTY" ) is not null;
	}
}
