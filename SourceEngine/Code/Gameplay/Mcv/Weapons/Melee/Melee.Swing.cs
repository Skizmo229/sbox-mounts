using System;

namespace Source1.Mcv;

/// <summary>The swings of blades and tools: what they hit, how much that hurts, and when the next one can start.</summary>
public sealed partial class Melee
{
	/// <summary>Running makes the blows of fists and tools harder, by up to this fraction.</summary>
	const float MaxRunBonus = 0.5f;
	/// <summary>Least cosine of the angle between the way to the victim and the way they face, for a stab to be deadly.</summary>
	const float MinBackstabDot = 0.475f;
	/// <summary>The katana's three quick swings.</summary>
	static readonly string[] ComboActivities = ["ACT_VM_PRIMARYATTACK", "ACT_VM_SECONDARYATTACK", "ACT_VM_HITCENTER"];

	int _comboCount;
	TimeUntil _comboEnds;
	/// <summary>What the holder's body will show for the next attack.</summary>
	bool _showsHeavySwing;

	bool IsKatana => Script?.ClassName?.Contains( "katana", StringComparison.OrdinalIgnoreCase ) == true;
	float RunDamageScale => 1 + MaxRunBonus * MathX.LerpInverse( Owner.Velocity.Length, GameSpeeds.Walk, GameSpeeds.Sprint );

	/// <param name="isHeavy">Whether it's attack2's swing or stab.</param>
	void Swing( bool isHeavy )
	{
		if ( Script is not { } script ) return;
		var damage = isHeavy ? script.AlternateDamage : Damage;
		var kind = Kind;
		var trace = Sweep( AimRay, GetReach( isHeavy ? script.AlternateRange : script.MeleeRange ) );
		var comboActivity = NextComboActivity( isHeavy );
		var clip = comboActivity is null ? SelectSwingClip( isHeavy, trace.Hit )
			: WeaponViewModel.FindClip( ModelSequences.Of( Setup.ViewModel ), comboActivity );
		SetNextFire( GetSwingInterval( kind, isHeavy, trace.Hit, comboActivity is not null, clip ) );
		if ( isHeavy != _showsHeavySwing ) ShowHeavySwing( isHeavy );
		MeleeSwingEffects( trace.StartPosition, trace.EndPosition, alternate: false, playSound: true, clip: clip );
		if ( HasOwner ) KickView( Firearm.RandomKick( script ) );
		if ( !trace.Hit ) return;
		damage = ComputeDamage( kind, isHeavy, trace, damage );
		MeleeHit( trace, damage, damage * DamageForce.ImpulsePerDamage, HitSoundRole( isHeavy, trace.GameObject ) );
	}

	float GetSwingInterval( Kinds kind, bool isHeavy, bool hit, bool isInCombo, string clip )
	{
		if ( isInCombo ) return _comboCount switch { 1 => 0.5f, 2 => 0.2f, _ => 0.4f };

		// The katana's stab and the quick swings of tools last as long as their animations.
		var lastsClip = kind == Kinds.Blade ? isHeavy && IsKatana : kind == Kinds.Tool && !isHeavy;
		if ( lastsClip && Setup.ViewModel is { } model && WeaponClips.Duration( model, clip ) is > 0 and var duration ) return duration;

		return kind switch
		{
			Kinds.Blade => (isHeavy, hit) switch { (true, true) => 1.1f, (true, false) => 1, (false, true) => 0.5f, _ => 0.4f },
			Kinds.Tool when isHeavy => 1,
			_ => isHeavy ? PrimaryDelay * 2 : PrimaryDelay
		};
	}

	/// <summary>Traces a line, which meets hitboxes and so tells a head from a limb. If that misses, a box as wide as a body.</summary>
	SceneTraceResult Sweep( Ray aim, float range )
	{
		var trace = Scene.Trace.Ray( aim, range ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).AsBullet();
		var line = trace.Run();
		if ( line.Hit ) return line;
		var wide = trace.Size( new BBox( new Vector3( -16, -16, -18 ), new Vector3( 16, 16, 18 ) ) ).Run();
		// Next to a wall the box starts inside it. That is no hit.
		if ( !wide.Hit || !wide.GameObject.IsValid() ) return line;
		if ( wide.StartedSolid && !Npcs.IsCharacter( wide.GameObject ) ) return line;
		return wide;
	}

