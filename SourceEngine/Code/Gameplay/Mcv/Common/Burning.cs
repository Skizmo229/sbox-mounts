using System;

namespace Source1.Mcv;

/// <summary>
/// The fire on a character that was set on fire. It does the same damage whatever caused it, and only its duration differs. Setting someone
/// on fire who is burning already changes nothing.
/// </summary>
[Hide]
public sealed class Burning : Component
{
	/// <summary>How long someone burns by default, in seconds.</summary>
	const float Duration = 4;
	/// <summary>The damage that the fire does each time, and the seconds between two times.</summary>
	const float Damage = 3, Interval = 0.2f;
	/// <summary>When the fire goes out.</summary>
	[Sync( SyncFlags.FromHost )] TimeUntil Expires { get; set; }
	/// <summary>When the fire does damage next.</summary>
	TimeUntil _next;
	GameObject _attacker, _weapon, _flames;

	/// <summary>
	/// Sets a character or prop on fire. A prop burns as props do in all the Source games of this mount (<see cref="PropFire"/>).
	/// </summary>
	/// <param name="target">The character or prop. Anything else is left alone.</param>
	/// <param name="attacker">Who is responsible for the damage.</param>
	/// <param name="weapon">What a kill notice shows, or null for the picture of a flame.</param>
	/// <param name="duration">How long a character burns, in seconds.</param>
	internal static void Ignite( GameObject target, GameObject attacker, GameObject weapon, float duration = Duration )
	{
		if ( !Networking.IsHost || !target.IsValid() ) return;
		if ( target.GetComponent<Prop>() is { } prop )
		{
			if ( prop.Health > 0 ) PropFire.Ignite( prop );
			return;
		}
		if ( !Npcs.IsCharacter( target ) || Npcs.HealthOf( target ) is not { Health: > 0 } ) return;
		var burn = target.GetComponent<Burning>();
		if ( !burn.IsValid() )
		{
			burn = target.AddComponent<Burning>();
			target.Network.Refresh( burn );
		}
		if ( burn.Expires > 0 ) return;
		burn._next = Interval;
		burn.Expires = duration;
		burn._attacker = attacker;
		burn._weapon = weapon;
	}

	protected override void OnStart() => KillIcon.Ready( KillIcon.Flame );

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || Expires <= 0 || _next > 0 ) return;
		if ( Npcs.HealthOf( GameObject ) is not { Health: > 0 } health
			|| SourceWaterMap.IsUnderwater( Scene, WorldPosition + Vector3.Up * 24 ) )
		{
			Expires = 0;
			return;
		}
		// Counted from when this damage was due, so that the frame rate doesn't change how much the fire does in all.
		_next = _next + Interval;
		var weapon = _weapon.IsValid() ? _weapon : KillIcon.Named( Scene, KillIcon.Flame );
		var hit = new DamageInfo( Damage, _attacker.IsValid() ? _attacker : null, weapon ) { Position = WorldPosition };
		hit.Tags.Add( "burn" );
		health.OnDamage( hit );
	}

	protected override void OnUpdate()
	{
		var burning = Expires > 0;
		if ( Application.IsDedicatedServer || _flames.IsValid() == burning ) return;
		if ( !burning )
		{
			StopFlames();
			return;
		}
		var renderer = GetComponent<PlayerController>()?.Renderer ?? GetComponentInChildren<SkinnedModelRenderer>();
		if ( renderer.IsValid() ) _flames = MountedEffects.Attach( "burning_character", renderer.GameObject, Rounds.Mount );
	}

	protected override void OnDisabled() => StopFlames();

	void StopFlames()
	{
		if ( _flames.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flames );
		_flames = null;
	}
}
