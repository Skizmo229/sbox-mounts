using System;

namespace Source1.Mcv;

/// <summary>
/// A grenade, a smoke, a Molotov or an explosive charge in the hand. Attack1 throws it overarm and attack2 underarm. Attack2 while crouched
/// rolls it along the ground. A charge has no underarm throw: there attack2 sticks it on something solid within reach.
/// </summary>
public sealed class GrenadeWeapon : ProjectileWeapon, ISkinChoice
{
	/// <summary>What the weapon throws.</summary>
	public enum Payloads { Frag, Smoke, Gas, Molotov, Charge }
	[Property] public Payloads Payload { get; set; }
	/// <summary>
	/// The scripts whose smokes the player can choose from with reload, for a smoke whose colors are spread over several scripts. Null for
	/// only its own script.
	/// </summary>
	[Property] public string[] SmokeScripts { get; set; }
	/// <summary>The place of the chosen smoke in the list of smokes, or -1 for the one that the weapon's own script has.</summary>
	[Sync] public int SmokeChoice { get; set; } = -1;
	readonly WorldDress _dress = new();
	readonly Pace _pace = new();
	ScriptWeapon Script => Setup.Data as ScriptWeapon;

	/// <summary>How far from the eyes an arm reaches to press a charge on something, in units.</summary>
	const float Reach = 84;
	/// <summary>
	/// The share of the clip after which a charge that is set down is in place. The last charge takes the weapon with it when it leaves the
	/// hand, and with that the rest of the clip.
	/// </summary>
	const float Pressed = 0.9f;
	/// <summary>The surface that the charge that is leaving the hand is stuck to, or null if it's thrown.</summary>
	SceneTraceResult? _against;

	public GrenadeWeapon() => Kind = Projectile.Kinds.Grenade;

	/// <summary>A smoke that the weapon can throw: the skin of its model, and the color that goes with that skin.</summary>
	readonly record struct Smoke( int Skin, Color Color );

	List<Smoke> _smokes;

	/// <summary>
	/// The smokes that the weapon can throw, in the order of their skins. There is one or none if the player has no choice. The list is
	/// kept once all of its scripts have been read.
	/// </summary>
	List<Smoke> Smokes
	{
		get
		{
			if ( _smokes is not null ) return _smokes;
			var found = new SortedDictionary<int, Color>();
			var isComplete = true;
			foreach ( var name in SmokeScripts ?? [null] )
			{
				var script = name is null ? Script : ContentMount?.FindWeaponScript( null, null, null, name ) as ScriptWeapon;
				if ( script is null )
				{
					isComplete = false;
					continue;
				}
				AddSmokes( script, found );
			}
			var smokes = found.Select( smoke => new Smoke( smoke.Key, smoke.Value ) ).ToList();
			if ( isComplete ) _smokes = smokes;
			return smokes;
		}
	}

	/// <summary>Adds the colors in a script by their skins.</summary>
	static void AddSmokes( ScriptWeapon script, SortedDictionary<int, Color> found )
	{
		var colors = script.SmokeColors;
		// Without a color, the smoke is the gray that such a grenade is thrown with. The M18's gray is only in a block of its script for
		// another game mode.
		if ( colors.Count == 0 ) found.TryAdd( script.Skin, Canister.Grey );
		// A single color goes with the script's own skin. In a list, each color goes with the skin of the same number.
		for ( var i = 0; i < colors.Count; i++ ) found[colors.Count == 1 ? script.Skin : i] = colors[i];
	}

	/// <summary>The place in the list of the smoke that is thrown.</summary>
	int SmokeIndex => SmokeChoice >= 0 ? SmokeChoice % Smokes.Count
		: Math.Max( Smokes.FindIndex( smoke => smoke.Skin == Script?.Skin ), 0 );
	/// <summary>Whether the player can choose between several smokes.</summary>
	internal bool HasSmokes => Smokes.Count > 1;
	/// <summary>The smoke that is thrown, or null where there is no choice.</summary>
	Smoke? ChosenSmoke => Smokes.Count > 1 ? Smokes[SmokeIndex] : null;

	int ISkinChoice.ChosenSkin => ChosenSmoke?.Skin ?? Script?.Skin ?? 0;

	/// <summary>The hints about keys that this player has seen already.</summary>
	static readonly HashSet<string> _explained = [];