	/// <param name="damage">The damage in the weapon's script.</param>
	float ComputeDamage( Kinds kind, bool isHeavy, in SceneTraceResult hit, float damage )
	{
		if ( kind == Kinds.Other || !Npcs.IsCharacter( hit.GameObject ) ) return damage;
		var part = hit.Hitbox?.Tags;
		var isHead = part?.Has( "head" ) == true;
		var isLimb = part is not null && IsLimb( part );
		if ( kind == Kinds.Tool && HasOwner )
			damage *= RunDamageScale;
		else if ( kind == Kinds.Blade && isHeavy )
		{
			if ( isHead ) return 150;
			var victim = hit.GameObject.GetComponentInParent<IDamageable>() as Component;
			var toVictim = (victim.WorldPosition - AimRay.Position).WithZ( 0 ).Normal;
			var facing = victim.GetComponent<PlayerController>() is { } player
				? player.EyeAngles.WithPitch( 0 ).Forward : victim.WorldRotation.Forward;
			if ( toVictim.Dot( facing ) > MinBackstabDot ) damage = IsKatana ? 190 : 180;
		}
		if ( isHead ) return isHeavy ? damage + 150 : damage * 1.5f;
		return isLimb ? damage * 0.75f : damage;
	}

	/// <summary>
	/// Whether a hitbox is an arm or a leg. Bodies made for s&amp;box name theirs. Those from Source have hit groups: 4 and 5 are the arms,
	/// 6 and 7 the legs.
	/// </summary>
	internal static bool IsLimb( ITagSet part ) => part.Has( "arm" ) || part.Has( "hand" ) || part.Has( "leg" )
		|| part.Has( "hitgroup_4" ) || part.Has( "hitgroup_5" ) || part.Has( "hitgroup_6" ) || part.Has( "hitgroup_7" );

	/// <summary>The hit sound's name in the weapon's script.</summary>
	static string HitSoundRole( bool isHeavy, GameObject target ) => (isHeavy, Npcs.IsCharacter( target )) switch
	{
		(true, true) => "special1",
		(true, false) => "special2",
		(false, true) => "melee_hit",
		_ => "melee_hit_world"
	};

	/// <summary>The katana's next quick swing. Null for other swings. A stab or a long wait starts the combo over.</summary>
	string NextComboActivity( bool isHeavy )
	{
		if ( isHeavy || !HasOwner || Setup.ViewModel is null || !IsKatana )
		{
			_comboCount = 0;
			return null;
		}
		if ( _comboCount >= ComboActivities.Length || _comboEnds <= 0 ) _comboCount = 0;
		_comboEnds = _comboCount == 0 ? 1 : 0.5f;
		return ComboActivities[_comboCount++];
	}

	/// <summary>Takes the first of several activities that the viewmodel has an animation for. Null if it has none of them.</summary>
	string SelectSwingClip( bool isHeavy, bool hit )
	{
		if ( Setup.ViewModel is not { } model ) return null;
		var sequences = ModelSequences.Of( model );
		string[] activities = (isHeavy, hit) switch
		{
			(true, _) when Kind == Kinds.Tool => ["ACT_VM_FISTS_CHARGE_END", "ACT_VM_SLASH"],
			(true, _) => ["ACT_VM_STAB", "ACT_VM_SECONDARYATTACK", "ACT_VM_SLASH"],
			(false, true) => ["ACT_VM_SLASH", "ACT_VM_HITCENTER", "ACT_VM_PRIMARYATTACK"],
			_ => ["ACT_VM_MISSCENTER", "ACT_VM_MISSCENTER1", "ACT_VM_PRIMARYATTACK"]
		};
		return activities.Select( activity => WeaponViewModel.FindClip( sequences, activity ) ).FirstOrDefault( clip => clip is not null );
	}

	/// <summary>Switches the attack animation of the holder's body between the quick swing and the stab.</summary>
	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ShowHeavySwing( bool isHeavy )
	{
		_showsHeavySwing = isHeavy;
		HumanWeaponPose.SelectAttack( this, Holder?.Renderer, isHeavy );
	}
}
