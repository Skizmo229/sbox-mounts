using System;

namespace Source1.Mcv;

/// <summary>
/// Military Conflict: Vietnam's viewmodels. Every clip is made for the hip and for aiming, and the ironsight pose parameter blends the
/// two. The shots and the bolt pulls are additive clips, and walking and running are layers on the idle.
/// </summary>
public sealed class WeaponViewModel : ViewModel
{
	/// <summary>
	/// The sets of clips on one viewmodel. The weapon that is only a rifle grenade, or only the launcher under a barrel, has a second set
	/// of clips on the viewmodel of its rifle.
	/// </summary>
	public enum ClipSets { Standard, RifleGrenade, Underbarrel }
	/// <summary>Which set of the viewmodel's clips the weapon plays.</summary>
	[Property] public ClipSets ClipSet { get; set; }
	/// <summary>
	/// The choices that the weapon's script makes for the parts of the model. They are set on the prefab, so they are known before the
	/// weapon is set up.
	/// </summary>
	[Property] public Dictionary<string, int> Parts { get; set; } = [];

	/// <summary>How far the sights are up, from 0 at the hip to 1 at the eye.</summary>
	internal float Aim { get; set; }
	/// <summary>The speed that the walk layers show, in units a second.</summary>
	float _stride;
	/// <summary>The model that has been given its parts and skin, and the skin it has.</summary>
	Model _dressed;
	int _skin;
	/// <summary>The clips for shots: of the only gun or the right one of a pair, of the left one, and of a gun on its bipod.</summary>
	SourceModelSequenceData[] _shots = [], _leftShots = [], _restedShots = [];
	/// <summary>The pose parameters that rounds and clips set, by name.</summary>
	readonly Dictionary<string, float> _poses = new( StringComparer.OrdinalIgnoreCase );
	/// <summary>The parts of the model that are rounds, with their numbers: the first round's is 1.</summary>
	(string Name, int Round)[] _rounds = [];

	Weapon Holder => GetComponentInParent<Weapon>();

	internal override bool UsesAdditiveActions => true;
	internal override bool PumpSetsFireRate => false;
	private protected override bool EmptyReloadIsWhole => true;
	// A rifle that has clips of its own for its last round leaves the bolt for the reload.
	private protected override bool PumpsAfterShot => Holder is not { UsesPrimaryClip: true, Clip1: 0 } || !_keepsBoltOpen;
	bool _keepsBoltOpen;

	internal override AnimationPlayer CreatePlayer( ModelSequences sequences, string idle ) =>
		new() { UseBlendGrids = true, UseActionGrids = true };

	internal override SourceModelSequenceData[] ActionVariants( ModelSequences lookup, ModelClips clips, string name ) =>
		MaskedAction( lookup, name ) is { } part ? [part] : base.ActionVariants( lookup, clips, name );

	/// <summary>
	/// The clips that this viewmodel plays besides those the shared code knows, and whether each loops. Also finds the clips for shots.
	/// </summary>
	protected override IEnumerable<(string Name, bool Loop)> InteractionClips( ModelSequences sequences )
	{
		_keepsBoltOpen = sequences.FindGesture( "ACT_VM_SHOOTLAST" ) is not null
			|| sequences.FindActivity( "ACT_VM_SHOTGUN_RELOADEMPTY_START" ) is not null;

		SourceModelSequenceData[] Shots( string activity ) => ClipSet != ClipSets.Standard ? [] : sequences.WithActivity( activity )
			.Where( s => s.Delta && Renderer.Model.AnimationClips().ContainsKey( s.Name ) ).ToArray();
		_shots = Shots( "ACT_VM_PRIMARYATTACK" );
		_leftShots = Holder is Firearm { IsPair: true } ? Shots( "ACT_VM_SECONDARYATTACK" ) : [];
		_restedShots = Shots( "ACT_VM_DEPLOYSHOOT" );

		var firstDraw = Holder is Firearm { DrawsFirst: true } or Melee { DrawsFirst: true } ? FirstDraw.Activity : "";
		return
		[
			.. _shots.Concat( _leftShots ).Concat( _restedShots ).Select( shot => (shot.Name, false) ),
			.. Actions.Select( activity => (Clip( sequences, activity ), false) ),
			(Clip( sequences, firstDraw ), false),
			.. Holder is Melee ? WindUps.Select( activity => (Clip( sequences, activity ), activity.EndsWith( "_LOOP" )) ) : [],
			.. HandlingClips( sequences )
		];
	}

