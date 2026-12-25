using System;

namespace Source1.Mcv;

/// <summary>
/// What a player can change about one of the game's weapons, in the editor's inspector or in the Sandbox game's menu on it (hold C and
/// click the weapon). There are three things: the game's icon in the weapon bar, the card about the weapon when it's picked up, and the
/// old-school pickup that floats and turns above a glow on the ground while nobody carries the weapon.
/// </summary>
[Title( "MCV Weapon Options" )]
[Category( "Source 1" )]
[Icon( "tune" )]
public sealed class WeaponOptions : Component
{
	/// <summary>
	/// The weapon bar shows the game's own icon of the weapon (on by default) instead of a picture of its model. Kill notices always show
	/// the game's icon.
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Title( "MCV HUD Icon" )] public bool GameIcon { get; set; } = true;
	/// <summary>Picking the weapon up shows a card with what the game says about it.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Title( "Stats Card On Pickup" )] public bool StatsCard { get; set; } = true;
	/// <summary>
	/// While nobody carries the weapon, it floats and turns above a glow on the ground, and players take it by walking into it.
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Title( "Spinning Pickup" )] public bool Spins { get; set; }

	// These numbers for the floating pickup are this mount's own. The game has no such pickup.
	/// <summary>How far the bottom of the weapon floats above the ground, and how far it bobs up and down from there, in units.</summary>
	const float Lift = 18, Bob = 3;
	/// <summary>How fast the weapon turns, in degrees a second, and how often it bobs up and down a second.</summary>
	const float TurnSpeed = 90, BobSpeed = 0.5f;
	/// <summary>Seconds that the weapon takes to rise from where it lay to where it floats.</summary>
	const float RiseTime = 0.6f;
	/// <summary>
	/// A thrown weapon is left to land before it floats. It counts as landed when it's slower than <see cref="Settled"/>, in units a
	/// second, or after this many seconds.
	/// </summary>
	const float LandTime = 1.5f, Settled = 40;

	/// <summary>The point on the ground below the weapon while it floats.</summary>
	[Sync( SyncFlags.FromHost )] Vector3 Ground { get; set; }
	/// <summary>Whether the weapon floats now.</summary>
	[Sync( SyncFlags.FromHost )] bool Hovering { get; set; }

	Weapon Weapon => GetComponent<Weapon>( true );

	protected override void OnUpdate()
	{
		ShowIcon();
		ShowFloating();
	}

	protected override void OnFixedUpdate()
	{
		if ( Networking.IsHost ) Float();
	}

	protected override void OnDisabled() => RemoveGlow();

	protected override void OnDestroy()
	{
		RemoveGlow();
		if ( Networking.IsHost && _stilled && GetComponent<Rigidbody>( true ) is { } body ) body.MotionEnabled = true;
	}

	#region Icon

	/// <summary>The icon that the weapon had by itself, and whether it has been noted.</summary>
	Texture _ownIcon;
	bool _hasOwnIcon;

	/// <summary>
	/// Gives the weapon the icon that the option asks for. The game's icon points left here, as the Sandbox game's own do. Another class
	/// calls this too for carried weapons that are put away, as those don't update.
	/// </summary>
	internal void ShowIcon()
	{
		if ( Application.IsDedicatedServer || Weapon is not { } weapon ) return;
		if ( !_hasOwnIcon )
		{
			(_ownIcon, _hasOwnIcon) = (weapon.DisplayIcon, true);
			// A new weapon has no icon yet (HasLateWeaponPictures in the mount), and someone who joins later gets the weapon with the game's
			// icon on it already. In both cases the weapon's own icon is the picture of its prefab.
			var isGameIcon = _ownIcon is null || Pictures.IsIcon( _ownIcon.ResourcePath );
			if ( isGameIcon && GameObject.PrefabInstanceSource is { Length: > 0 } prefab ) _ownIcon = Texture.Load( $"thumb:{prefab}" );
		}
		var script = WeaponCards.Script( weapon );
		var gameIcon = script is null ? null : Facts?.BarIcon( script );
		if ( gameIcon is not null ) KillNoticeIcons.Note( Facts.Icon( script ), gameIcon, _ownIcon );
		var icon = GameIcon && gameIcon is not null ? gameIcon : _ownIcon;
		if ( weapon.DisplayIcon != icon ) weapon.DisplayIcon = icon;
	}

	/// <summary>What the game's files say about its weapons, or null while the game isn't mounted.</summary>
	internal static WeaponFacts Facts =>
		Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true } mount ? mount.WeaponFacts : null;

	#endregion

	#region Floating pickup

	/// <summary>On the host: whether this component has stopped the weapon's body from moving by itself.</summary>
	bool _stilled;
	/// <summary>On the host: whether nobody carried the weapon at the last step, and since when.</summary>
	bool _wasFree;
	TimeSince _free;
	/// <summary>On the host: where the weapon rises from and to, and since when.</summary>
	Vector3 _from, _to;
	TimeSince _rising;

	/// <summary>On the host: lifts the weapon off the ground while nobody carries it, and holds it there.</summary>
	void Float()
	{
		var weapon = Weapon;
		var body = GetComponent<Rigidbody>( true );
		var free = weapon.IsValid() && !weapon.IsHeld && weapon.Inventory is null && !GameObject.IsDestroyed;
		if ( free && !_wasFree ) _free = 0;
		_wasFree = free;

		if ( !Spins || !free || !body.IsValid() )
		{
			if ( Hovering ) Hovering = false;
			if ( _stilled && body.IsValid() ) body.MotionEnabled = true;
			_stilled = false;
			return;
		}

		if ( !Hovering )
		{
			StartFloating( body );
			return;
		}

		if ( !_stilled )
		{
			// Something else has moved the weapon, such as a physics gun.
			Hovering = false;
			return;
		}
		if ( body.MotionEnabled )
		{
			// A tool has picked the weapon up and let it go. It floats again from where that was.
			_stilled = false;
			Hovering = false;
			return;
		}
		if ( _rising <= RiseTime ) WorldPosition = Vector3.Lerp( _from, _to, Sandbox.Utility.Easing.EaseOut( _rising / RiseTime ) );
	}

	/// <summary>On the host: makes the weapon float, once it has landed.</summary>
	void StartFloating( Rigidbody body )
	{
		if ( body.MotionEnabled && body.Velocity.Length > Settled && _free < LandTime ) return;
		if ( Bounds() is not { } bounds ) return;
		var ground = GroundUnder( bounds.Center );
		body.Velocity = body.AngularVelocity = Vector3.Zero;
		body.MotionEnabled = false;
		_stilled = true;
		Ground = ground;
		Hovering = true;
		// The weapon floats level, facing the way it lay, with the bottom of its model above the ground.
		_from = WorldPosition;
		_to = WorldPosition.WithZ( ground.z + Lift - LocalBounds().Mins.z );
		WorldRotation = Rotation.FromYaw( WorldRotation.Yaw() );
		_rising = 0;
	}

	/// <summary>The box around the model in the weapon's own space.</summary>
	BBox LocalBounds()
	{
		var renderer = Weapon?.DroppedGameObject?.GetComponent<SkinnedModelRenderer>( true );
		return renderer?.Model is { IsError: false } model ? model.Bounds : BBox.FromPositionAndSize( 0, 8 );
	}

	/// <summary>The box around the model in the world, or null while the model hasn't loaded.</summary>
	BBox? Bounds()
	{
		var renderer = Weapon?.DroppedGameObject?.GetComponent<SkinnedModelRenderer>( true );
		return renderer is { Model: { IsError: false } } ? renderer.Bounds : null;
	}

	/// <summary>The point on the ground below another point.</summary>
	Vector3 GroundUnder( Vector3 point )
	{
		var trace = Scene.Trace.Ray( point + Vector3.Up * 8, point + Vector3.Down * 2048 ).IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "player", "npc", "trigger", "weapon", "projectile", "debris", "playerclip" ).Run();
		return trace.Hit ? trace.EndPosition : point + Vector3.Down * Lift;
	}

	/// <summary>The glow below the weapon, on this machine.</summary>
	GameObject _glow;
	SpriteRenderer _glowSprite;
	PointLight _glowLight;
	/// <summary>Whether this machine has turned the model, so that it has to be put straight afterward.</summary>
	bool _spinning;

	/// <summary>On every machine: turns the model, bobs it up and down, and draws the glow below it.</summary>
	void ShowFloating()
	{
		var model = Weapon?.DroppedGameObject;
		var hovering = Hovering && model.IsValid() && Weapon is { IsHeld: false };
		if ( !hovering )
		{
			if ( _spinning && model.IsValid() ) model.LocalTransform = global::Transform.Zero;
			_spinning = false;
			RemoveGlow();
			return;
		}

		// The model turns around its middle, so that it stays in place.
		_spinning = true;
		var pivot = LocalBounds().Center;
		var turn = Rotation.FromYaw( Time.Now * TurnSpeed % 360 );
		var bob = MathF.Sin( Time.Now * BobSpeed * MathF.Tau ) * Bob;
		model.LocalTransform = new global::Transform( pivot - turn * pivot + Vector3.Up * bob, turn );

		if ( Application.IsDedicatedServer ) return;
		if ( !_glow.IsValid() ) MakeGlow();
		if ( !_glow.IsValid() ) return;
		_glow.WorldPosition = Ground + Vector3.Up * 0.5f;
		// The glow gets brighter and dimmer as the weapon bobs.
		var strength = 0.75f + 0.25f * MathF.Sin( Time.Now * BobSpeed * MathF.Tau );
		if ( _glowSprite.IsValid() ) _glowSprite.Color = (GlowColor * 1.5f).WithAlpha( strength );
		if ( _glowLight.IsValid() ) _glowLight.LightColor = GlowColor * (1.5f * strength);
	}

	/// <summary>The color of the glow: a warm light, like the lamps in the game's maps.</summary>
	static readonly Color GlowColor = new( 1, 0.85f, 0.55f );

	void MakeGlow()
	{
		_glow = new GameObject( true, "MCV pickup glow" ) { NetworkMode = NetworkMode.Never };
		_glow.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_glow.WorldRotation = Rotation.LookAt( Vector3.Up );
		_glowSprite = MountedEffects.AddSprite( _glow, "sprites/light_glow02_add", "mcv", useViewModelLayer: false );
		if ( _glowSprite.IsValid() )
		{
			_glowSprite.Billboard = SpriteRenderer.BillboardMode.None;
			_glowSprite.Size = 48;
		}
		var light = new GameObject( _glow, true, "light" ) { NetworkMode = NetworkMode.Never, LocalPosition = Vector3.Up * 6 };
		_glowLight = light.AddComponent<PointLight>();
		_glowLight.Radius = 80;
		_glowLight.Shadows = false;
	}

	void RemoveGlow()
	{
		if ( _glow.IsValid() ) _glow.Destroy();
		_glow = null;
	}

	#endregion
}

