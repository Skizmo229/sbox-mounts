using System;

namespace Source1.Mcv;

/// <summary>Blades, tools and fists: a quick swing on attack1 and a slower, harder one that reaches further on attack2.</summary>
public sealed class Melee : MeleeWeapon
{
	readonly WorldDress _dress = new();
	readonly Pace _pace = new();
	ScriptWeapon Script => Setup.Data as ScriptWeapon;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_dress.Update( this );
		_pace.Update( this );
	}

	protected override void OnEquipped()
	{
		base.OnEquipped();
		Foley.Heard( this, "player_deploy" );
	}

	protected override void OnHolstered()
	{
		_pace.Restore();
		HumanWeaponPose.Choose( this, Holder?.Renderer, _hard = false );
		Foley.Heard( this, "player_holster" );
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		_pace.Restore();
		base.OnDisabled();
	}

	// A blade has no muzzle, so anyone but a player swings it from the eyes.
	public override Transform GetMuzzleTransform() => Holder is Sandbox.Npcs.BaseNpc npc ? new( npc.EyePosition, npc.WorldRotation ) : base.GetMuzzleTransform();

	// Looking straight ahead, a soldier would swing over the head of anyone a little shorter.
	public override Ray AimRay => Holder is Soldier { Foe: { IsValid: true } foe } soldier
		? new( soldier.EyePosition, (Spot( soldier.EyePosition, foe ) - soldier.EyePosition).Normal ) : base.AimRay;

	/// <summary>The nearest part of someone below the top of their head.</summary>
	static Vector3 Spot( Vector3 eye, GameObject target )
	{
		var body = CombatNpc.Body( target );
		return body.ClosestPoint( eye.WithZ( Math.Min( eye.z, body.Maxs.z - body.Size.z * 0.2f ) ) );
	}

	/// <summary>Whether a quick swing from here would reach someone.</summary>
	internal bool Reaches( Soldier from, GameObject target ) =>
		Spot( from.EyePosition, target ).Distance( from.EyePosition ) < Reach( Script?.MeleeRange ?? 0 ) - 2;

	// Soldiers stop a little short of whoever they run up to, where the shortest blades wouldn't reach.
	const float SoldierReach = 16;
	float Reach( float range ) => (range > 0 ? range : Range) + (Holder is Soldier ? SoldierReach : 0);

	public override void PrimaryAttack()
	{
		Swing( false );
		if ( Holder is Soldier soldier ) soldier.Animation.Trigger( Soldier.SwingTrigger );
	}

	public override bool CanSecondaryAttack() => !IsDeploying && NextSecondaryFire <= 0 && NextPrimaryFire <= 0 && Script is { AlternateDamage: > 0 };
	public override bool HasSecondaryAmmo() => true;
	public override void SecondaryAttack() => Swing( true );

	// The walk is in the viewmodel's own clips.
	internal override ViewModelMotion.Settings MotionSettings => base.MotionSettings with { BobCycle = 0 };

	void Swing( bool hard )
	{
		if ( Script is not { } script ) return;
		var damage = hard ? script.AlternateDamage : Damage;
		var trace = TraceSwing( this, AimRay, Reach( hard ? script.AlternateRange : script.MeleeRange ) );
		SetNextFire( hard ? PrimaryDelay * 2 : PrimaryDelay );
		if ( hard != _hard ) ShowHard( hard );
		MeleeSwingEffects( trace.StartPosition, trace.EndPosition, alternate: false, playSound: true, clip: Clip( hard, trace.Hit ) );
		if ( HasOwner ) KickView( Firearm.Jolt( script ) );
		if ( !trace.Hit ) return;
		MeleeHit( trace, damage, damage * DamageForce.ImpulsePerDamage, (hard, Npcs.IsCharacter( trace.GameObject )) switch
		{
			(true, true) => "special1",
			(true, false) => "special2",
			(false, true) => "melee_hit",
			_ => "melee_hit_world"
		} );
	}

	bool _hard;

	/// <summary>Everyone sees a stab as one on the holder's body.</summary>
	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ShowHard( bool hard )
	{
		_hard = hard;
		HumanWeaponPose.Choose( this, Holder?.Renderer, hard );
	}

	string Clip( bool hard, bool hit )
	{
		if ( Setup.ViewModel is not { } model ) return null;
		var sequences = ModelSequences.Of( model );
		string[] activities = (hard, hit) switch
		{
			(true, _) => ["ACT_VM_STAB", "ACT_VM_SECONDARYATTACK", "ACT_VM_SLASH"],
			(false, true) => ["ACT_VM_SLASH", "ACT_VM_HITCENTER", "ACT_VM_PRIMARYATTACK"],
			_ => ["ACT_VM_MISSCENTER", "ACT_VM_MISSCENTER1", "ACT_VM_PRIMARYATTACK"]
		};
		return activities.Select( activity => WeaponViewModel.Clip( sequences, activity ) ).FirstOrDefault( clip => clip is not null );
	}
}
