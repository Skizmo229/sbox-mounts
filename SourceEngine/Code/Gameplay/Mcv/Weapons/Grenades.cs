using System;

namespace Source1.Mcv;

/// <summary>
/// Anything thrown: attack1 overarm, attack2 underarm, and attack2 while crouched along the ground. A charge has no underarm throw, and
/// attack2 sticks it on something solid within reach instead.
/// </summary>
public sealed class GrenadeWeapon : ProjectileWeapon, ISkinChoice
{
	public enum Payloads { Frag, Smoke, Gas, Molotov, Charge }
	[Property] public Payloads Payload { get; set; }
	/// <summary>The scripts of the smokes that reload changes between, where its own isn't all of them.</summary>
	[Property] public string[] SmokeScripts { get; set; }
	/// <summary>Which of its smokes it throws, or less than nothing for the one its script gives.</summary>
	[Sync] public int SmokeChoice { get; set; } = -1;
	readonly WorldDress _dress = new();
	readonly Pace _pace = new();
	ScriptWeapon Script => Setup.Data as ScriptWeapon;

	// How far an arm reaches to press a charge on something, from the eyes.
	const float Reach = 84;
	// How far into the clip of setting one down it's in place. The last one takes the weapon with it, and what's left of the clip.
	const float Pressed = 0.9f;
	SceneTraceResult? _against;

	public GrenadeWeapon() => Kind = Projectile.Kinds.Grenade;

	/// <summary>A smoke it can throw: the skin of its model, and the colour that skin goes with.</summary>
	readonly record struct Smoke( int Skin, Color Color );

	List<Smoke> _smokes;

	/// <summary>The smokes, by their skin. One or none where there is no choice.</summary>
	List<Smoke> Smokes
	{
		get
		{
			if ( _smokes is not null ) return _smokes;
			var found = new SortedDictionary<int, Color>();
			var complete = true;
			foreach ( var name in SmokeScripts ?? [null] )
			{
				var script = name is null ? Script : ContentMount?.FindWeaponScript( null, null, null, name ) as ScriptWeapon;
				if ( script is null )
				{
					complete = false;
					continue;
				}
				// A script with one colour has it for its own skin, and one with none the grey it's thrown with (the M18's is only in a
				// block for another game mode). With a list, each colour is its skin's.
				if ( script.SmokeColors.Count == 0 ) found.TryAdd( script.Skin, Canister.Grey );
				for ( var i = 0; i < script.SmokeColors.Count; i++ ) found[script.SmokeColors.Count == 1 ? script.Skin : i] = script.SmokeColors[i];
			}
			var smokes = found.Select( smoke => new Smoke( smoke.Key, smoke.Value ) ).ToList();
			if ( complete ) _smokes = smokes;
			return smokes;
		}
	}

	int SmokeIndex => SmokeChoice >= 0 ? SmokeChoice % Smokes.Count : Math.Max( Smokes.FindIndex( smoke => smoke.Skin == Script?.Skin ), 0 );
	internal bool HasSmokes => Smokes.Count > 1;
	Smoke? ChosenSmoke => Smokes.Count > 1 ? Smokes[SmokeIndex] : null;

	int ISkinChoice.ChosenSkin => ChosenSmoke?.Skin ?? Script?.Skin ?? 0;

	static string Key( string action ) => Input.GetButtonOrigin( action )?.ToUpperInvariant();
	static readonly HashSet<string> _explained = [];

	bool IsPlayers => HasOwner && !Owner.IsProxy && Holder is not IFighter;

	protected override void OnControl()
	{
		base.OnControl();
		if ( !Input.Pressed( "reload" ) || !IsPlayers || Smokes.Count < 2 || IsDeploying || NextPrimaryFire > 0 || !CanPrimaryAttack()
			|| Input.Down( "attack1" ) || Input.Down( "attack2" ) ) return;
		SmokeChoice = (SmokeIndex + 1) % Smokes.Count;
		var names = Script?.SkinNames;
		var (skin, color) = Smokes[SmokeChoice];
		Hint.Show( Scene, names is not null && skin < names.Length ? $"{names[skin]} smoke" : "Another smoke", HintColor( color ) );
	}

