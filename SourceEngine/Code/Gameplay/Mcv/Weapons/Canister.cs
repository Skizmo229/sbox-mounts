using System;

namespace Source1.Mcv;

/// <summary>A smoke or gas grenade that has been thrown. Gas hurts everyone in its cloud who has no gas mask on.</summary>
[Hide]
public sealed class Canister : Thrown, ISmokeCloud
{
	/// <summary>Seconds that it gives off smoke.</summary>
	const float Burn = 20;
	/// <summary>How far its cloud hides people, in units. The game has the same distance for smoke and gas.</summary>
	const float Screen = 166;
	/// <summary>Whether it's gas and not smoke.</summary>
	[Sync( SyncFlags.FromHost )] public bool Toxic { get; set; }
	/// <summary>The color of the smoke, as the game's script has it.</summary>
	[Sync( SyncFlags.FromHost )] public Color Color { get; set; } = Color.White;
	/// <summary>Whether its fuse has burned down, so that it gives off smoke.</summary>
	[Sync( SyncFlags.FromHost )] bool Lit { get; set; }
	protected override string BounceSound => "SmokeGrenade.Bounce";
	TimeSince _lit;
	TimeUntil _nextHarm;
	GameObject _smoke;
	SoundHandle _hiss;

	/// <summary>The color of the smoke if the script has none.</summary>
	internal static readonly Color Grey = new( 0.827f, 0.827f, 0.827f );

	/// <summary>
	/// Runs again and again from the end of the fuse on: it starts the smoke, has gas hurt people, and ends the canister.
	/// </summary>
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
		// Gas hurts once a second, from two seconds after it starts.
		if ( !Toxic || _nextHarm > 0 || _lit < 2 ) return;
		_nextHarm = 1;
		HarmPeople();
	}

	/// <summary>Hurts everyone in the gas who has no mask on.</summary>
	void HarmPeople()
	{
		var reached = new HashSet<GameObject>();
		foreach ( var found in Scene.FindInPhysics( new Sphere( WorldPosition, Radius * 0.5f ) ) )
		{
			if ( found.GetComponentInParent<IDamageable>() is not Component victim || !reached.Add( victim.GameObject ) ) continue;
			if ( !Npcs.IsCharacter( victim.GameObject ) || GasMask.Wears( victim.GameObject ) ) continue;
			var harm = new DamageInfo( Damage * 0.25f, Attacker.IsValid() ? Attacker : GameObject, GameObject )
			{
				Position = WorldPosition,
				Origin = WorldPosition
			};
			harm.Tags.Add( "gas" );
			((IDamageable)victim).OnDamage( harm );
		}
	}

	/// <summary>Shows the smoke once the canister is lit, and starts its sounds.</summary>
	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Lit || _smoke.IsValid() || Application.IsDedicatedServer || !Visual.IsValid() ) return;
		if ( !Networking.IsHost ) _lit = 0;
		// As in the game, the clouds of the color-coded smoke take the grenade's color, and the sparks and the flash keep their own. The
		// script's color is gamma-encoded, and the game raises it to the power of 2.2 first (client.dll).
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

	/// <summary>How much of an eye's view the smoke takes up, from 0 to 1. It fades in and out over four seconds.</summary>
	float ISmokeCloud.FogAlpha( Vector3 eye )
	{
		if ( !Lit ) return 0;
		var closeness = (1 - eye.Distance( WorldPosition ) / (Radius * 0.5f)).Clamp( 0, 1 );
		return closeness * (_lit / 4f).Clamp( 0, 1 ) * ((Burn - _lit) / 4f).Clamp( 0, 1 );
	}
}
