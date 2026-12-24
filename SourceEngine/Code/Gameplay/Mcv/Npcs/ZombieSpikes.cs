using System;

namespace Source1.Mcv;

/// <summary>Makes a zombie throw sharpened stakes (punji spikes) from a distance, and charge once it is badly hurt.</summary>
[Title( "MCV Zombie Spikes" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieSpikes : ZombieBehaviour
{
	/// <summary>Damage of a spike.</summary>
	[Property] public float Damage { get; set; } = 16;
	/// <summary>Speed of a spike, in inches a second.</summary>
	[Property] public float Velocity { get; set; } = 1220;
	/// <summary>Running speed once the zombie charges, in inches a second.</summary>
	[Property] public float ChargeSpeed { get; set; } = 255;

	// The game's settings have none of these, so the numbers are ours: from how near to how far the zombie throws, in inches, the seconds
	// to wait after a throw, and the share of its health below which it charges.
	const float Nearest = 180, Farthest = 1400, Wait = 3, ChargeHealth = 0.4f;
	[Sync( SyncFlags.FromHost )] bool Throwing { get; set; }
	[Sync( SyncFlags.FromHost )] bool Charging { get; set; }
	/// <summary>Whether the zombie has a spike in its hand.</summary>
	[Sync( SyncFlags.FromHost )] bool Armed { get; set; } = true;
	/// <summary>The clips for throwing and for charging.</summary>
	string _throw, _run;
	// In seconds from the start of the throw: when the spike flies, when the hand has pulled the next one, and when the clip ends.
	float _release, _pull, _length;
	TimeSince _began;
	TimeUntil _next = 1;
	bool _thrown;

	public override string Animation => Throwing ? _throw : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_throw, false), (_run, true)];
	public override string TranslateActivity( string activity ) => Charging && activity == "ACT_RUN" ? _run : null;
	internal override bool HoldsArms => Throwing;
	internal override float? Speed => Charging ? ChargeSpeed : null;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_throw = sequences.FindActivity( "ACT_ATTACK_THROW" );
		_run = sequences.FindActivity( "ACT_RUN_CHARGE" );
		_length = Duration( _throw, 1 );
		_release = Moment( sequences, _throw, "AE_NBZ_ATTACK_THROW", 0.15f );
		_pull = (sequences.Get( _throw )?.Events.LastOrDefault( e => e.Name == "AE_CL_BODYGROUP_SET_VALUE" )?.Cycle ?? 0.65f) * _length;
	}

	protected override void OnUpdate()
	{
		if ( Npc.IsValid() && Npc.Renderer?.Model is { } model && model.Parts.Get( "punji_stick" ) is not null )
			Npc.Renderer.SetBodyGroup( "punji_stick", Armed ? 0 : 1 );
	}

	internal override void Interrupt()
	{
		Throwing = false;
		Armed = true;
		_next = Wait;
	}

	internal override void OnStruck( GameObject victim )
	{
		if ( Charging ) PlaySound( "Vietnam_Zombie_Punji.ChargeHit" );
	}

	public override bool Think( GameObject target )
	{
		if ( Throwing )
		{
			Zombie.Halt( _thrown ? null : target );
			if ( !_thrown && _began >= _release )
			{
				_thrown = true;
				Armed = false;
				if ( target.IsValid() ) Throw( target );
			}
			if ( !Armed && _began >= _pull ) Armed = true;
			// In the rest of the clip the zombie only comes to rest, so it is cut short.
			if ( _began >= _pull + 0.6f || _began >= _length ) Interrupt();
			return true;
		}
		if ( !target.IsValid() || Npc.IsAirborne || _throw is null ) return false;
		if ( !Charging && Npc.Health < Npc.MaxHealth * ChargeHealth && _run is not null )
		{
			Charging = true;
			Zombie.Cry( "Charge" );
		}
		var gap = Zombie.Gap( target );
		if ( Charging || _next > 0 || Zombie.ArmsHeld || gap < Nearest || gap > Farthest
			|| !Zombie.SeesPrey || !CanSee( target ) ) return false;
		Throwing = true;
		_thrown = false;
		_began = 0;
		Zombie.Halt( target );
		return true;
	}

	/// <summary>Throws a spike at where the target will be.</summary>
	void Throw( GameObject target )
	{
		var from = Npc.Renderer.GetAttachment( "weapon_bone" )?.Position ?? Npc.EyePosition;
		// The spike takes a while to get there. It is aimed at where the target will be then, at 70% of their speed,
		// and higher by as much as it will drop.
		var aim = Npcs.CapturePoint( target );
		var time = aim.Distance( from ) / Velocity;
		aim += Sandbox.Npcs.BaseNpc.GetVelocity( target ).WithZ( 0 ) * time * 0.7f + Vector3.Up * (0.5f * ZombieSpike.Drop * time * time);
		var velocity = (aim - from).Normal * Velocity;
		Projectile.Spawn<ZombieSpike>( GameObject, Mount, from, velocity, Damage, 0,
			"models/zombies/us_zombie_punji.mdl", "vietnam_zombies_punji_stick_trail" );
		PlaySound( "Vietnam_Zombie_Punji.SpikeThrow" );
	}
}

/// <summary>A sharpened stake that a zombie has thrown. It stays for a while in the wall that it hits.</summary>
[Hide]
public sealed class ZombieSpike : Projectile
{
	/// <summary>How fast a spike falls, in inches a second squared. Much less than other things do.</summary>
	internal const float Drop = 100;
	/// <summary>Seconds that a spike stays in a wall.</summary>
	const float Stays = 8;
	bool _stuck;
	TimeSince _since;
	protected override float Gravity => Drop;
	protected override float TraceRadius => 2;

	protected override bool Simulate()
	{
		if ( _stuck && _since > Stays ) GameObject.Destroy();
		return !_stuck;
	}

	protected override void Hit( SceneTraceResult tr )
	{
		var flesh = DamageVictim( tr, ["slash"], DamageForce.FromDamage( Damage ) ) && Npcs.IsCharacter( tr.GameObject );
		ZombieEffects.Burst( MountName, flesh ? null : "vietnam_zombies_punji_stick_hitfx", tr.HitPosition, Rotation.LookAt( tr.Normal ),
			$"Vietnam_Zombie_Punji.SpikeHit{(flesh ? "Flesh" : "Wall")}" );
		if ( flesh || !tr.GameObject.IsValid() || tr.GameObject.GetComponentInParent<Rigidbody>() is not null )
		{
			GameObject.Destroy();
			return;
		}
		_stuck = true;
		_since = 0;
		// The spike sticks out of the wall instead of being on its surface.
		WorldPosition = tr.HitPosition - Velocity.Normal * 6;
		Velocity = Vector3.Zero;
	}
}
