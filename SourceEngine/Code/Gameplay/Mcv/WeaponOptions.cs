using System;

namespace Source1.Mcv;

/// <summary>
/// What a player can change about one of the game's weapons: in the editor's inspector, or in the Sandbox game's menu on it (hold C
/// and click it). The game's icon in the weapon bar, the card about the weapon when it's picked up, and the old-school pickup that floats
/// and turns above a glow on the ground while nobody carries it.
/// </summary>
[Title( "MCV Weapon Options" )]
[Category( "Source 1" )]
[Icon( "tune" )]
public sealed class WeaponOptions : Component
{
	/// <summary>The weapon bar shows the game's own icon of it (on by default) instead of a picture of its model. Kill notices always show the game's icon.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Title( "MCV HUD Icon" )] public bool GameIcon { get; set; } = true;
	/// <summary>Picking it up shows the card with what the game says about it.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Title( "Stats Card On Pickup" )] public bool StatsCard { get; set; } = true;
	/// <summary>While nobody carries it, it floats and turns above a glow on the ground, and is taken by walking into it.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Title( "Spinning Pickup" )] public bool Spins { get; set; }

	// Ours: how the floating pickup looks.
	/// <summary>Units between the ground and the bottom of the weapon, and how far it bobs up and down from there.</summary>
	const float Lift = 18, Bob = 3;
	/// <summary>Degrees a second, and bobs a second.</summary>
	const float TurnSpeed = 90, BobSpeed = 0.5f;
	/// <summary>Seconds it takes to rise from where it lay to where it floats.</summary>
	const float RiseTime = 0.6f;
	/// <summary>A thrown weapon is left to land first, for as long as this, while it's still moving faster than <see cref="Settled"/>.</summary>
	const float LandTime = 1.5f, Settled = 40;

	/// <summary>The point on the ground under it while it floats there.</summary>
	[Sync( SyncFlags.FromHost )] Vector3 Ground { get; set; }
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

	Texture _ownIcon;
	bool _hasOwnIcon;

	/// <summary>Puts the icon asked for on the weapon, pointing left as the Sandbox game's own do. Runs for carried weapons that are put away too, which don't update.</summary>
	internal void ShowIcon()
	{
		if ( Application.IsDedicatedServer || Weapon is not { } weapon ) return;
		if ( !_hasOwnIcon )
		{
			(_ownIcon, _hasOwnIcon) = (weapon.DisplayIcon, true);
			// Someone who joins later is sent the weapon with the game's icon on it already.
			if ( (_ownIcon is null || WeaponFacts.IsIcon( _ownIcon.ResourcePath )) && GameObject.PrefabInstanceSource is { Length: > 0 } prefab ) _ownIcon = Texture.Load( $"thumb:{prefab}" );
		}
		var script = WeaponCards.Script( weapon );
		var game = script is null ? null : Facts?.BarIcon( script );
		if ( game is not null ) KillNoticeIcons.Note( Facts.Icon( script ), game, _ownIcon );
		var icon = GameIcon && game is not null ? game : _ownIcon;
		if ( weapon.DisplayIcon != icon ) weapon.DisplayIcon = icon;
	}

	internal static WeaponFacts Facts => Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true } mount ? mount.WeaponFacts : null;

	#endregion

	#region Floating pickup

	bool _stilled;
	TimeSince _free;
	bool _wasFree;
	Vector3 _from, _to;
	TimeSince _rising;

	/// <summary>On the host: lifts it off the ground and holds it there while nobody carries it.</summary>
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
			// A thrown one lands first.
			if ( body.MotionEnabled && body.Velocity.Length > Settled && _free < LandTime ) return;
			if ( Bounds() is not { } bounds ) return;
			var ground = GroundUnder( bounds.Center );
			body.Velocity = body.AngularVelocity = Vector3.Zero;
			body.MotionEnabled = false;
			_stilled = true;
			Ground = ground;
			Hovering = true;
			// Level, facing the way it lay, with the bottom of its model above the ground.
			_from = WorldPosition;
			_to = WorldPosition.WithZ( ground.z + Lift - LocalBounds().Mins.z );
			WorldRotation = Rotation.FromYaw( WorldRotation.Yaw() );
			_rising = 0;
			return;
		}

		if ( !_stilled )
		{
			// Something else moved it, such as a physics gun.
			Hovering = false;
			return;
		}
		if ( body.MotionEnabled )
		{
			// A tool picked it up and let go: it floats again where it was let go.
			_stilled = false;
			Hovering = false;
			return;
		}
		if ( _rising <= RiseTime ) WorldPosition = Vector3.Lerp( _from, _to, Sandbox.Utility.Easing.EaseOut( _rising / RiseTime ) );
	}

	/// <summary>The model's box in the weapon's own space.</summary>
	BBox LocalBounds()
	{
		var renderer = Weapon?.DroppedGameObject?.GetComponent<SkinnedModelRenderer>( true );
		return renderer?.Model is { IsError: false } model ? model.Bounds : BBox.FromPositionAndSize( 0, 8 );
	}

	BBox? Bounds() => Weapon?.DroppedGameObject?.GetComponent<SkinnedModelRenderer>( true ) is { Model: { IsError: false } } renderer ? renderer.Bounds : null;

	Vector3 GroundUnder( Vector3 point )
	{
		var trace = Scene.Trace.Ray( point + Vector3.Up * 8, point + Vector3.Down * 2048 ).IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "player", "npc", "trigger", "weapon", "projectile", "debris", "playerclip" ).Run();
		return trace.Hit ? trace.EndPosition : point + Vector3.Down * Lift;
	}

	GameObject _glow;
	SpriteRenderer _glowSprite;
	PointLight _glowLight;
	bool _spinning;

	/// <summary>On every machine: turns and bobs the model, and draws the glow under it.</summary>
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

		// About the middle of the model, so that it turns in place.
		_spinning = true;
		var pivot = LocalBounds().Center;
		var turn = Rotation.FromYaw( Time.Now * TurnSpeed % 360 );
		var bob = MathF.Sin( Time.Now * BobSpeed * MathF.Tau ) * Bob;
		model.LocalTransform = new global::Transform( pivot - turn * pivot + Vector3.Up * bob, turn );

		if ( Application.IsDedicatedServer ) return;
		if ( !_glow.IsValid() ) MakeGlow();
		if ( !_glow.IsValid() ) return;
		_glow.WorldPosition = Ground + Vector3.Up * 0.5f;
		// It breathes with the bob.
		var strength = 0.75f + 0.25f * MathF.Sin( Time.Now * BobSpeed * MathF.Tau );
		if ( _glowSprite.IsValid() ) _glowSprite.Color = (GlowColor * 1.5f).WithAlpha( strength );
		if ( _glowLight.IsValid() ) _glowLight.LightColor = GlowColor * (1.5f * strength);
	}

	/// <summary>A warm light, like the lamps in the game's maps.</summary>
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