	/// <summary>
	/// The clips for what a gun's holder does besides shooting and reloading, and whether each loops. None for other weapons.
	/// </summary>
	IEnumerable<(string Name, bool Loop)> HandlingClips( ModelSequences sequences )
	{
		if ( Holder is not Firearm gun ) return [];
		string[] switches = gun.GrenadeScript is not null ? ["ACT_VM_IDLETOGL", "ACT_VM_GLTOIDLE"] : [];
		// The clips with a launcher under the barrel in hand end in _GL. A rifle that is set to its launcher and back plays both sets.
		string[] suffixes = [""];
		if ( ClipSet == ClipSets.Underbarrel ) suffixes = ["_GL"];
		else if ( gun is { GrenadeScript: not null, GrenadeClips: ClipSets.Underbarrel } ) suffixes = ["", "_GL"];
		return
		[
			.. switches.Select( activity => (Clip( sequences, activity ), false) ),
			.. suffixes.SelectMany( suffix => Handling.Select( activity =>
				(Clip( sequences, activity + suffix ), activity is "ACT_VM_NEARWALL" or "ACT_VM_DEPLOY") ) )
		];
	}

	/// <summary>
	/// The activities for using blades, supplies and mines, for firing all barrels of a gun at once, and for the end of a flamethrower's
	/// burst.
	/// </summary>
	static readonly string[] Actions =
	[
		"ACT_VM_SLASH", "ACT_VM_STAB", "ACT_VM_MISSCENTER", "ACT_VM_MISSCENTER1", "ACT_VM_MISSCENTER2", "ACT_VM_HITCENTER",
		"ACT_VM_SECONDARYATTACK", "ACT_VM_GIVE", "ACT_VM_SELF", "ACT_VM_PLACEMINE", "ACT_VM_PLACESTICK", "ACT_VM_RECOIL1", "ACT_VM_RECOIL2"
	];

	/// <summary>The activities for drawing a blade back, to swing it hard or to throw it.</summary>
	static readonly string[] WindUps = ["ACT_VM_FISTS_CHARGE_START", "ACT_VM_FISTS_CHARGE_LOOP", "ACT_VM_FISTS_CHARGE_END",
		"ACT_VM_THROW", "ACT_VM_THROW_START", "ACT_VM_THROW_LOOP", "ACT_VM_THROW_END"];

	/// <summary>The activities for what a gun's holder does besides shooting and reloading.</summary>
	static readonly string[] Handling = ["ACT_VM_BASH", "ACT_VM_BASH_BAYONET", "ACT_VM_BAYONET_EQUIP", "ACT_VM_BAYONET_UNEQUIP",
		"ACT_VM_FIREMODE", "ACT_VM_FIREMODE1", "ACT_VM_FIREMODE2", "ACT_VM_FIREMODE_DEPLOY",
		"ACT_VM_PRIMARYATTACK1", "ACT_VM_PRIMARYATTACK2",
		"ACT_VM_IDLETONEARWALL", "ACT_VM_NEARWALL", "ACT_VM_NEARWALLTOIDLE",
		"ACT_VM_IDLETODEPLOY", "ACT_VM_DEPLOY", "ACT_VM_RELOAD_DEPLOYED", "ACT_VM_RELOADEMPTY_DEPLOYED", "ACT_VM_DEPLOYTOIDLE",
		// For a pair of guns. The secondary ones are for the left gun, or for both guns in a reload.
		"ACT_VM_PRIMARYSHOOTLAST", "ACT_VM_SECONDARYSHOOTLAST", "ACT_VM_SECONDARYATTACK2", "ACT_VM_SECONDARY_RELOAD",
		"ACT_VM_SECONDARY_RELOADEMPTY"];

	/// <summary>
	/// The pose that an additive clip is made over, where that isn't the idle. A gun on its bipod shoots over the pose it rests in, and a
	/// rifle set to its grenade acts over the idle for that.
	/// </summary>
	internal override string ActionBaseFor( ModelSequences sequences, string clip )
	{
		if ( _restedShots.Any( shot => shot.Name == clip ) ) return Clip( sequences, "ACT_VM_DEPLOY" );
		return _switched is not null && (clip == _switched.Fire || clip == _switched.Reload) ? _switched.Idle : null;
	}

