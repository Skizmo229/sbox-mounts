using System;

namespace Source1.Mcv;

/// <summary>Makes a fat zombie vomit on enemies close in front of it, which hurts and blinds them.</summary>
[Title( "MCV Zombie Vomit" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieVomit : ZombieBehaviour
{
	/// <summary>Damage every half second.</summary>
	[Property] public float Damage { get; set; } = 5;
	/// <summary>Seconds after an attack before the next one.</summary>
	[Property] public float Cooldown { get; set; } = 18;
	/// <summary>Seconds that the vomit keeps coming.</summary>
	[Property] public float SpewDuration { get; set; } = 2;
	/// <summary>Seconds that the vomit stays in a player's eyes.</summary>
	[Property] public float BlindDuration { get; set; } = 6;
	/// <summary>In inches.</summary>
	[Property] public float Reach { get; set; } = 96;
	/// <summary>Full angle of the cone that the vomit covers, in degrees.</summary>
	[Property] public float ConeAngle { get; set; } = 50;
	[Property] public string ParticleEffect { get; set; } = "zombies_fat_vomit";
	/// <summary>Color over the view of a player with vomit in the eyes.</summary>
	[Property] public Color BlindColor { get; set; } = new( 0.35f, 0.38f, 0.08f, 0.75f );

	/// <summary>In seconds. Chosen for this mount: the game has no setting for it.</summary>
	const float DamageInterval = 0.5f;
	/// <summary>Whether the vomit is coming out now.</summary>
	[Sync( SyncFlags.FromHost )] bool IsSpewing { get; set; }
	string _clip;
	/// <summary>Seconds from the start of the clip until the vomit comes out.</summary>
	float _releaseTime;
	float _clipDuration;
	bool _isAttacking;
	bool _hasSpewed;
	TimeSince _sinceStart;
	TimeUntil _nextAttack = 2;
	TimeUntil _nextDamage;
	GameObject _effect;

	public override IEnumerable<string> GestureChoices => [_clip];
	internal override bool KeepsArmsBusy => _isAttacking;
	internal override float? ChaseSpeed => _isAttacking ? Zombie.WalkSpeed * 0.5f : null;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = FindGesture( model, sequences, "ACT_GESTURE_VOMIT_ATTACK1" );
		_releaseTime = GetEventTime( sequences, _clip, "AE_NBZ_ATTACK_THROW", 0.4f );
		_clipDuration = Duration( _clip, 1 );
	}

	internal override void Interrupt()
	{
		IsSpewing = _isAttacking = false;
		_nextAttack = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( !_isAttacking )
		{
			if ( _clip is null || !target.IsValid() || _nextAttack > 0 || Zombie.AreArmsBusy
				|| Zombie.GetGroundDistance( target ) > Reach || !HasLineOfSight( target ) ) return false;
			_isAttacking = true;
			_hasSpewed = false;
			_sinceStart = 0;
			PlayGesture( _clip );
			return false;
		}
		if ( !_hasSpewed && _sinceStart >= _releaseTime )
		{
			_hasSpewed = IsSpewing = true;
			_nextDamage = 0.15f;
			PlaySound( $"{Zombie.SoundPrefix}.Vomit" );
		}
		if ( IsSpewing && _nextDamage <= 0 )
		{
			_nextDamage = DamageInterval;
			HitVictims();
		}
		if ( _sinceStart >= _releaseTime + SpewDuration ) IsSpewing = false;
		if ( _sinceStart >= Math.Max( _releaseTime + SpewDuration, _clipDuration ) ) Interrupt();
		return false;
	}

	void HitVictims()
	{
		foreach ( var victim in FindVictims( WorldPosition + Vector3.Up * 40, Reach + 24 ).ToArray() )
		{
			var toVictim = (victim.WorldPosition - WorldPosition).WithZ( 0 );
			// The nearer someone is, the wider an angle they take up. They are hit even if their middle is a little outside the cone.
			var halfAngle = ConeAngle * 0.5f + MathF.Atan2( 16, Math.Max( toVictim.Length, 1 ) ).RadianToDegree();
			if ( Vector3.GetAngle( WorldRotation.Forward.WithZ( 0 ), toVictim ) > halfAngle || !HasLineOfSight( victim ) ) continue;
			Npc.Damage( victim, Npc.EyePosition, Npcs.CapturePoint( victim ), "acid", Damage );
			ZombieEffects.BlindPlayer( victim, BlindColor, BlindDuration );
		}
	}

	protected override void OnUpdate() => ShowEffectWhile( IsSpewing, ref _effect, ParticleEffect, "eyes" );

	protected override void OnDisabled() => NpcEffects.Stop( ref _effect );
}
