using System;

namespace Source1.Mcv;

/// <summary>
/// The game's view models. Every clip is made for the hip and for aiming, and the ironsight pose parameter blends the two. Shots and bolt
/// pulls are additive clips, and walking and running are layers on the idle. This file has the weapon's model and its poses. The others
/// have the choice of clips, the loaded rounds and the arms.
/// </summary>
public sealed partial class WeaponViewModel : ViewModel
{
	/// <summary>A weapon that is only a rifle grenade or an underbarrel launcher uses other clips on its rifle's view model.</summary>
	public enum ClipSets { Standard, RifleGrenade, Underbarrel }
	/// <summary>The set of clips that the weapon plays.</summary>
	[Property] public ClipSets ClipSet { get; set; }
	/// <summary>From the weapon's script. They are on the prefab, so that they are known before the weapon is set up.</summary>
	[Property] public Dictionary<string, int> Parts { get; set; } = [];

	/// <summary>Speed at which the walk layers show in full: the game's sprint.</summary>
	const float FullWalkSpeed = GameSpeeds.Sprint;
	/// <summary>Highest speed that they show while an action plays.</summary>
	const float MaxActionWalkSpeed = 80;

	/// <summary>How far the sights are up, from 0 at the hip to 1 at the eye.</summary>
	internal float AimFraction { get; set; }
	Weapon HeldWeapon => GetComponentInParent<Weapon>();

	/// <summary>Speed that the walk layers show, in inches per second.</summary>
	float _walkSpeed;
	/// <summary>The model that has been given its bodygroups and skin.</summary>
	Model _dressedModel;
	/// <summary>The skin that it was given.</summary>
	int _skin;
	/// <summary>The pose parameters that rounds and clips set.</summary>
	readonly Dictionary<string, float> _poseParameters = new( StringComparer.OrdinalIgnoreCase );

	protected override void OnUpdate()
	{
		if ( Renderer?.Model is { } model && model != _dressedModel && HeldWeapon is { Setup.Data: WeaponScriptData script } )
			ApplyWeaponAppearance( model, script );
		if ( _dressedModel is not null && HeldWeapon is ISkinChoice { ChosenSkin: var skin } && skin != _skin )
		{
			_skin = skin;
			WeaponScriptData.ApplySkin( Renderer, skin );
		}
		base.OnUpdate();
		UpdateArms();
	}

	/// <summary>Runs once the model has loaded.</summary>
	void ApplyWeaponAppearance( Model model, WeaponScriptData script )
	{
		_dressedModel = model;
		script.ApplyAppearance( Renderer, (HeldWeapon as ISkinChoice)?.ChosenSkin );
		// A script's choices are for the world model too, which can have more of them. The German and the Viet Cong shovels ask for the
		// third and the second choice of a view model that has one, and would draw nothing. The game leaves a bodygroup as it was then.
		foreach ( var part in model.Parts.All )
			if ( (uint)Renderer.GetBodyGroup( part.Index ) >= (uint)part.Choices.Count ) Renderer.SetBodyGroup( part.Index, 0 );
		_skin = (HeldWeapon as ISkinChoice)?.ChosenSkin ?? script.Skin;
		FindRoundParts( model );
		if ( script.Parts.Count == 0 && ClipSet == ClipSets.RifleGrenade )
			foreach ( var part in (string[])["mount", "grenade"] ) SetPart( part, 1 );
		if ( HeldWeapon is Firearm { BayonetFixed: true } ) SetPart( "bayonet", 1 );
		// The fire mode decides how far a revolver's hammer is cocked. When the player changes it, an event in the clip moves the hammer.
		_poseParameters["revolver_firemode_pose"] = (HeldWeapon as Firearm)?.FireMode switch
		{
			FireModes.Fanning => 1,
			FireModes.DoubleAction => 0.5f,
			_ => 0
		};
	}

	void SetPart( string part, int choice ) => WeaponScriptData.SetPart( Renderer, part, choice );

	internal override void UpdatePoseParameters( AnimationPlayer player )
	{
		var weapon = HeldWeapon;
		var owner = weapon?.Owner;
		var grounded = owner.IsValid() && owner.IsOnGround;
		// The game's own curve: a slow walk hardly shows, and only a sprint shows in full. In the air the walk fades more slowly.
		var walkSpeed = grounded ? MathF.Pow( owner.Velocity.WithZ( 0 ).Length / FullWalkSpeed, 2.15f ) * FullWalkSpeed : 0;
		_walkSpeed = Math.Clamp( _walkSpeed + (walkSpeed - _walkSpeed) * Math.Min( Time.Delta * (grounded ? 5 : 3), 1 ), 0, FullWalkSpeed );
		// While a shot or a bolt pull plays, a run looks no faster than a slow walk.
		if ( player is { Finished: false, Current: { } action } && player.ActionLayers.ContainsKey( action ) )
			_walkSpeed = Math.Min( _walkSpeed, MaxActionWalkSpeed );
		player.SetPoseParameter( "ironsight", AimFraction );
		player.SetPoseParameter( "player_movement", _walkSpeed );
		ShowLoadedRounds( weapon );
		foreach ( var (name, value) in _poseParameters ) player.SetPoseParameter( name, value );
	}

	/// <summary>Where the last shot left from. The left gun of a pair and an underbarrel launcher have their own attachment.</summary>
	internal string ActiveMuzzle
	{
		get
		{
			if ( HeldWeapon is Firearm { IsPair: true } pair ) return pair.LeftGunFired ? "muzzle2" : "muzzle";
			var firesLauncher = HeldWeapon is Firearm { GrenadeMode: true, GrenadeClipSet: ClipSets.Underbarrel };
			if ( firesLauncher && HasAttachment( "muzzle2" ) ) return "muzzle2";
			return HasAttachment( MuzzleAttachment ) ? MuzzleAttachment : "muzzle";

			bool HasAttachment( string name ) => Renderer?.Model?.Attachments.Get( name ) is not null;
		}
	}

	/// <summary>Where the player sees that muzzle, in world space.</summary>
	internal Vector3 MuzzlePosition =>
		HeldWeapon is Firearm { IsPair: true } && Renderer.GetAttachmentObject( ActiveMuzzle ) is { IsValid: true } attachment
			? DrawnPosition( attachment ) : WorldMuzzlePosition;

	/// <summary>Handles the clips' events that set poses and bodygroups.</summary>
	internal void OnAnimationEvent( Weapon weapon, SourceModelSequenceData.Event e )
	{
		var options = e.Options?.Split( ' ', StringSplitOptions.RemoveEmptyEntries ) ?? [];
		var name = options.FirstOrDefault();
		var loaded = Math.Min( weapon.Clip1 + weapon.Ammo1, weapon.PrimaryClipSize );
		switch ( e.Name )
		{
			case "AE_WPN_SET_POSEPARAM" when options.Length > 1
				&& float.TryParse( options[1], System.Globalization.CultureInfo.InvariantCulture, out var value ):
				_poseParameters[name] = value;
				break;
			case "AE_WPN_CLIP_TO_POSEPARAM" when name is not null:
				SetAmmoFraction( name, weapon, weapon.Clip1 );
				break;
			case "AE_WPN_NEXTCLIP_TO_POSEPARAM" when name is not null:
				SetAmmoFraction( name, weapon, loaded );
				break;
			// Only the rounds that this reload puts in, such as those on the C96's stripper clip.
			case "AE_WPN_CLIPLOADED_TO_POSEPARAM" when name is not null:
				SetAmmoFraction( name, weapon, loaded - weapon.Clip1 );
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
