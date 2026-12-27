namespace Source1.Mcv;

/// <summary>A blow with the gun, or a stab with its bayonet.</summary>
public partial class Firearm
{
	// The game's own numbers, which no script has. Reach is in inches.
	const float BashDamage = 35;
	const float BashReach = 58;
	const float StabDamage = 175;
	const float StabReach = 54;

	TimeUntil _nextBash;
	/// <summary>When the current bash hits. Null while there is none.</summary>
	TimeUntil? _bashImpact;

	/// <summary>Starts a blow with the gun, or a stab if its bayonet is on.</summary>
	void Bash( string clip )
	{
		if ( IsReloading ) CancelReload();
		if ( BayonetFixed && FindClip( "ACT_VM_BASH_BAYONET" ) is { } stab ) clip = stab;
		// The gun can shoot again before the clip has brought it all the way back.
		_nextBash = PlayAction( clip, 0.6f );
		_bashImpact = 0.1f;
		BashEffects();
	}

	void UpdateBash()
	{
		if ( _bashImpact is not { } untilImpact || untilImpact > 0 ) return;
		_bashImpact = null;
		var stab = BayonetFixed;
		var aim = Owner.EyeTransform.ForwardRay;
		var trace = Scene.Trace.Ray( aim, stab ? StabReach : BashReach ).IgnoreGameObjectHierarchy( AimIgnoreRoot )
			.WithoutTags( TraceTags.NonTarget );
		var hit = trace.Run();
		if ( !hit.Hit ) hit = trace.Radius( stab ? 4 : 2 ).Run();
		if ( !stab && !Owner.ThirdPerson )
			ViewPunch.Apply( Owner, new( Game.Random.Float( -12, -8 ), Game.Random.Float( -2, 2 ), Game.Random.Float( -8, 8 ) ), false );
		if ( !hit.Hit ) return;
		var damage = stab ? StabDamage : BashDamage;
		var sound = Npcs.IsCharacter( hit.GameObject ) ? "melee_hit" : "melee_hit_world";
		MeleeHit( hit, damage, damage * DamageForce.ImpulsePerDamage, sound, stab ? ["slash"] : null );
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void BashEffects()
	{
		Foley.PlayForOthers( this, "player_bash" );
		PostWeaponEvent( WeaponEvents.Attack );
	}
}
