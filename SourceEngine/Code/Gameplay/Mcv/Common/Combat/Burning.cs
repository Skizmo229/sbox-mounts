using System;

namespace Source1.Mcv;

/// <summary>
/// The fire on a character. Whatever caused it, it does the same damage each second, and only the duration differs. A second fire on
/// someone who burns already changes nothing.
/// </summary>
[Hide]
public sealed class Burning : Component
{
	/// <summary>In seconds.</summary>
	const float DefaultDuration = 4;
	const float DamagePerTick = 3;
	const float TickInterval = 0.2f;

	[Sync( SyncFlags.FromHost )] TimeUntil Expires { get; set; }
	TimeUntil _nextDamage;
	GameObject _attacker, _weapon, _flames;

	/// <summary>
	/// Sets a character or prop on fire, on the host. A prop burns as in the other Source games of this mount (<see cref="PropFire"/>).
	/// </summary>
	/// <param name="weapon">What the kill notice shows, or null for a flame.</param>
	internal static void Ignite( GameObject target, GameObject attacker, GameObject weapon, float duration = DefaultDuration )
	{
		if ( !Networking.IsHost || !target.IsValid() ) return;
		if ( target.GetComponent<Prop>() is { } prop )
		{
			if ( prop.Health > 0 ) PropFire.Ignite( prop );
			return;
		}
		if ( !Npcs.IsCharacter( target ) || Npcs.HealthOf( target ) is not { Health: > 0 } ) return;
		var burning = target.GetComponent<Burning>();
		if ( !burning.IsValid() )
		{
			burning = target.AddComponent<Burning>();
			target.Network.Refresh( burning );
		}
		if ( burning.Expires > 0 ) return;
		burning._nextDamage = TickInterval;
		burning.Expires = duration;
		burning._attacker = attacker;
		burning._weapon = weapon;
	}

	protected override void OnStart() => KillIcon.Preload( KillIcon.Flame );

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || Expires <= 0 || _nextDamage > 0 ) return;
		if ( Npcs.HealthOf( GameObject ) is not { Health: > 0 } health
			|| SourceWaterMap.IsUnderwater( Scene, WorldPosition + Vector3.Up * 24 ) )
		{
			Expires = 0;
			return;
		}
		// Counted from when this tick was due, so that the frame rate doesn't change the total damage.
		_nextDamage = _nextDamage + TickInterval;
		var weapon = _weapon.IsValid() ? _weapon : KillIcon.GetDamageSource( Scene, KillIcon.Flame );
		var damage = new DamageInfo( DamagePerTick, _attacker.IsValid() ? _attacker : null, weapon ) { Position = WorldPosition };
		damage.Tags.Add( "burn" );
		health.OnDamage( damage );
	}

	protected override void OnUpdate()
	{
		var isBurning = Expires > 0;
		if ( Application.IsDedicatedServer || _flames.IsValid() == isBurning ) return;
		if ( !isBurning )
		{
			StopFlames();
			return;
		}
		var renderer = GetComponent<PlayerController>()?.Renderer ?? GetComponentInChildren<SkinnedModelRenderer>();
		if ( renderer.IsValid() ) _flames = MountedEffects.Attach( "burning_character", renderer.GameObject, McvMount.Ident );
	}

	protected override void OnDisabled() => StopFlames();

	void StopFlames()
	{
		if ( _flames.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flames );
		_flames = null;
	}
}
