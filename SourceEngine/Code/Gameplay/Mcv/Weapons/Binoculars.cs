using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// Binoculars, which the player raises with attack2. With a radio operator's binoculars, attack1 calls a strike on the place they look at.
/// </summary>
public sealed class Binoculars : Firearm
{
	/// <summary>The strike that these binoculars call. If they can change between strikes, it's the one they start with.</summary>
	[Property] public Strike.Kinds Support { get; set; }
	/// <summary>
	/// Whether the player can change between strikes, as with the binoculars of the US and of the Viet Cong. Between two strikes they have
	/// to wait. Other binoculars have a number of calls instead.
	/// </summary>
	[Property] public bool ChangesStrike { get; set; }
	/// <summary>The place of the chosen strike in the list of strikes.</summary>
	[Sync] public int StrikeChoice { get; set; }

	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_binoculars_all_strikes", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "US and VC binoculars call all four strikes, instead of air strikes for the US and artillery for the VC." )]
	public static bool AllStrikes { get; set; }

	/// <summary>
	/// The strikes to change between. The Americans call in aircraft, and the Viet Cong their guns. If the setting gives both sides all
	/// four, a side's own two still come first.
	/// </summary>
	Strike.Kinds[] Strikes
	{
		get
		{
			if ( Support == Strike.Kinds.Napalm )
				return AllStrikes
					? [Strike.Kinds.Napalm, Strike.Kinds.Phosphorus, Strike.Kinds.Artillery, Strike.Kinds.Barrage]
					: [Strike.Kinds.Napalm, Strike.Kinds.Phosphorus];
			return AllStrikes
				? [Strike.Kinds.Artillery, Strike.Kinds.Barrage, Strike.Kinds.Napalm, Strike.Kinds.Phosphorus]
				: [Strike.Kinds.Artillery, Strike.Kinds.Barrage];
		}
	}

	/// <summary>The strike that attack1 calls.</summary>
	internal Strike.Kinds Chosen => !ChangesStrike ? Support : Strikes[StrikeChoice % Strikes.Length];

	/// <summary>Seconds between two strikes of a radio operator, as in the game (vietnam_airstrike_cooldown).</summary>
	const float Cooldown = 45;
	TimeUntil _nextStrike;

	protected override bool HasChoices => ChangesStrike;
	protected override string OwnChoice => ChangesStrike ? "strike type" : null;

	protected override void Choose()
	{
		StrikeChoice = (StrikeChoice + 1) % Strikes.Length;
		Act( Clip( "ACT_VM_FIREMODE" ), 0.5f );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		// Binoculars at the eyes would fill the view with their own eyepieces, so the viewmodel is hidden then.
		if ( ViewModel.IsValid() ) ViewModel.Tags.Set( "sniper_scoped", Aim > 0.9f );
		// Binoculars are never reloaded, so reload changes the strike even without use, as the game's own hint says.
		if ( LocalPlayer && ChangesStrike && Input.Pressed( "reload" ) && !Input.Down( "use" )
			&& !Occupied && NextPrimaryFire <= 0 ) Choose();
		ShowStrike();
	}

	protected override void OnHolstered()
	{
		HideStrike();
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		HideStrike();
		base.OnDisabled();
	}

	protected override void OnDestroy()
	{
		HideStrike();
		base.OnDestroy();
	}

	public override bool CanPrimaryAttack() => Chosen != Strike.Kinds.None && Aim > 0.9f && base.CanPrimaryAttack();

	/// <summary>
	/// Why no strike can be called on the place the player looks at, in the game's own words, or null if one can. The place is in
	/// <paramref name="target"/>.
	/// </summary>
	string Refusal( out Vector3 target )
	{
		var spot = Scene.Trace.Ray( AimRay, 30000 ).IgnoreGameObjectHierarchy( AimIgnoreRoot )
			.WithoutTags( "trigger", "projectile", "playerclip" ).Run();
		target = spot.EndPosition;
		if ( ChangesStrike && _nextStrike > 0 ) return $"Next strike available in {MathF.Ceiling( _nextStrike.Relative )} seconds.";
		// As in the game, a strike can be called on anything but the sky, also on roofs and walls. The shells then fall on the roof above
		// it.
		if ( !spot.Hit || spot.HasTag( "source1_sky" ) ) return "Invalid Position";
		if ( StrikeBlocker.Covers( Scene, spot.EndPosition ) ) return "Airstrike is blocked here.";
		return null;
	}

