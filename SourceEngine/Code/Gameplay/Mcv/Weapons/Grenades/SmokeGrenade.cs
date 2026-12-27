using System;

namespace Source1.Mcv;

/// <summary>A thrown smoke or gas grenade. Gas hurts everyone in the cloud who wears no gas mask.</summary>
[Hide]
public sealed class SmokeGrenade : ThrownGrenade, ISmokeCloud
{
	/// <summary>In seconds, from the end of the fuse.</summary>
	const float SmokeDuration = 20;
	/// <summary>
	/// Radius of the cloud that NPCs can't see through. The game has the same number for smoke and gas. The fog on players' screens and the
	/// gas reach half of the script's radius instead.
	/// </summary>
	const float ScreenRadius = 166;
	/// <summary>For scripts that name no color.</summary>
	internal static readonly Color DefaultSmokeColor = new( 0.827f, 0.827f, 0.827f );

	[Sync( SyncFlags.FromHost )] public bool IsGas { get; set; }
	/// <summary>The color in the weapon's script, gamma-encoded.</summary>
	[Sync( SyncFlags.FromHost )] public Color SmokeColor { get; set; } = Color.White;
	/// <summary>Whether the fuse has burned down.</summary>
	[Sync( SyncFlags.FromHost )] bool IsLit { get; set; }

	TimeSince _sinceLit;
	TimeUntil _nextDamage;
	GameObject _smokeEffect;
	SoundHandle _hissSound;

	protected override string BounceSound => "SmokeGrenade.Bounce";

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsLit || _smokeEffect.IsValid() || Application.IsDedicatedServer || !Visual.IsValid() ) return;
		if ( !Networking.IsHost ) _sinceLit = 0;
		// As in the game, only the clouds of the color-coded smoke take the grenade's color. Its sparks and its flash keep their own. The
		// game raises the script's color to the power of 2.2 (client.dll).
		var effectName = IsGas ? "vietnam_gasgrenade_attached" : "vietnam_smokegrenade_colorcoded";
		_smokeEffect = MountedEffects.Attach( effectName, GameObject, MountName );
		if ( !_smokeEffect.IsValid() ) return;
		var linear = new Color(
			MathF.Pow( SmokeColor.r, 2.2f ), MathF.Pow( SmokeColor.g, 2.2f ), MathF.Pow( SmokeColor.b, 2.2f ), SmokeColor.a );
		foreach ( var effect in _smokeEffect.GetComponentsInChildren<ParticleEffect>( true ) )
			if ( effect.GameObject.Tags.Has( SourceParticlePrefabLoader.ControlPointColorTag ) ) effect.Tint = linear;
		var soundPrefix = IsGas ? "Weapon_M6A1" : "Weapon_M18";
		if ( Sounds.Sound( $"{soundPrefix}.Sound", MountName ) is { } start ) Sound.Play( start, WorldPosition );
		if ( Sounds.Sound( $"{soundPrefix}.SoundLoop", MountName ) is { } loop ) _hissSound = GameObject.PlaySound( loop );
	}

	protected override void OnDisabled()
	{
		_hissSound?.Stop( 1 );
		base.OnDisabled();
	}

	/// <summary>Called on every tick after the fuse has burned down. Lights the canister, and later destroys it.</summary>
	protected override void Expire()
	{
		if ( !IsLit )
		{
			IsLit = true;
			_sinceLit = 0;
			AddComponent<SmokeScreen>().Radius = ScreenRadius;
			return;
		}
		if ( _sinceLit > SmokeDuration )
		{
			GameObject.Destroy();
			return;
		}
		// Gas starts to hurt after two seconds, and then once a second.
		if ( !IsGas || _nextDamage > 0 || _sinceLit < 2 ) return;
		_nextDamage = 1;
		DamageCharacters();
	}

	void DamageCharacters()
	{
		var reached = new HashSet<GameObject>();
		foreach ( var found in Scene.FindInPhysics( new Sphere( WorldPosition, Radius * 0.5f ) ) )
		{
			if ( found.GetComponentInParent<IDamageable>() is not Component victim || !reached.Add( victim.GameObject ) ) continue;
			if ( !Npcs.IsCharacter( victim.GameObject ) || GasMask.IsWearing( victim.GameObject ) ) continue;
			var damage = new DamageInfo( Damage * 0.25f, Attacker.IsValid() ? Attacker : GameObject, GameObject )
			{
				Position = WorldPosition,
				Origin = WorldPosition
			};
			damage.Tags.Add( "gas" );
			((IDamageable)victim).OnDamage( damage );
		}
	}

	/// <summary>Fades in and out over four seconds.</summary>
	float ISmokeCloud.FogAlpha( Vector3 eye )
	{
		if ( !IsLit ) return 0;
		var closeness = (1 - eye.Distance( WorldPosition ) / (Radius * 0.5f)).Clamp( 0, 1 );
		return closeness * (_sinceLit / 4f).Clamp( 0, 1 ) * ((SmokeDuration - _sinceLit) / 4f).Clamp( 0, 1 );
	}
}
