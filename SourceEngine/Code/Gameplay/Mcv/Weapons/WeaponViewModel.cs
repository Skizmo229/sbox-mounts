using System;

namespace Source1.Mcv;

/// <summary>
/// Military Conflict: Vietnam's viewmodels. Every clip is authored at the hip and aimed and blended by the ironsight pose
/// parameter, the shots and bolt pulls are additive, and walking and running are layers on the idle.
/// </summary>
public sealed class WeaponViewModel : ViewModel
{
	/// <summary>Rifle grenades and underbarrel launchers are weapons of their own, with a second set of clips on the rifles' viewmodels.</summary>
	public enum ClipSets { Standard, RifleGrenade, Underbarrel }
	[Property] public ClipSets ClipSet { get; set; }

	internal float Aim { get; set; }
	float _stride;
	Model _dressed;
	SourceModelSequenceData[] _shots = [], _leftShots = [], _restedShots = [];
	readonly Dictionary<string, float> _poses = new( StringComparer.OrdinalIgnoreCase );
	(string Name, int Round)[] _rounds = [];

	Weapon Holder => GetComponentInParent<Weapon>();

	internal override bool UsesAdditiveActions => true;
	internal override bool PumpSetsFireRate => false;
	private protected override bool EmptyReloadIsWhole => true;
	// A rifle with clips of its own for its last round leaves the bolt for the reload.
	private protected override bool PumpsAfterShot => Holder is not { UsesPrimaryClip: true, Clip1: 0 } || !_keepsBoltOpen;
	bool _keepsBoltOpen;

	internal override AnimationPlayer CreatePlayer( ModelSequences sequences, string idle ) => new() { UseBlendGrids = true, UseActionGrids = true };

	internal override SourceModelSequenceData[] ActionVariants( ModelSequences lookup, ModelClips clips, string name ) =>
		MaskedAction( lookup, name ) is { } part ? [part] : base.ActionVariants( lookup, clips, name );

	protected override IEnumerable<(string Name, bool Loop)> InteractionClips( ModelSequences sequences )
	{
		_keepsBoltOpen = sequences.FindGesture( "ACT_VM_SHOOTLAST" ) is not null || sequences.FindActivity( "ACT_VM_SHOTGUN_RELOADEMPTY_START" ) is not null;
		string[] actions = ["ACT_VM_SLASH", "ACT_VM_STAB", "ACT_VM_MISSCENTER", "ACT_VM_MISSCENTER1", "ACT_VM_MISSCENTER2", "ACT_VM_HITCENTER",
			"ACT_VM_SECONDARYATTACK", "ACT_VM_GIVE", "ACT_VM_SELF", "ACT_VM_PLACEMINE", "ACT_VM_PLACESTICK", "ACT_VM_RECOIL1", "ACT_VM_RECOIL2",
			Holder is Firearm { DrawsFirst: true } or Melee { DrawsFirst: true } ? FirstDraw.Activity : ""];
		SourceModelSequenceData[] Shots( string activity ) => ClipSet != ClipSets.Standard ? [] : sequences.WithActivity( activity )
			.Where( s => s.Delta && Renderer.Model.AnimationClips().ContainsKey( s.Name ) ).ToArray();
		_shots = Shots( "ACT_VM_PRIMARYATTACK" );
		_leftShots = Holder is Firearm { IsPair: true } ? Shots( "ACT_VM_SECONDARYATTACK" ) : [];
		_restedShots = Shots( "ACT_VM_DEPLOYSHOOT" );
		// A rifle with a launcher under its barrel has a second set of these, for when it's set to that.
		var gun = Holder as Firearm;
		string[] suffixes = ClipSet == ClipSets.Underbarrel ? ["_GL"] : gun is { GrenadeScript: not null, GrenadeClips: ClipSets.Underbarrel } ? ["", "_GL"] : [""];
		string[] switches = gun is { GrenadeScript: not null } ? ["ACT_VM_IDLETOGL", "ACT_VM_GLTOIDLE"] : [];
		return [.. _shots.Concat( _leftShots ).Concat( _restedShots ).Select( s => (s.Name, false) ), .. actions.Select( activity => (Clip( sequences, activity ), false) ),
			.. Holder is Melee ? WindUps.Select( activity => (Clip( sequences, activity ), activity.EndsWith( "_LOOP" )) ) : [],
			.. switches.Select( activity => (Clip( sequences, activity ), false) ),
			.. gun is null ? [] : suffixes.SelectMany( suffix => Handling.Select( activity => (Clip( sequences, activity + suffix ), activity is "ACT_VM_NEARWALL" or "ACT_VM_DEPLOY") ) )];
	}

