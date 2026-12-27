namespace Source1.Mcv;

/// <summary>
/// What a player can set on each of the game's weapons, in the editor's inspector or in the Sandbox game's context menu (hold C and click
/// the weapon): the icon in the weapon bar, the card on pickup, and the old-school pickup that floats and turns above a glow.
/// </summary>
[Title( "MCV Weapon Options" )]
[Category( "Source 1" )]
[Icon( "tune" )]
public sealed partial class WeaponOptions : Component
{
	/// <summary>
	/// The weapon bar shows the game's own icon of the weapon instead of a picture of its model. Kill notices always show the game's icon.
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Title( "MCV HUD Icon" )] public bool GameIcon { get; set; } = true;
	/// <summary>Picking the weapon up shows a card with facts about it.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Title( "Stats Card On Pickup" )] public bool StatsCard { get; set; } = true;
	/// <summary>
	/// While nobody carries the weapon, it floats and turns above a glow on the ground, and players take it by walking into it.
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Title( "Spinning Pickup" )] public bool Spins { get; set; }

	/// <summary>The weapon's icon without this component.</summary>
	Texture _ownIcon;
	bool _hasOwnIcon;

	Weapon Weapon => GetComponent<Weapon>( true );

	/// <summary>Null while the game isn't mounted.</summary>
	internal static WeaponFacts Facts => MilitaryConflictVietnam.Mounted?.WeaponFacts;

	protected override void OnUpdate()
	{
		UpdateIcon();
		AnimateFloating();
	}

	protected override void OnFixedUpdate()
	{
		if ( Networking.IsHost ) UpdateFloating();
	}

	protected override void OnDisabled() => _glow.Remove();

	protected override void OnDestroy()
	{
		_glow.Remove();
		if ( Networking.IsHost && _isBodyFrozen && GetComponent<Rigidbody>( true ) is { } body ) body.MotionEnabled = true;
	}

	/// <summary>Also called by <see cref="WeaponOptionIconSystem"/>, because weapons that are put away don't update.</summary>
	internal void UpdateIcon()
	{
		if ( Application.IsDedicatedServer || Weapon is not { } weapon ) return;
		if ( !_hasOwnIcon )
		{
			(_ownIcon, _hasOwnIcon) = (weapon.DisplayIcon, true);
			// A new weapon has no icon yet (see SourceGameMount.DefersWeaponIcons), and on the machine of someone who joins later it
			// may already have the game's icon. In both cases its own icon is the thumbnail of its prefab.
			var isGameIcon = _ownIcon is null || EquipmentIcons.IsIcon( _ownIcon.ResourcePath );
			if ( isGameIcon && GameObject.PrefabInstanceSource is { Length: > 0 } prefab ) _ownIcon = Texture.Load( $"thumb:{prefab}" );
		}
		var script = WeaponCardSystem.FindScript( weapon );
		var gameIcon = script is null ? null : Facts?.GetBarIcon( script );
		if ( gameIcon is not null ) KillNoticeIconSystem.Register( Facts.GetIcon( script ), gameIcon, _ownIcon );
		var icon = GameIcon && gameIcon is not null ? gameIcon : _ownIcon;
		if ( weapon.DisplayIcon != icon ) weapon.DisplayIcon = icon;
	}
}