	/// <summary>Whether the player at this machine has the weapon in their hands.</summary>
	bool IsPlayers => HasOwner && !Owner.IsProxy && Holder is not IFighter;

	/// <summary>Changes the smoke when the player presses reload, unless they are throwing.</summary>
	protected override void OnControl()
	{
		base.OnControl();
		if ( !Input.Pressed( "reload" ) || !IsPlayers || Smokes.Count < 2 || IsDeploying || NextPrimaryFire > 0 || !CanPrimaryAttack()
			|| Input.Down( "attack1" ) || Input.Down( "attack2" ) ) return;
		SmokeChoice = (SmokeIndex + 1) % Smokes.Count;
		var names = Script?.SkinNames;
		var (skin, color) = Smokes[SmokeChoice];
		var isNamed = names is not null && skin < names.Length;
		Hint.Show( Scene, isNamed ? $"{names[skin]} smoke" : "Another smoke", HintColor( color ) );
	}

	/// <summary>
	/// The color of the hint that names a smoke. Most smokes are named in their own color. The game's gray smoke (211) and its white one
	/// (224) are nearly alike, so the gray one is named in a darker gray and the white one in pure white.
	/// </summary>
	static Color HintColor( Color smoke )
	{
		// How far the color is from any gray.
		var spread = MathF.Max( smoke.r, MathF.Max( smoke.g, smoke.b ) ) - MathF.Min( smoke.r, MathF.Min( smoke.g, smoke.b ) );
		if ( spread > 0.05f || smoke.r < 0.35f ) return smoke;
		return smoke.r >= 0.86f ? Color.White : new Color( 0.6f, 0.6f, 0.6f );
	}