	// Drawing a blade back to swing it hard, or to throw it.
	static readonly string[] WindUps = ["ACT_VM_FISTS_CHARGE_START", "ACT_VM_FISTS_CHARGE_LOOP", "ACT_VM_FISTS_CHARGE_END",
		"ACT_VM_THROW", "ACT_VM_THROW_START", "ACT_VM_THROW_LOOP", "ACT_VM_THROW_END"];

	// What a gun's holder does besides shooting and reloading.
	static readonly string[] Handling = ["ACT_VM_BASH", "ACT_VM_BASH_BAYONET", "ACT_VM_BAYONET_EQUIP", "ACT_VM_BAYONET_UNEQUIP",
		"ACT_VM_FIREMODE", "ACT_VM_FIREMODE1", "ACT_VM_FIREMODE2", "ACT_VM_FIREMODE_DEPLOY", "ACT_VM_PRIMARYATTACK1", "ACT_VM_PRIMARYATTACK2",
		"ACT_VM_IDLETONEARWALL", "ACT_VM_NEARWALL", "ACT_VM_NEARWALLTOIDLE",
		"ACT_VM_IDLETODEPLOY", "ACT_VM_DEPLOY", "ACT_VM_RELOAD_DEPLOYED", "ACT_VM_RELOADEMPTY_DEPLOYED", "ACT_VM_DEPLOYTOIDLE",
		// A pair's. The secondary ones are the left gun's, or both guns' for a reload.
		"ACT_VM_PRIMARYSHOOTLAST", "ACT_VM_SECONDARYSHOOTLAST", "ACT_VM_SECONDARYATTACK2", "ACT_VM_SECONDARY_RELOAD", "ACT_VM_SECONDARY_RELOADEMPTY"];

	/// <summary>Shots off the bipod are authored over the pose the gun rests in, not the one it's held in.</summary>
	internal override string ActionBaseFor( ModelSequences sequences, string clip ) =>
		_restedShots.Any( shot => shot.Name == clip ) ? Clip( sequences, "ACT_VM_DEPLOY" )
		: _switched is not null && (clip == _switched.Fire || clip == _switched.Reload) ? _switched.Idle : null;

	/// <summary>Where the last shot left from. The left one of a pair of guns has clips and a muzzle of its own.</summary>
	internal string Muzzle => Holder is Firearm { IsPair: true } pair ? pair.LeftFired ? "muzzle2" : "muzzle"
		: Holder is Firearm { GrenadeMode: true, GrenadeClips: ClipSets.Underbarrel } && Renderer?.Model?.Attachments.Get( "muzzle2" ) is not null ? "muzzle2"
		: Renderer?.Model?.Attachments.Get( MuzzleAttachment ) is not null ? MuzzleAttachment : "muzzle";

	/// <summary>The same, where the world camera shows it.</summary>
	internal Vector3 MuzzlePosition => Holder is Firearm { IsPair: true } && Renderer.GetAttachmentObject( Muzzle ) is { IsValid: true } port ? DrawnPosition( port ) : WorldMuzzlePosition;

	internal static string Clip( ModelSequences sequences, string activity ) => sequences.FindActivity( activity ) ?? sequences.FindGesture( activity );

	/// <summary>One of the several shots a gun is authored with, for how it's held and set.</summary>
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

	// The set being looked up, when that's the one a rifle switches to rather than its own.
	ClipSets? _resolving;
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

	internal override WeaponClips ConfigureClips( Model model, WeaponClips clips )
	{
		var lookup = ModelSequences.Of( model );
		string Clip( string activity, string fallback = null ) => WeaponViewModel.Clip( lookup, activity ) ?? fallback;
		var set = _resolving ?? ClipSet;

		if ( set == ClipSets.Underbarrel )
			return new()
			{
				Idle = Clip( "ACT_VM_GL", clips.Idle ), Draw = Clip( "ACT_VM_GL_DRAW", clips.Draw ),
				Fire = Clip( "ACT_VM_SECONDARYATTACK" ), Reload = Clip( "ACT_VM_RELOAD_SECONDARY", clips.Reload )
			};
		if ( set == ClipSets.RifleGrenade )
			return new()
			{
				Idle = Clip( "ACT_VM_GRENADE", clips.Idle ), Draw = Clip( "ACT_VM_GRENADE_DRAW", clips.Draw ), EmptyDraw = Clip( "ACT_VM_GRENADE_DRAW_EMPTY" ),
				Fire = Clip( "ACT_VM_GRENADE_SHOOT" ), Reload = Clip( "ACT_VM_GRENADE_RELOAD", clips.Reload )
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
			// An empty tube opens or closes differently, to leave a round in the chamber.
			EmptyTube = (Clip( "ACT_VM_SHOTGUN_RELOADEMPTY_START", clips.Reload ), insert, Clip( "ACT_SHOTGUN_PUMP", closing )),
			EmptyReload = LoadsWholeClips( lookup, Parts ) ? clips.EmptyReload : null
		};
	}