/// <summary>
/// Keeps the icons of all carried weapons as their options say. Weapons that are put away don't update, so they can't do it themselves.
/// </summary>
public sealed class WeaponOptionIcons : GameObjectSystem<WeaponOptionIcons>
{
	TimeUntil _next;

	public WeaponOptionIcons( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, Apply, nameof( WeaponOptionIcons ) );

	void Apply()
	{
		if ( Application.IsDedicatedServer || Sandbox.Mounting.Directory.Get( "mcv" ) is not { IsMounted: true } ) return;
		if ( !_next )
		{
			ShowNew();
			return;
		}
		_next = 0.25f;
		foreach ( var inventory in Scene.GetAll<BaseInventoryComponent>() )
			foreach ( var item in inventory.Items )
				item.GetComponent<WeaponOptions>( true )?.ShowIcon();
	}

	/// <summary>
	/// Gives weapons that were just picked up their first icon, before the weapon bar draws them. Carried items are children of the
	/// inventory's object. Looking there every frame is cheap, while <see cref="BaseInventoryComponent.Items"/> searches everything below it.
	/// </summary>
	void ShowNew()
	{
		foreach ( var inventory in Scene.GetAll<BaseInventoryComponent>() )
			foreach ( var item in inventory.GameObject.Children )
				if ( item.GetComponent<Weapon>( true ) is { DisplayIcon: null } ) item.GetComponent<WeaponOptions>( true )?.ShowIcon();
	}
}