	/// <summary>
	/// The colour a smoke is named in. The game's grey smoke (211) and white one (224) are nearly alike, so the grey is named in a darker grey and the
	/// white in pure white. Coloured and dark ones are named in their own colour.
	/// </summary>
	static Color HintColor( Color smoke )
	{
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
		if ( IsPlayers && Payload == Payloads.Charge && _explained.Add( "charge" ) ) WeaponCards.Explain( this, $"Press {Key( "attack2" )} close to a surface to stick it there" );
		if ( IsPlayers && Smokes.Count > 1 && _explained.Add( Script?.SkinNames?[0] ?? "smoke" ) ) WeaponCards.Explain( this, $"Press {Key( "reload" )} to change the smoke" );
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

	// The pin is out, but it stays in the hand while someone is in the way.
	protected override bool CanReleaseNpcThrow() => Holder is not IFighter soldier || soldier.HasRoomToThrow();

	protected override void OnRedraw()
	{
		if ( Holder is IFighter ) Inventory?.Remove( this );
		else base.OnRedraw();
	}

	string PlantClip => Payload == Payloads.Charge && Setup.ViewModel is { } model ? WeaponViewModel.Clip( ModelSequences.Of( model ), "ACT_VM_PLANT" ) : null;

	internal override IEnumerable<(string Name, bool Loop)> AdditionalViewSequences => PlantClip is { } clip ? [(clip, false)] : [];

	public override bool CanSecondaryAttack() => Payload == Payloads.Charge ? CanPrimaryAttack() : base.CanSecondaryAttack();

	public override void SecondaryAttack()
	{
		if ( Payload != Payloads.Charge )
		{
			base.SecondaryAttack();
			return;
		}
		if ( Within( AimRay.Position, AimRay.Forward ) is null )
		{
			if ( IsPlayers ) Hint.Show( Scene, "Get closer to a surface to stick it there" );
			SetNextSecondaryFire( 0.5f );
			return;
		}
		if ( PlantClip is not { } clip ) return;
		var duration = WeaponClips.Duration( Setup.ViewModel, clip );
		Release( clip, duration * Pressed, duration );
	}

	/// <summary>What a charge can be pressed on: walls, floors, props and vehicles, but nobody.</summary>
	SceneTraceResult? Within( Vector3 eye, Vector3 forward )
	{
		if ( !Owner.IsValid() ) return null;
		var hit = Scene.Trace.Ray( eye, eye + forward * Reach ).IgnoreGameObjectHierarchy( Owner.GameObject.Root ).WithoutTags( "projectile", "trigger", "playerclip" ).Run();
		return hit.Hit && !hit.StartedSolid && !hit.HasTag( "source1_sky" ) && !Npcs.IsCharacter( hit.GameObject ) ? hit : null;
	}

	protected override (Vector3 Origin, Vector3 Velocity) LaunchTransform( Vector3 eye, Vector3 forward, Vector3 inherited, ThrowStyle style )
	{
		_against = Payload == Payloads.Charge && style != ThrowStyle.Overhand ? Within( eye, forward ) : null;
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
			var thrown = Projectile.Spawn<T>( attacker, mount, origin, velocity, script.ExplosionDamage, script.ExplosionRadius, ProjectileModel, trail, this, Rotation.Identity );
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
				canister.Color = ChosenSmoke?.Color ?? (script.SmokeColors.Count == 0 ? Canister.Grey : script.SmokeColors[Math.Min( script.Skin, script.SmokeColors.Count - 1 )]);
				return canister;
			case Payloads.Molotov:
				var bottle = Projectile.Spawn<Molotov>( attacker, mount, origin, velocity, 0, 0, ProjectileModel, "weapon_molotov_thrown", this, Rotation.Identity );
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

	public override void DrawCrosshair( Painter painter, Vector2 center ) => Crosshair.Draw( painter, center, CanPrimaryAttack(), 0 );
}

/// <summary>A grenade in flight, with the fuse and skin its script gives it.</summary>
public abstract class Thrown : Css.Grenade
{
	internal float Fuse { get; set; } = 4;
	[Sync( SyncFlags.FromHost )] public int Skin { get; set; }
	protected override float Lifetime => Fuse;
	protected override string BounceSound => "HEGrenade.Bounce";
	Model _dressed;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Give( GameObject, Weapon );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model || model == _dressed ) return;
		_dressed = model;
		ScriptWeapon.DressSkin( Renderer, Skin );
	}
}

[Hide]
public sealed class Frag : Thrown
{
	internal float IgniteRadius { get; set; }
	protected internal override BlastMode Blast => BlastMode.PropFalloff;

	protected override void Expire()
	{
		ExplosiveRound.Shake( WorldPosition, Radius * 2, 128, IgniteRadius > 0 ? 0.3f : 0.6f );
		Blasts.Ignite( Scene, WorldPosition, IgniteRadius, Attacker, Weapon.IsValid() ? Weapon.GameObject : null );
		if ( IgniteRadius > 0 ) Explode( particle: "vietnam_explosion_m34grenade", rotation: Blasts.Facing( Scene, "m34grenade", WorldPosition ), sound: "M34GrenadeExplosionEffect.Sound" );
		else Explode( particle: Blasts.Particle( Scene, MountName, "handgrenade", WorldPosition ), sound: "BaseGrenade.Explode" );
	}
}