	/// <summary>The choices its weapon's script makes for the model's parts, known before the weapon is.</summary>
	[Property] public Dictionary<string, int> Parts { get; set; } = [];

	/// <summary>Bolt-action rifles load an empty magazine from a stripper clip unless a scope is mounted above it.</summary>
	static bool LoadsWholeClips( ModelSequences lookup, Dictionary<string, int> parts ) => !(parts?.TryGetValue( "scope", out var scope ) == true && scope == 0)
		&& lookup.FindActivity( "ACT_VM_SHOTGUN_RELOAD" ) is not null && lookup.FindActivity( "ACT_VM_RELOADEMPTY" ) is not null;

	protected override void OnUpdate()
	{
		if ( Renderer?.Model is { } model && model != _dressed && Holder is { Setup.Data: ScriptWeapon script } )
		{
			_dressed = model;
			script.Dress( Renderer, (Holder as ISkinChoice)?.ChosenSkin );
			// A script's parts are for its world model too, which can have more choices: the German and VC shovels ask for the
			// third and second of a view model that has one, and drew nothing. The game leaves a part it hasn't got as it was.
			foreach ( var part in model.Parts.All )
				if ( (uint)Renderer.GetBodyGroup( part.Index ) >= (uint)part.Choices.Count ) Renderer.SetBodyGroup( part.Index, 0 );
			_skin = (Holder as ISkinChoice)?.ChosenSkin ?? script.Skin;
			_rounds = [.. model.Parts.All.Select( part => (part.Name, Round: part.Name.StartsWith( "bullet", StringComparison.OrdinalIgnoreCase )
				&& int.TryParse( part.Name.AsSpan( "bullet".Length ), out var round ) ? round : 0) ).Where( part => part.Round > 0 )];
			if ( script.Parts.Count == 0 && ClipSet == ClipSets.RifleGrenade )
				foreach ( var part in (string[])["mount", "grenade"] ) SetPart( part, 1 );
			if ( Holder is Firearm { BayonetFixed: true } ) SetPart( "bayonet", 1 );
			// A revolver's hammer is drawn for how it's set. Changing that moves it by an event in the clip.
			_poses["revolver_firemode_pose"] = (Holder as Firearm)?.Mode switch { FireModes.Fanning => 1, FireModes.DoubleAction => 0.5f, _ => 0 };
		}
		// A skin that was chosen while it's held shows at once.
		if ( _dressed is not null && Holder is ISkinChoice { ChosenSkin: var skin } && skin != _skin )
		{
			_skin = skin;
			ScriptWeapon.DressSkin( Renderer, skin );
		}
		base.OnUpdate();
		DressArms();
		if ( Renderer.IsValid() ) (_own ??= new( Renderer )).Update( ViewModelArms.UsesOwn && Uniform is null ? base.Wearer : null );
		HideArmsWithoutWeapon();
	}

	OwnArms _own;
	internal void PoseOwnArms() => _own?.Pose();

	/// <summary>
	/// The arms are merged onto the weapon's bones. While the weapon is hidden (its clips still loading on a first draw) they
	/// have no pose to take and showed alone for a moment, so they are drawn only with it.
	/// </summary>
	void HideArmsWithoutWeapon()
	{
		var shown = Renderer?.SceneModel is { } model && model.IsValid() && model.RenderingEnabled;
		var own = _own?.IsReady == true;
		_own?.Show( shown && own );
		if ( MergedRenderer?.SceneModel is not { } arms || !arms.IsValid() ) return;
		if ( arms.RenderingEnabled != (shown && !own) ) arms.RenderingEnabled = shown && !own;
	}

	int _skin;

	(Model Arms, Model Soldier, string Skin, ulong Parts, Color Dye) _armsDressed;

	IUniform Uniform => IUniform.Of( Holder?.Holder?.GameObject );
	private protected override SkinnedModelRenderer Wearer => Uniform?.Body is { IsValid: true, Model: not null } soldier ? soldier : base.Wearer;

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

	void SetPart( string name, int choice )
	{
		if ( Renderer.Model?.Parts.Get( name ) is not null ) Renderer.SetBodyGroup( name, choice );
	}

	const float FullStride = 268.5f, ActingStride = 80;