	public override void PrimaryAttack()
	{
		SetNextFire( 1 );
		// Binoculars that change between strikes are limited by the wait, and the others by how many calls they have left.
		var refusal = Refusal( out var target );
		if ( refusal is null && !ChangesStrike && !TakePrimaryAmmo( 1 ) ) refusal = "No strikes left";
		if ( refusal is not null )
		{
			Hint.Show( Scene, refusal );
			DryFire();
			return;
		}
		Call( target, Chosen );
		Hint.Show( Scene, $"{Strike.Title( Chosen )} called in" );
		if ( ChangesStrike ) _nextStrike = Cooldown;
	}

	/// <summary>What the player reads on the screen while they hold the binoculars, and its three lines.</summary>
	GameObject _readout;
	Label _strikeName, _strikeState, _strikeChange;

	/// <summary>
	/// Shows the strike that the binoculars call, and what to press for it, below the middle of the screen while they are in hand. The game
	/// shows the same.
	/// </summary>
	void ShowStrike()
	{
		if ( !LocalPlayer || Chosen == Strike.Kinds.None || Inventory.IsValid() && Inventory.ActiveItem != this )
		{
			HideStrike();
			return;
		}
		if ( !_readout.IsValid() ) MakeReadout();
		var raised = Aim > 0.9f;
		// If the window under the weapon's card tells the keys, the lines about keys are left out.
		var told = WeaponCards.TellsKeys( this );
		string state;
		if ( !raised ) state = $"Press [{WeaponKeys.KeyName( "attack2" )}] to zoom.";
		else state = Refusal( out _ ) ?? $"Press [{WeaponKeys.KeyName( "attack1" )}] to call it in.";
		_strikeName.Text = Strike.Title( Chosen );
		_strikeState.Text = state;
		_strikeState.Style.Display = raised || !told ? DisplayMode.Flex : DisplayMode.None;
		_strikeChange.Text = $"Press [{WeaponKeys.KeyName( "reload" )}] to change strike type.";
		_strikeChange.Style.Display = ChangesStrike && !told ? DisplayMode.Flex : DisplayMode.None;
	}

	void MakeReadout()
	{
		_readout = new GameObject( Scene, true, "MCV strike readout" ) { NetworkMode = NetworkMode.Never };
		_readout.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var column = _readout.AddComponent<ScreenPanel>().AddOverlay();
		column.Style.Top = Length.Percent( 80 );
		column.Style.Height = Length.Auto;
		column.Style.FlexDirection = FlexDirection.Column;
		column.Style.AlignItems = Align.Center;
		_strikeName = Line( column, 22 );
		_strikeState = Line( column, 16 );
		_strikeChange = Line( column, 16 );
	}

	static Label Line( Panel parent, int size )
	{
		var line = new Label { Parent = parent };
		line.Style.FontSize = size;
		line.Style.FontWeight = 800;
		line.Style.FontColor = Color.White;
		line.Style.TextAlign = TextAlign.Center;
		line.Style.BackgroundColor = Color.Black.WithAlpha( 0.55f );
		line.Style.PaddingLeft = line.Style.PaddingRight = 12;
		line.Style.PaddingTop = line.Style.PaddingBottom = 4;
		return line;
	}

	void HideStrike()
	{
		if ( _readout.IsValid() ) _readout.Destroy();
		_readout = null;
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	void Call( Vector3 target, Strike.Kinds kind ) => Strike.Call( kind, target, AttackInstigator, MountContent.OfWeapon( this ) );
}