/// <summary>C4 and dynamite: thrown, dropped or stuck on something, then nine seconds to leave.</summary>
[Hide]
public sealed class Charge : Thrown
{
	protected internal override BlastMode Blast => BlastMode.PropFalloff;
	SoundHandle _fuse;
	bool Electric => ModelPath?.Contains( "c4", StringComparison.OrdinalIgnoreCase ) == true;

	// The blast looks for who it reaches from a little off the surface, not from inside it.
	const float Clear = 2;
	[Sync( SyncFlags.FromHost )] bool Stuck { get; set; }
	[Sync( SyncFlags.FromHost )] GameObject Support { get; set; }
	[Sync( SyncFlags.FromHost )] Transform Place { get; set; }
	bool _supported;
	bool _held;

	/// <summary>Presses it flat on a surface, lying level on a wall and across the view on a floor. It goes where that goes.</summary>
	internal void Stick( SceneTraceResult surface, Vector3 view )
	{
		var across = surface.Normal.Cross( MathF.Abs( surface.Normal.z ) > 0.7f ? view : Vector3.Up ).Normal;
		WorldTransform = new Transform( surface.EndPosition + surface.Normal * Clear, Rotation.LookAt( surface.Normal, across ), WorldScale );
		Transform.ClearInterpolation();
		_supported = surface.GameObject.IsValid();
		if ( _supported )
		{
			Support = surface.GameObject;
			Place = Support.WorldTransform.ToLocal( WorldTransform );
		}
		Stuck = true;
		Hold();
		Placed();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Placed()
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( Electric ? "Weapon_C4_Demolition.Plant" : "Weapon_Dynamite_Demolition.Plant", MountName ) is { } sound ) Sound.Play( sound, WorldPosition );
	}

	void Hold()
	{
		if ( _held == Stuck ) return;
		_held = Stuck;
		if ( GetComponent<Rigidbody>() is { } body && body.IsValid() ) body.MotionEnabled = !Stuck;
		if ( GetComponent<BoxCollider>() is { } box && box.IsValid() ) box.IsTrigger = Stuck;
	}

	protected override bool Simulate()
	{
		if ( !Stuck ) return true;
		// It drops when what it was on is gone.
		if ( _supported && !Support.IsValid() ) Stuck = false;
		else if ( _supported ) WorldTransform = Support.WorldTransform.ToWorld( Place );
		Hold();
		return true;
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		Hold();
		if ( !Stuck || !Visual.IsValid() || !Renderer.IsValid() || Renderer.Model is not { IsError: false } model ) return;
		// Drawn where its place is now. Its own transform is a physics step behind a vehicle that's moving.
		if ( Support.IsValid() ) Visual.WorldTransform = Support.WorldTransform.ToWorld( Place ).ToWorld( Flat( model ) );
		else Visual.LocalTransform = Flat( model );
	}

	/// <summary>The model laid on its broadest side, its light or fuse away from the surface, with that surface behind it.</summary>
	static Transform Flat( Model model )
	{
		var size = model.Bounds.Size;
		Vector3[] axes = [Vector3.Forward, Vector3.Left, Vector3.Up];
		float Length( Vector3 axis ) => MathF.Abs( size.Dot( axis ) );
		var thin = axes.MinBy( Length );
		var turned = Rotation.LookAt( thin * (Fitting( model ).Dot( thin ) < model.Bounds.Center.Dot( thin ) ? -1 : 1), axes.MaxBy( Length ) ).Inverse;
		return new Transform( Vector3.Forward * (Length( thin ) / 2 - Clear) - turned * model.Bounds.Center, turned );
	}

	static Vector3 Fitting( Model model ) => model.Attachments.All.FirstOrDefault()?.WorldTransform.Position ?? model.Bounds.Center;

	protected override void AttachTrail( Vector3 tail )
	{
		MountedEffects.Attach( Electric ? "vietnam_weaponeffect_c4_blinklight" : "vietnam_weaponeffect_dynamite_fuse", Visual, MountName, new Transform( tail ) );
		if ( Sounds.Sound( Electric ? "Weapon_C4.TickingLoop" : "Weapon_C4.FuseBurningLoop", MountName ) is { } sound ) _fuse = GameObject.PlaySound( sound );
	}

	protected override void Expire()
	{
		ExplosiveRound.Shake( WorldPosition, Radius * 2, 128, 0.3f );
		Explode( particle: Blasts.Particle( Scene, MountName, "artillery", WorldPosition ), sound: "BaseExplosionEffect.Sound" );
	}

	protected override void OnDisabled()
	{
		_fuse?.Stop();
		base.OnDisabled();
	}
}