	internal override void UpdatePoseParameters( AnimationPlayer player )
	{
		var weapon = Holder;
		var owner = weapon?.Owner;
		var grounded = owner.IsValid() && owner.IsOnGround;
		// The game's own curve: a slow walk hardly shows and only a sprint is whole. It's lost slower in the air.
		var stride = grounded ? MathF.Pow( owner.Velocity.WithZ( 0 ).Length / FullStride, 2.15f ) * FullStride : 0;
		_stride = Math.Clamp( _stride + (stride - _stride) * Math.Min( Time.Delta * (grounded ? 5 : 3), 1 ), 0, FullStride );
		// While a shot or a bolt pull plays, a run looks no faster than a slow walk.
		if ( player is { Finished: false, Current: { } action } && player.ActionLayers.ContainsKey( action ) ) _stride = Math.Min( _stride, ActingStride );
		player.SetPoseParameter( "ironsight", Aim );
		player.SetPoseParameter( "player_movement", _stride );
		// A reload moves its own rounds, by events in its clip.
		// A rifle set to its grenades counts those, and its magazine stays as it was.
		if ( weapon is { UsesPrimaryClip: true, IsReloading: false } and not Firearm { GrenadeMode: true } ) ShowRounds( weapon, weapon.Clip1 );
		// A launcher's reload has the hand bring the next round in, but its clip only says so for some of them: the bazooka's
		// rocket stayed hidden until the reload was over. Where the clip sets no parts, the next round shows from the start.
		else if ( weapon is Launcher { IsReloading: true } && !SetsParts( Current ) ) ShowBelt( Math.Min( weapon.Clip1 + weapon.Ammo1, weapon.PrimaryClipSize ) );
		if ( ClipSet == ClipSets.RifleGrenade ) SetPart( "grenade", weapon is { Clip1: 0, IsReloading: false } ? 0 : 1 );
		else if ( weapon is Firearm { GrenadeScript: not null, GrenadeClips: ClipSets.RifleGrenade } gun )
		{
			SetPart( "mount", gun.GrenadeMode ? 1 : 0 );
			SetPart( "grenade", gun.GrenadeMode && gun is not { Clip1: 0, IsReloading: false } ? 1 : 0 );
		}
		foreach ( var (name, value) in _poses ) player.SetPoseParameter( name, value );
	}

	bool SetsParts( string clip ) => clip is not null && Renderer?.Model is { } model
		&& ModelSequences.Of( model ).Get( clip )?.Events.Any( e => e.Name?.StartsWith( "AE_CL_BODYGROUP", StringComparison.Ordinal ) == true ) == true;

	void ShowRounds( Weapon weapon, int rounds )
	{
		ShowAmmo( "ammo_fraction", weapon, rounds );
		ShowAmmo( "ammo_fraction1", weapon, rounds );
		ShowAmmo( "ammo_fraction2", weapon, rounds );
		// One of a pair has its slide back a round before the other. Its pose for that is a third of the way.
		_poses["empty"] = rounds == 0 ? 1 : rounds == 1 && weapon is Firearm { IsPair: true } ? 1 / 3f : 0;
		ShowBelt( rounds );
	}

	void ShowAmmo( string parameter, Weapon weapon, int rounds )
	{
		if ( weapon.PrimaryClipSize <= 0 ) return;
		// A pair of guns shares the weapon's count. The first is the right one.
		var held = parameter.EndsWith( '1' ) ? Firearm.RoundsIn( rounds, false ) * 2 : parameter.EndsWith( '2' ) ? Firearm.RoundsIn( rounds, true ) * 2 : rounds;
		_poses[parameter] = Math.Clamp( (float)held / weapon.PrimaryClipSize, 0, 1 );
	}

	/// <summary>Belts and rockets are parts of the model, one to a round, whose second choice is nothing.</summary>
	void ShowBelt( int rounds )
	{
		foreach ( var (name, round) in _rounds ) Renderer.SetBodyGroup( name, rounds >= round ? 0 : 1 );
	}

	internal void OnAnimationEvent( Weapon weapon, SourceModelSequenceData.Event e )
	{
		var options = e.Options?.Split( ' ', StringSplitOptions.RemoveEmptyEntries ) ?? [];
		var name = options.FirstOrDefault();
		var loaded = Math.Min( weapon.Clip1 + weapon.Ammo1, weapon.PrimaryClipSize );
		switch ( e.Name )
		{
			case "AE_WPN_SET_POSEPARAM" when options.Length > 1 && float.TryParse( options[1], System.Globalization.CultureInfo.InvariantCulture, out var value ):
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