	/// <summary>The attachment that the last shot left from. The left gun of a pair has clips and a muzzle of its own.</summary>
	internal string Muzzle
	{
		get
		{
			if ( Holder is Firearm { IsPair: true } pair ) return pair.LeftFired ? "muzzle2" : "muzzle";
			var firesLauncher = Holder is Firearm { GrenadeMode: true, GrenadeClips: ClipSets.Underbarrel };
			if ( firesLauncher && HasAttachment( "muzzle2" ) ) return "muzzle2";
			return HasAttachment( MuzzleAttachment ) ? MuzzleAttachment : "muzzle";

			bool HasAttachment( string name ) => Renderer?.Model?.Attachments.Get( name ) is not null;
		}
	}

	/// <summary>The place in the world where the player sees the muzzle that the last shot left from.</summary>
	internal Vector3 MuzzlePosition =>
		Holder is Firearm { IsPair: true } && Renderer.GetAttachmentObject( Muzzle ) is { IsValid: true } port
			? DrawnPosition( port ) : WorldMuzzlePosition;

	/// <summary>The clip for an activity among a model's sequences, or null if it has none.</summary>
	internal static string Clip( ModelSequences sequences, string activity ) =>
		sequences.FindActivity( activity ) ?? sequences.FindGesture( activity );

	/// <summary>The clip for an activity in the viewmodel of a weapon, or null if it has none or the weapon isn't set up yet.</summary>
	internal static string Clip( Weapon weapon, string activity ) =>
		weapon.Setup.ViewModel is { } model ? Clip( ModelSequences.Of( model ), activity ) : null;

	/// <summary>
	/// The clip for the next shot, for how the gun is held and set. A gun has several for ordinary shots, and one of them is picked at
	/// random. Null leaves it to the shared code.
	/// </summary>
	internal string PickShot( Firearm gun ) => gun switch
	{
		{ GrenadeMode: true } => null,
		{ IsPair: true } => PickPairShot( gun ),
		{ BipodDown: true } when _restedShots.Length > 0 => PickSequence( _restedShots ),
		{ Mode: FireModes.DoubleAction } => gun.Clip( "ACT_VM_PRIMARYATTACK2" ),
		{ Mode: FireModes.Fanning } => gun.Clip( "ACT_VM_PRIMARYATTACK1" ),
		_ => _shots.Length > 1 ? PickSequence( _shots ) : null
	};

	string PickPairShot( Firearm gun )
	{
		var hand = gun.LeftFired ? "ACT_VM_SECONDARY" : "ACT_VM_PRIMARY";
		if ( gun.Mode == FireModes.DoubleAction && gun.Clip( hand + "ATTACK2" ) is { } slow ) return slow;
		if ( Firearm.RoundsIn( gun.Clip1, gun.LeftFired ) == 0 && gun.Clip( hand + "SHOOTLAST" ) is { } last ) return last;
		var shots = gun.LeftFired ? _leftShots : _shots;
		return shots.Length > 0 ? PickSequence( shots ) : null;
	}

	/// <summary>The set of clips that is being looked up, while that is the grenade's set of a rifle and not the weapon's own.</summary>
	ClipSets? _resolving;
	/// <summary>The clips of a rifle set to its grenade, or null for a weapon that has no such setting.</summary>
	WeaponClips _switched;

	internal override WeaponClips ResolveSwitchedClips( Model model )
	{
		_switched = null;
		if ( Holder is not Firearm { GrenadeScript: not null } gun ) return null;
		_resolving = gun.GrenadeClips;
		_switched = WeaponClips.Resolve( model, this );
		_resolving = null;
		return _switched;
	}