/// <summary>A smoke or gas canister. Gas hurts everyone in it without a mask.</summary>
[Hide]
public sealed class Canister : Thrown, ISmokeCloud
{
	const float Burn = 20;
	// How far its cloud hides people, as the game has it for smoke and gas alike.
	const float Screen = 166;
	[Sync( SyncFlags.FromHost )] public bool Toxic { get; set; }
	[Sync( SyncFlags.FromHost )] public Color Color { get; set; } = Color.White;
	[Sync( SyncFlags.FromHost )] bool Lit { get; set; }
	protected override string BounceSound => "SmokeGrenade.Bounce";
	TimeSince _lit;
	TimeUntil _nextHarm;
	GameObject _smoke;
	SoundHandle _hiss;

	/// <summary>The smoke of a canister whose script names no colour.</summary>
	internal static readonly Color Grey = new( 0.827f, 0.827f, 0.827f );

	protected override void Expire()
	{
		if ( !Lit )
		{
			Lit = true;
			_lit = 0;
			AddComponent<SmokeScreen>().Radius = Screen;
			return;
		}
		if ( _lit > Burn )
		{
			GameObject.Destroy();
			return;
		}
		if ( !Toxic || _nextHarm > 0 || _lit < 2 ) return;
		_nextHarm = 1;
		var reached = new HashSet<GameObject>();
		foreach ( var found in Scene.FindInPhysics( new Sphere( WorldPosition, Radius * 0.5f ) ) )
		{
			if ( found.GetComponentInParent<IDamageable>() is not Component victim || !reached.Add( victim.GameObject ) ) continue;
			if ( !Npcs.IsCharacter( victim.GameObject ) || GasMask.Wears( victim.GameObject ) ) continue;
			var harm = new DamageInfo( Damage * 0.25f, Attacker.IsValid() ? Attacker : GameObject, GameObject ) { Position = WorldPosition, Origin = WorldPosition };
			harm.Tags.Add( "gas" );
			((IDamageable)victim).OnDamage( harm );
		}
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Lit || _smoke.IsValid() || Application.IsDedicatedServer || !Visual.IsValid() ) return;
		if ( !Networking.IsHost ) _lit = 0;
		// As in the game: the colour-coded smoke, whose clouds take the colour from the grenade. The script's colour is gamma-encoded and the
		// game raises it to 2.2 first (client.dll); sparks and flash keep their own colours.
		_smoke = MountedEffects.Attach( Toxic ? "vietnam_gasgrenade_attached" : "vietnam_smokegrenade_colorcoded", GameObject, MountName );
		if ( !_smoke.IsValid() ) return;
		var linear = new Color( MathF.Pow( Color.r, 2.2f ), MathF.Pow( Color.g, 2.2f ), MathF.Pow( Color.b, 2.2f ), Color.a );
		foreach ( var effect in _smoke.GetComponentsInChildren<ParticleEffect>( true ) )
			if ( effect.GameObject.Tags.Has( SourceParticlePrefabLoader.ControlPointColorTag ) ) effect.Tint = linear;
		var canister = Toxic ? "Weapon_M6A1" : "Weapon_M18";
		if ( Sounds.Sound( $"{canister}.Sound", MountName ) is { } start ) Sound.Play( start, WorldPosition );
		if ( Sounds.Sound( $"{canister}.SoundLoop", MountName ) is { } loop ) _hiss = GameObject.PlaySound( loop );
	}

	protected override void OnDisabled()
	{
		_hiss?.Stop( 1 );
		base.OnDisabled();
	}

	float ISmokeCloud.FogAlpha( Vector3 eye ) => !Lit ? 0
		: (1 - eye.Distance( WorldPosition ) / (Radius * 0.5f)).Clamp( 0, 1 ) * (_lit / 4f).Clamp( 0, 1 ) * ((Burn - _lit) / 4f).Clamp( 0, 1 );
}

[Hide]
public sealed class Molotov : Csgo.FireGrenadeProjectile
{
	protected override string BounceSound => "HEGrenade.Bounce";

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Give( GameObject, Weapon );
	}

	protected override void OnLit( GroundFire fire ) => KillIcon.Pass( GameObject, fire.GameObject );
}