/// <summary>Keeps the icons of carried weapons as their options say, as those put away don't update by themselves.</summary>
public sealed class WeaponOptionIcons : GameObjectSystem<WeaponOptionIcons>
{
	TimeUntil _next;

	public WeaponOptionIcons( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, Apply, nameof( WeaponOptionIcons ) );

	void Apply()
	{
		if ( !_next || Application.IsDedicatedServer || Sandbox.Mounting.Directory.Get( "mcv" ) is not { IsMounted: true } ) return;
		_next = 0.25f;
		foreach ( var inventory in Scene.GetAll<BaseInventoryComponent>() )
			foreach ( var item in inventory.Items )
				item.GetComponent<WeaponOptions>( true )?.ShowIcon();
	}
}

/// <summary>
/// The Sandbox game's kill notices show the weapon's picture from the weapon bar, which is a picture of its model unless
/// <see cref="WeaponOptions.GameIcon"/> is on. This puts the game's own icon in their place, so kill notices always show it.
/// Only pictures of this game's weapons are on the list, so other games' kill notices are left as they are.
/// </summary>
public sealed class KillNoticeIcons : GameObjectSystem<KillNoticeIcons>
{
	static readonly Dictionary<Texture, Texture> _byPicture = new( ReferenceEqualityComparer.Instance );
	static readonly Dictionary<string, Texture> _byPath = new( StringComparer.OrdinalIgnoreCase );
	const string Done = "mcv-kill-icon";

	public KillNoticeIcons( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 10, Swap, nameof( KillNoticeIcons ) );

	/// <summary>
	/// The game's icon of a weapon, and the pictures that the weapon bar can have of it: the same icon pointing left, or one of its model. The
	/// icon is listed as well, so that a notice that has it already is turned too. The path is for notices sent from another machine.
	/// </summary>
	internal static void Note( Texture icon, params Texture[] pictures )
	{
		if ( !icon.IsValid() ) return;
		foreach ( var shown in pictures.Append( icon ) )
		{
			if ( shown is null ) continue;
			_byPicture[shown] = icon;
			if ( !string.IsNullOrEmpty( shown.ResourcePath ) ) _byPath[shown.ResourcePath] = icon;
		}
	}

	void Swap()
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var feed in Scene.GetAll<PanelComponent>() )
		{
			if ( feed.GetType().Name != "Feed" || feed.Panel is not { } root ) continue;
			foreach ( var panel in root.Descendants )
			{
				if ( !panel.HasClass( "icon" ) || panel.HasClass( Done ) || panel.Style.BackgroundImage is not { } picture ) continue;
				if ( !_byPicture.TryGetValue( picture, out var icon ) && (string.IsNullOrEmpty( picture.ResourcePath ) || !_byPath.TryGetValue( picture.ResourcePath, out icon )) )
				{
					// What isn't a weapon has the game's picture from the start.
					if ( !WeaponFacts.IsPicture( picture.ResourcePath ) ) continue;
					icon = picture;
				}
				if ( picture != icon ) panel.Style.SetBackgroundImage( icon );
				panel.Style.AspectRatio = (float)icon.Width / icon.Height;
				// The feed mirrors every weapon icon (its own point the other way); the game's icons are shown as drawn (the user's choice).
				panel.Style.Set( "transform", "none" );
				panel.AddClass( Done );
			}
		}
	}
}