	protected override bool OwnsUnderhandThrow => true;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_dress.Update( this );
		_pace.Update( this );
	}

	protected override void OnEquipped()
	{
		base.OnEquipped();
		Foley.Heard( this, "player_deploy" );
		if ( !IsPlayers ) return;
		if ( Payload == Payloads.Charge && _explained.Add( "charge" ) )
			WeaponCards.Explain( this, $"Press {WeaponKeys.KeyName( "attack2" )} close to a surface to stick it there" );
		if ( Smokes.Count > 1 && _explained.Add( Script?.SkinNames?[0] ?? "smoke" ) )
			WeaponCards.Explain( this, $"Press {WeaponKeys.KeyName( "reload" )} to change the smoke" );
	}

	protected override void OnHolstered()
	{
		_pace.Restore();
		Foley.Heard( this, "player_holster" );
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		_pace.Restore();
		base.OnDisabled();
	}

	protected override void PlayThrowAnimation( string clip, bool released )
	{
		base.PlayThrowAnimation( clip, released );
		if ( !released ) Foley.Heard( this, "player_grenade_pullpin" );
	}

	// A soldier who has pulled the pin keeps the grenade in their hand while someone is in the way.
	protected override bool CanReleaseNpcThrow() => Holder is not IFighter soldier || soldier.HasRoomToThrow();

	/// <summary>Takes the next grenade in hand after a throw. Soldiers have only the one.</summary>
	protected override void OnRedraw()
	{
		if ( Holder is IFighter ) Inventory?.Remove( this );
		else base.OnRedraw();
	}

	/// <summary>The clip for sticking a charge on something, or null for anything but a charge.</summary>
	string PlantClip => Payload == Payloads.Charge ? WeaponViewModel.Clip( this, "ACT_VM_PLANT" ) : null;

	internal override IEnumerable<(string Name, bool Loop)> AdditionalViewSequences => PlantClip is { } clip ? [(clip, false)] : [];

	public override bool CanSecondaryAttack() => Payload == Payloads.Charge ? CanPrimaryAttack() : base.CanSecondaryAttack();

	public override void SecondaryAttack()
	{
		if ( Payload != Payloads.Charge )
		{
			base.SecondaryAttack();
			return;
		}
		if ( SurfaceInReach( AimRay.Position, AimRay.Forward ) is null )
		{
			if ( IsPlayers ) Hint.Show( Scene, "Get closer to a surface to stick it there" );
			SetNextSecondaryFire( 0.5f );
			return;
		}
		if ( PlantClip is not { } clip ) return;
		var duration = WeaponClips.Duration( Setup.ViewModel, clip );
		Release( clip, duration * Pressed, duration );
	}

	/// <summary>
	/// The surface in front of someone that they can press a charge on, or null if there is none within reach. Walls, floors, props and
	/// vehicles will do, but not the sky and nobody's body.
	/// </summary>
	SceneTraceResult? SurfaceInReach( Vector3 eye, Vector3 forward )
	{
		if ( !Owner.IsValid() ) return null;
		var hit = Scene.Trace.Ray( eye, eye + forward * Reach ).IgnoreGameObjectHierarchy( Owner.GameObject.Root )
			.WithoutTags( "projectile", "trigger", "playerclip" ).Run();
		return hit.Hit && !hit.StartedSolid && !hit.HasTag( "source1_sky" ) && !Npcs.IsCharacter( hit.GameObject ) ? hit : null;
	}

	/// <summary>Where a throw starts and how fast. A soldier's throw goes to their target, whatever way they look.</summary>
	protected override (Vector3 Origin, Vector3 Velocity) LaunchTransform(
		Vector3 eye, Vector3 forward, Vector3 inherited, ThrowStyle style )
	{
		_against = Payload == Payloads.Charge && style != ThrowStyle.Overhand ? SurfaceInReach( eye, forward ) : null;
		if ( Holder is IFighter { ThrowTarget: { } spot } soldier )
		{
			var from = ThrowOrigin( eye, (spot - eye).Normal, 8 );
			return (from, soldier.Toss( from, spot ));
		}
		// Charges are too heavy to go far.
		var strength = Payload == Payloads.Charge ? 0.45f : 1;
		if ( style == ThrowStyle.Roll && Owner.IsValid() )
		{
			var along = forward.WithZ( 0 ).Normal;
			return (CheckThrowPosition( eye, Owner.WorldPosition + Vector3.Up * 10 + along * 18 ), inherited + along * 420 * strength);
		}
		if ( style == ThrowStyle.Lob ) strength *= 0.5f;
		var (direction, speed) = Css.Grenade.ThrowDirection( forward );
		return (ThrowOrigin( eye, direction, 0, style == ThrowStyle.Lob ? -8 : 0 ), inherited + direction * speed * strength);
	}

	protected override Projectile SpawnProjectile( GameObject attacker, Vector3 origin, Vector3 velocity, float damage, float radius )
	{
		if ( Script is not { } script ) return null;
		var mount = MountContent.OfWeapon( this );
		T Throw<T>( string trail = null ) where T : Thrown, new()
		{
			var thrown = Projectile.Spawn<T>( attacker, mount, origin, velocity, script.ExplosionDamage, script.ExplosionRadius,
				ProjectileModel, trail, this, Rotation.Identity );
			thrown.Fuse = script.Fuse.y > 0 ? Game.Random.Float( script.Fuse.x, script.Fuse.y ) : 2;
			thrown.Skin = ((ISkinChoice)this).ChosenSkin;
			thrown.AddComponent<WeaponWeight>().Real = script.Mass;
			return thrown;
		}
		switch ( Payload )
		{
			case Payloads.Smoke or Payloads.Gas:
				var canister = Throw<Canister>();
				canister.Toxic = Payload == Payloads.Gas;
				canister.Color = ChosenSmoke?.Color ?? SmokeColor( script );
				return canister;
			case Payloads.Molotov:
				var bottle = Projectile.Spawn<Molotov>( attacker, mount, origin, velocity, 0, 0,
					ProjectileModel, "weapon_molotov_thrown", this, Rotation.Identity );
				bottle.AddComponent<WeaponWeight>().Real = script.Mass;
				return bottle;
			case Payloads.Charge:
				var charge = Throw<Charge>();
				if ( _against is { } surface ) charge.Stick( surface, AimRay.Forward );
				return charge;
			default:
				var frag = Throw<Frag>( "vietnam_weaponeffect_handgrenade" );
				frag.IgniteRadius = script.IgniteReach;
				return frag;
		}
	}

	/// <summary>The color of the smoke that a script has for its own skin.</summary>
	static Color SmokeColor( ScriptWeapon script ) => script.SmokeColors.Count == 0 ? Canister.Grey
		: script.SmokeColors[Math.Min( script.Skin, script.SmokeColors.Count - 1 )];

	public override void DrawCrosshair( Painter painter, Vector2 center ) => Crosshair.Draw( painter, center, CanPrimaryAttack(), 0 );
}
