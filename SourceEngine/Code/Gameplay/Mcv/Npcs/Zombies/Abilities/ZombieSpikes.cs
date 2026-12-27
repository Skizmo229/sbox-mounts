using System;

namespace Source1.Mcv;

/// <summary>Makes a zombie throw sharpened stakes (punji spikes) from a distance, and charge once it is badly hurt.</summary>
[Title( "MCV Zombie Spikes" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieSpikes : ZombieBehaviour
{
	/// <summary>Damage per spike.</summary>
	[Property] public float Damage { get; set; } = 16;
	/// <summary>In inches per second.</summary>
	[Property] public float SpikeSpeed { get; set; } = 1220;
	/// <summary>Running speed once the zombie charges, in inches per second.</summary>
	[Property] public float ChargeSpeed { get; set; } = 255;

	// Chosen for this mount. The game's settings have none of these.

	/// <summary>In inches.</summary>
	const float MinThrowRange = 180;
	/// <summary>In inches.</summary>
	const float MaxThrowRange = 1400;
	/// <summary>In seconds.</summary>
	const float ThrowCooldown = 3;
	/// <summary>Below this fraction of its health, the zombie stops throwing and charges.</summary>
	const float ChargeHealthFraction = 0.4f;

	[Sync( SyncFlags.FromHost )] bool IsThrowing { get; set; }
	[Sync( SyncFlags.FromHost )] bool IsCharging { get; set; }
	[Sync( SyncFlags.FromHost )] bool HasSpikeInHand { get; set; } = true;
	string _throwClip;
	string _chargeClip;
	/// <summary>Seconds from the start of the throw until the spike flies.</summary>
	float _releaseTime;
	/// <summary>Seconds from the start of the throw until the hand has pulled the next spike.</summary>
	float _nextSpikeTime;
	float _clipDuration;
	TimeSince _sinceStart;
	TimeUntil _nextThrow = 1;
	bool _hasThrown;

	public override string Animation => IsThrowing ? _throwClip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_throwClip, false), (_chargeClip, true)];
	public override string TranslateActivity( string activity ) => IsCharging && activity == "ACT_RUN" ? _chargeClip : null;
	internal override bool KeepsArmsBusy => IsThrowing;
	internal override float? ChaseSpeed => IsCharging ? ChargeSpeed : null;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_throwClip = sequences.FindActivity( "ACT_ATTACK_THROW" );
		_chargeClip = sequences.FindActivity( "ACT_RUN_CHARGE" );
		_clipDuration = Duration( _throwClip, 1 );
		_releaseTime = GetEventTime( sequences, _throwClip, "AE_NBZ_ATTACK_THROW", 0.15f );
		_nextSpikeTime = (sequences.Get( _throwClip )?.Events.LastOrDefault( e => e.Name == "AE_CL_BODYGROUP_SET_VALUE" )?.Cycle ?? 0.65f)
			* _clipDuration;
	}

	protected override void OnUpdate()
	{
		if ( Npc.IsValid() && Npc.Renderer?.Model is { } model && model.Parts.Get( "punji_stick" ) is not null )
			Npc.Renderer.SetBodyGroup( "punji_stick", HasSpikeInHand ? 0 : 1 );
	}

	internal override void Interrupt()
	{
		IsThrowing = false;
		HasSpikeInHand = true;
		_nextThrow = ThrowCooldown;
	}

	internal override void OnClawHit( GameObject victim )
	{
		if ( IsCharging ) PlaySound( "Vietnam_Zombie_Punji.ChargeHit" );
	}

	public override bool Think( GameObject target )
	{
		if ( IsThrowing )
		{
			Zombie.Halt( _hasThrown ? null : target );
			if ( !_hasThrown && _sinceStart >= _releaseTime )
			{
				_hasThrown = true;
				HasSpikeInHand = false;
				if ( target.IsValid() ) Throw( target );
			}
			if ( !HasSpikeInHand && _sinceStart >= _nextSpikeTime ) HasSpikeInHand = true;
			// In the rest of the clip nothing happens anymore, so it is cut short.
			if ( _sinceStart >= _nextSpikeTime + 0.6f || _sinceStart >= _clipDuration ) Interrupt();
			return true;
		}
		if ( !target.IsValid() || Npc.IsAirborne || _throwClip is null ) return false;
		if ( !IsCharging && Npc.Health < Npc.MaxHealth * ChargeHealthFraction && _chargeClip is not null )
		{
			IsCharging = true;
			Zombie.PlayVoice( "Charge" );
		}
		var distance = Zombie.GetGroundDistance( target );
		if ( IsCharging || _nextThrow > 0 || Zombie.AreArmsBusy || distance < MinThrowRange || distance > MaxThrowRange
			|| !Zombie.SeesPrey || !HasLineOfSight( target ) ) return false;
		IsThrowing = true;
		_hasThrown = false;
		_sinceStart = 0;
		Zombie.Halt( target );
		return true;
	}

	void Throw( GameObject target )
	{
		var origin = Npc.Renderer.GetAttachment( "weapon_bone" )?.Position ?? Npc.EyePosition;
		// Leads the target by 70% of their speed, and aims higher by as much as the spike will drop.
		var aim = Npcs.CapturePoint( target );
		var flightTime = aim.Distance( origin ) / SpikeSpeed;
		aim += Sandbox.Npcs.BaseNpc.GetVelocity( target ).WithZ( 0 ) * flightTime * 0.7f
			+ Vector3.Up * (0.5f * ZombieSpike.FallAcceleration * flightTime * flightTime);
		var velocity = (aim - origin).Normal * SpikeSpeed;
		Projectile.Spawn<ZombieSpike>( GameObject, MountName, origin, velocity, Damage, 0,
			"models/zombies/us_zombie_punji.mdl", "vietnam_zombies_punji_stick_trail" );
		PlaySound( "Vietnam_Zombie_Punji.SpikeThrow" );
	}
}
