using System;

namespace Source1.Mcv;

/// <summary>Makes a fat zombie throw up over whoever is close in front of it. That hurts them and gets in their eyes.</summary>
[Title( "MCV Zombie Vomit" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieVomit : ZombieBehaviour
{
	/// <summary>Damage of each hit. The vomit hits twice a second.</summary>
	[Property] public float Damage { get; set; } = 5;
	/// <summary>Seconds to wait after an attack before the next one.</summary>
	[Property] public float Cooldown { get; set; } = 18;
	/// <summary>Seconds that the vomit keeps coming.</summary>
	[Property] public float Length { get; set; } = 2;
	/// <summary>Seconds that the vomit stays in the eyes.</summary>
	[Property] public float BlindTime { get; set; } = 6;
	/// <summary>How far the vomit reaches, in inches.</summary>
	[Property] public float Reach { get; set; } = 96;
	/// <summary>The full angle of the cone that the vomit covers, in degrees.</summary>
	[Property] public float Cone { get; set; } = 50;
	/// <summary>The particle effect of the vomit.</summary>
	[Property] public string Particle { get; set; } = "zombies_fat_vomit";
	/// <summary>The color that covers the view of someone with vomit in the eyes.</summary>
	[Property] public Color Tint { get; set; } = new( 0.35f, 0.38f, 0.08f, 0.75f );

	// Seconds between two hits. The game's settings don't have this, so the number is ours.
	const float Interval = 0.5f;
	/// <summary>Whether the vomit is coming out now, on every machine.</summary>
	[Sync( SyncFlags.FromHost )] bool Spewing { get; set; }
	string _clip;
	// In seconds: when the vomit comes out after the clip starts, and how long the clip is.
	float _release, _length;
	// Whether the attack is going on, and whether the vomit has come out in this attack.
	bool _heaving, _spewed;
	TimeSince _began;
	// Time until the next attack may start, and until the vomit hits again.
	TimeUntil _next = 2, _nextHarm;
	GameObject _stream;

	public override IEnumerable<string> GestureChoices => [_clip];
	internal override bool HoldsArms => _heaving;
	internal override float? Speed => _heaving ? Zombie.WalkSpeed * 0.5f : null;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = FindGesture( model, sequences, "ACT_GESTURE_VOMIT_ATTACK1" );
		_release = Moment( sequences, _clip, "AE_NBZ_ATTACK_THROW", 0.4f );
		_length = Duration( _clip, 1 );
	}

	internal override void Interrupt()
	{
		Spewing = _heaving = false;
		_next = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( !_heaving )
		{
			if ( _clip is null || !target.IsValid() || _next > 0 || Zombie.ArmsHeld
				|| Zombie.Gap( target ) > Reach || !CanSee( target ) ) return false;
			_heaving = true;
			_spewed = false;
			_began = 0;
			PlayGesture( _clip );
			return false;
		}
		if ( !_spewed && _began >= _release )
		{
			_spewed = Spewing = true;
			_nextHarm = 0.15f;
			PlaySound( $"{Zombie.Cries}.Vomit" );
		}
		if ( Spewing && _nextHarm <= 0 )
		{
			_nextHarm = Interval;
			foreach ( var victim in Victims( WorldPosition + Vector3.Up * 40, Reach + 24 ).ToArray() )
			{
				var toward = (victim.WorldPosition - WorldPosition).WithZ( 0 );
				// Someone close to the zombie takes up a wider angle, and is hit even if their middle is a little outside the cone.
				var half = Cone * 0.5f + MathF.Atan2( 16, Math.Max( toward.Length, 1 ) ).RadianToDegree();
				if ( Vector3.GetAngle( WorldRotation.Forward.WithZ( 0 ), toward ) > half || !CanSee( victim ) ) continue;
				Npc.Damage( victim, Npc.EyePosition, Npcs.CapturePoint( victim ), "acid", Damage );
				ZombieEffects.Blind( victim, Tint, BlindTime );
			}
		}
		if ( _began >= _release + Length ) Spewing = false;
		if ( _began >= Math.Max( _release + Length, _length ) ) Interrupt();
		return false;
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var show = Spewing && Npc.IsValid() && Npc.Health > 0;
		if ( show && !_stream.IsValid() ) _stream = MountedEffects.Attach( Particle, Anchor( "eyes" ), Mount );
		else if ( !show && _stream.IsValid() ) Stop();
	}

	void Stop()
	{
		if ( _stream.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _stream );
		_stream = null;
	}

	protected override void OnDisabled() => Stop();
}
