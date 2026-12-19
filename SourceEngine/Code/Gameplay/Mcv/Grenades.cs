using System;

namespace Source1.Mcv;

/// <summary>Anything thrown: attack1 overarm, attack2 underarm, and attack2 while crouched along the ground.</summary>
public sealed class GrenadeWeapon : ProjectileWeapon
{
	public enum Payloads { Frag, Smoke, Gas, Molotov, Charge }
	[Property] public Payloads Payload { get; set; }
	readonly WorldDress _dress = new();
	readonly Pace _pace = new();
	ScriptWeapon Script => Setup.Data as ScriptWeapon;

	public GrenadeWeapon() => Kind = Projectile.Kinds.Grenade;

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
	protected override bool CanReleaseNpcThrow() => Holder is not Soldier soldier || soldier.HasRoomToThrow();

	protected override void OnRedraw()
	{
		if ( Holder is Soldier ) Inventory?.Remove( this );
		else base.OnRedraw();
	}

	protected override (Vector3 Origin, Vector3 Velocity) LaunchTransform( Vector3 eye, Vector3 forward, Vector3 inherited, ThrowStyle style )
	{
		if ( Holder is Soldier { ThrowTarget: { } spot } soldier )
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
			thrown.Skin = script.Skin;
			return thrown;
		}
		switch ( Payload )
		{
			case Payloads.Smoke or Payloads.Gas:
				var canister = Throw<Canister>();
				canister.Toxic = Payload == Payloads.Gas;
				canister.Color = script.SmokeColors.Count == 0 ? Canister.Grey : script.SmokeColors[Math.Min( script.Skin, script.SmokeColors.Count - 1 )];
				return canister;
			case Payloads.Molotov:
				return Projectile.Spawn<Molotov>( attacker, mount, origin, velocity, 0, 0, ProjectileModel, "weapon_molotov_thrown", this, Rotation.Identity );
			case Payloads.Charge:
				return Throw<Charge>();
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
		Blasts.Ignite( Scene, WorldPosition, IgniteRadius, Attacker, Weapon.IsValid() ? Weapon.GameObject : null, 20 );
		if ( IgniteRadius > 0 ) Explode( particle: "vietnam_explosion_m34grenade", sound: "M34GrenadeExplosionEffect.Sound" );
		else Explode( particle: Blasts.Particle( Scene, MountName, "handgrenade", WorldPosition ), sound: "BaseGrenade.Explode" );
	}
}

/// <summary>C4 and dynamite: thrown or dropped, then nine seconds to leave.</summary>
[Hide]
public sealed class Charge : Thrown
{
	protected internal override BlastMode Blast => BlastMode.PropFalloff;
	SoundHandle _fuse;
	bool Electric => ModelPath?.Contains( "c4", StringComparison.OrdinalIgnoreCase ) == true;

	protected override void AttachTrail( Vector3 tail )
	{
		MountedEffects.Attach( Electric ? "vietnam_weaponeffect_c4_blinklight" : "vietnam_weaponeffect_dynamite_fuse", Visual, MountName, new Transform( tail ) );
		if ( Sounds.Sound( Electric ? "Weapon_C4.TickingLoop" : "Weapon_C4.FuseBurningLoop", MountName ) is { } sound ) _fuse = GameObject.PlaySound( sound );
	}

	protected override void Expire() => Explode( particle: Blasts.Particle( Scene, MountName, "artillery", WorldPosition ), sound: "BaseExplosionEffect.Sound" );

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
		_smoke = MountedEffects.Attach( Toxic ? "vietnam_gasgrenade_attached" : "vietnam_smokegrenade_attached", GameObject, MountName );
		if ( !_smoke.IsValid() ) return;
		foreach ( var effect in _smoke.GetComponentsInChildren<ParticleEffect>( true ) ) effect.Tint = Color;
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
}