	/// <summary>Finds the clips that this game's viewmodels name differently from the shared code, for the set that is looked up.</summary>
	internal override WeaponClips ConfigureClips( Model model, WeaponClips clips )
	{
		var lookup = ModelSequences.Of( model );
		string Clip( string activity, string fallback = null ) => WeaponViewModel.Clip( lookup, activity ) ?? fallback;
		var set = _resolving ?? ClipSet;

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
			EmptyReload = LoadsWholeClips( lookup, Parts ) ? clips.EmptyReload : null
		};
	}

	/// <summary>
	/// Whether an empty magazine is loaded from a stripper clip. Bolt-action rifles do that unless a scope is mounted above the magazine.
	/// </summary>
	static bool LoadsWholeClips( ModelSequences lookup, Dictionary<string, int> parts )
	{
		// The first choice of the scope's part is the mounted scope.
		var hasScope = parts?.TryGetValue( "scope", out var scope ) == true && scope == 0;
		return !hasScope && lookup.FindActivity( "ACT_VM_SHOTGUN_RELOAD" ) is not null
			&& lookup.FindActivity( "ACT_VM_RELOADEMPTY" ) is not null;
	}

	/// <summary>Gives the weapon's model, once it has loaded, the parts and the skin that it has on this weapon.</summary>
	void DressWeapon( Model model, ScriptWeapon script )
	{
		_dressed = model;
		script.Dress( Renderer, (Holder as ISkinChoice)?.ChosenSkin );
		// A script's choices of parts are for its world model and its viewmodel alike, but the world model can have more choices. The
		// German and the Viet Cong shovels ask for the third and the second choice of a viewmodel that has one, and would draw nothing. The
		// game leaves a part as it was when it doesn't have the choice.
		foreach ( var part in model.Parts.All )
			if ( (uint)Renderer.GetBodyGroup( part.Index ) >= (uint)part.Choices.Count ) Renderer.SetBodyGroup( part.Index, 0 );
		_skin = (Holder as ISkinChoice)?.ChosenSkin ?? script.Skin;
		_rounds = [.. model.Parts.All.Select( part => (part.Name, Round: RoundOf( part.Name )) ).Where( part => part.Round > 0 )];
		if ( script.Parts.Count == 0 && ClipSet == ClipSets.RifleGrenade )
			foreach ( var part in (string[])["mount", "grenade"] ) SetPart( part, 1 );
		if ( Holder is Firearm { BayonetFixed: true } ) SetPart( "bayonet", 1 );
		// How far a revolver's hammer is cocked goes by the fire mode. When the player changes the mode, an event in the clip moves the
		// hammer.
		_poses["revolver_firemode_pose"] = (Holder as Firearm)?.Mode switch
		{
			FireModes.Fanning => 1,
			FireModes.DoubleAction => 0.5f,
			_ => 0
		};
	}

	/// <summary>The number of the round that a part of the model is, such as 3 for bullet3, or 0 for any other part.</summary>
	static int RoundOf( string part )
	{
		const string prefix = "bullet";
		if ( !part.StartsWith( prefix, StringComparison.OrdinalIgnoreCase ) ) return 0;
		return int.TryParse( part.AsSpan( prefix.Length ), out var round ) ? round : 0;
	}

	protected override void OnUpdate()
	{
		if ( Renderer?.Model is { } model && model != _dressed && Holder is { Setup.Data: ScriptWeapon script } )
			DressWeapon( model, script );
		// When the player changes the skin of the weapon in their hands, the viewmodel shows it at once.
		if ( _dressed is not null && Holder is ISkinChoice { ChosenSkin: var skin } && skin != _skin )
		{
			_skin = skin;
			ScriptWeapon.DressSkin( Renderer, skin );
		}
		base.OnUpdate();
		DressArms();
		// Someone in one of the game's uniforms keeps the soldier's arms.
		if ( Renderer.IsValid() ) (_own ??= new( Renderer )).Update( ViewModelArms.UsesOwn && Uniform is null ? base.Wearer : null );
		HideArmsWithoutWeapon();
	}

	/// <summary>The arms of the player's own body, if the setting for them is on.</summary>
	OwnArms _own;
	internal void PoseOwnArms() => _own?.Pose();

	/// <summary>
	/// Draws the arms only while the weapon is drawn, either the soldier's or the player's own. The soldier's arms take their pose from the
	/// weapon's bones. While the weapon is hidden, as when its clips are still loading for the first draw, they have no pose, and would
	/// show by themselves for a moment.
	/// </summary>
	void HideArmsWithoutWeapon()
	{
		var shown = Renderer?.SceneModel is { } model && model.IsValid() && model.RenderingEnabled;
		var own = _own?.IsReady == true;
		_own?.Show( shown && own );
		if ( MergedRenderer?.SceneModel is not { } arms || !arms.IsValid() ) return;
		if ( arms.RenderingEnabled != (shown && !own) ) arms.RenderingEnabled = shown && !own;
	}

	/// <summary>What the soldier's arms on the weapon were last dressed for.</summary>
	(Model Arms, Model Soldier, string Skin, ulong Parts, Color Dye) _armsDressed;

	/// <summary>The uniform of the game's that the player wears, or null for none.</summary>
	IUniform Uniform => IUniform.Of( Holder?.Holder?.GameObject );
	private protected override SkinnedModelRenderer Wearer =>
		Uniform?.Body is { IsValid: true, Model: not null } soldier ? soldier : base.Wearer;

	/// <summary>Puts the sleeves, gloves and color of the wearer's uniform on the soldier's arms, when any of those changed.</summary>
	void DressArms()
	{
		if ( MergedRenderer is not { Model: { IsError: false } arms } renderer ) return;
		var soldier = Wearer;
		var worn = (arms, soldier?.Model, soldier?.MaterialGroup, soldier?.BodyGroups ?? 0, Dye: Uniform?.Dye ?? Color.White);
		if ( worn == _armsDressed ) return;
		_armsDressed = worn;
		SoldierHands.Dress( renderer, soldier );
		ClothDye.Dye( renderer, worn.Dye, "mcv" );
	}

	/// <summary>Sets a part of the weapon's model to one of its choices, if the model has that part.</summary>
	void SetPart( string name, int choice )
	{
		if ( Renderer.Model?.Parts.Get( name ) is not null ) Renderer.SetBodyGroup( name, choice );
	}

	/// <summary>
	/// The speed at which the walk layers show in full, and the highest speed they show while an action plays, in units a second.
	/// </summary>
	const float FullStride = 268.5f, ActingStride = 80;

	internal override void UpdatePoseParameters( AnimationPlayer player )
	{
		var weapon = Holder;
		var owner = weapon?.Owner;
		var grounded = owner.IsValid() && owner.IsOnGround;
		// The game's own curve: a slow walk hardly shows, and only a sprint shows in full. The stride goes away more slowly in the air.
		var stride = grounded ? MathF.Pow( owner.Velocity.WithZ( 0 ).Length / FullStride, 2.15f ) * FullStride : 0;
		_stride = Math.Clamp( _stride + (stride - _stride) * Math.Min( Time.Delta * (grounded ? 5 : 3), 1 ), 0, FullStride );
		// While a shot or a bolt pull plays, a run looks no faster than a slow walk.
		if ( player is { Finished: false, Current: { } action } && player.ActionLayers.ContainsKey( action ) )
			_stride = Math.Min( _stride, ActingStride );
		player.SetPoseParameter( "ironsight", Aim );
		player.SetPoseParameter( "player_movement", _stride );
		ShowLoaded( weapon );
		foreach ( var (name, value) in _poses ) player.SetPoseParameter( name, value );
	}

	/// <summary>Shows the rounds and the grenade that the weapon has loaded, where they are parts or poses of its model.</summary>
	void ShowLoaded( Weapon weapon )
	{
		// During a reload, events in its clip move the rounds. A rifle set to its grenade counts its grenades in Clip1, so its magazine
		// stays as it was.
		if ( weapon is { UsesPrimaryClip: true, IsReloading: false } and not Firearm { GrenadeMode: true } )
			ShowRounds( weapon, weapon.Clip1 );
		// In a launcher's reload, the hand brings in the next round, but only some clips have an event that shows it. Without this the
		// bazooka's rocket would stay hidden until the reload is over. So if a clip has no such event, the next round shows from the start.
		else if ( weapon is Launcher { IsReloading: true } && !SetsParts( Current ) )
			ShowBelt( Math.Min( weapon.Clip1 + weapon.Ammo1, weapon.PrimaryClipSize ) );

		if ( ClipSet == ClipSets.RifleGrenade ) SetPart( "grenade", weapon is { Clip1: 0, IsReloading: false } ? 0 : 1 );
		else if ( weapon is Firearm { GrenadeScript: not null, GrenadeClips: ClipSets.RifleGrenade } gun )
		{
			SetPart( "mount", gun.GrenadeMode ? 1 : 0 );
			SetPart( "grenade", gun.GrenadeMode && gun is not { Clip1: 0, IsReloading: false } ? 1 : 0 );
		}
	}

	/// <summary>Whether a clip has events that show or hide parts of the model.</summary>
	bool SetsParts( string clip )
	{
		if ( clip is null || Renderer?.Model is not { } model ) return false;
		return ModelSequences.Of( model ).Get( clip )?.Events
			.Any( e => e.Name?.StartsWith( "AE_CL_BODYGROUP", StringComparison.Ordinal ) == true ) == true;
	}

	/// <summary>Shows a number of loaded rounds, by the poses of the magazine and the slide and by the parts of a belt.</summary>
	void ShowRounds( Weapon weapon, int rounds )
	{
		ShowAmmo( "ammo_fraction", weapon, rounds );
		ShowAmmo( "ammo_fraction1", weapon, rounds );
		ShowAmmo( "ammo_fraction2", weapon, rounds );
		// With one round left, one gun of a pair is empty and has its slide back. The pose for that is a third of the way.
		_poses["empty"] = rounds == 0 ? 1 : rounds == 1 && weapon is Firearm { IsPair: true } ? 1 / 3f : 0;
		ShowBelt( rounds );
	}

	/// <summary>Sets a pose parameter to the share of the magazine that is loaded.</summary>
	void ShowAmmo( string parameter, Weapon weapon, int rounds )
	{
		if ( weapon.PrimaryClipSize <= 0 ) return;
		// A pair of guns shares the weapon's count of rounds. The parameter whose name ends in 1 is for the right gun, and 2 for the left
		// one. Each gun holds half of the pair's rounds.
		var shown = rounds;
		if ( parameter.EndsWith( '1' ) ) shown = Firearm.RoundsIn( rounds, false ) * 2;
		else if ( parameter.EndsWith( '2' ) ) shown = Firearm.RoundsIn( rounds, true ) * 2;
		_poses[parameter] = Math.Clamp( (float)shown / weapon.PrimaryClipSize, 0, 1 );
	}

	/// <summary>
	/// Shows a number of rounds of a belt, or rockets. Each round is a part of the model, whose first choice is the round and whose second
	/// choice is nothing.
	/// </summary>
	void ShowBelt( int rounds )
	{
		foreach ( var (name, round) in _rounds ) Renderer.SetBodyGroup( name, rounds >= round ? 0 : 1 );
	}

	/// <summary>Handles the events in the viewmodel's clips that set its poses and show or hide its parts.</summary>
	internal void OnAnimationEvent( Weapon weapon, SourceModelSequenceData.Event e )
	{
		var options = e.Options?.Split( ' ', StringSplitOptions.RemoveEmptyEntries ) ?? [];
		var name = options.FirstOrDefault();
		var loaded = Math.Min( weapon.Clip1 + weapon.Ammo1, weapon.PrimaryClipSize );
		switch ( e.Name )
		{
			case "AE_WPN_SET_POSEPARAM" when options.Length > 1
				&& float.TryParse( options[1], System.Globalization.CultureInfo.InvariantCulture, out var value ):
				_poses[name] = value;
				break;
			case "AE_WPN_CLIP_TO_POSEPARAM" when name is not null:
				ShowAmmo( name, weapon, weapon.Clip1 );
				break;
			case "AE_WPN_NEXTCLIP_TO_POSEPARAM" or "AE_WPN_CLIPLOADED_TO_POSEPARAM" when name is not null:
				ShowAmmo( name, weapon, loaded );
				break;
			case "AE_CL_BODYGROUP_SET_TO_CLIP":
				ShowBelt( weapon.Clip1 );
				break;
			case "AE_CL_BODYGROUP_SET_TO_NEXTCLIP":
				ShowBelt( loaded );
				break;
			case "AE_CL_BODYGROUP_SET_TO_NEXTCLIP_EMPTY":
				ShowBelt( 0 );
				break;
			case "AE_CL_SETUP_BAYONET" when int.TryParse( name, out var fixedOn ):
				SetPart( "bayonet", fixedOn );
				break;
			case "AE_CL_BODYGROUP_SET_VALUE" when options.Length > 1 && int.TryParse( options[1], out var choice ):
				SetPart( name, choice );
				break;
		}
	}
}
