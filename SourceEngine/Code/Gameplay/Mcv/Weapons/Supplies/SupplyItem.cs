using System;

namespace Source1.Mcv;

/// <summary>
/// A medical box, an ammunition box or morphine in the hand. Attack1 throws a box for others or gives morphine to whoever is in front, and
/// attack2 uses it on the holder. The holder keeps the item when it is used up, and gets uses back over time
/// (<see cref="SupplyRegeneration"/>).
/// </summary>
public sealed class SupplyItem : UsableItem
{
	/// <summary>How many uses someone can carry, and also how many boxes of a kind they can have lying about.</summary>
	internal const int MaxUses = 3;
	/// <summary>How far away someone can be given morphine.</summary>
	const float GiveRange = 96;

	/// <summary>Whether it heals rather than refills ammunition.</summary>
	[Property] public bool Heals { get; set; }
	/// <summary>Whether it's a box, which attack1 throws, rather than morphine.</summary>
	[Property] public bool IsBox { get; set; }

	TimeSince _sinceRefusal = 10;
	/// <summary>Host only. Whether the last use has just been spent.</summary>
	bool _isUsedUp;
	bool _keysExplained;

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_isUsedUp = false;
		if ( _keysExplained || !HasOwner || Owner.IsProxy ) return;
		_keysExplained = true;
		string keys;
		if ( !IsBox ) keys = "Attack: give morphine to whoever is in front of you. Aim: heal yourself.";
		else if ( Heals ) keys = "Attack: throw a medical box for others. Aim: heal yourself.";
		else keys = "Attack: throw an ammunition box for others. Aim: refill your own guns.";
		WeaponCardSystem.ShowKeyHint( this, keys );
	}

	protected override void OnAdded( BaseInventoryComponent inventory )
	{
		base.OnAdded( inventory );
		if ( Networking.IsHost ) SupplyRegeneration.StartFor( inventory );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( !Networking.IsHost || !_isUsedUp || !NextPrimaryFire ) return;
		_isUsedUp = false;
		if ( IsInHand && !HasPrimaryAmmo() ) Inventory.SwitchToBest();
	}

	// As in the game, a box is thrown as soon as the key is pressed. The game has no code for morphine, which takes effect once the needle
	// is in.
	protected override float EffectFraction => IsBox ? 0 : base.EffectFraction;
	protected override float MinUseInterval => 1;

	protected override string SelectActivity( bool alternate )
	{
		if ( alternate ) return "ACT_VM_SELF";
		return IsBox ? "ACT_VM_THROW" : "ACT_VM_GIVE";
	}

	internal override IEnumerable<(string Name, bool Loop)> AdditionalViewSequences => IsBox ? [("throw", false)] : [];

	protected override bool CanUse( bool alternate )
	{
		if ( !alternate && IsBox ) return true;
		var target = alternate ? Owner.GameObject : FindPatient();
		return Heals ? SupplyRules.IsHurt( target ) : SupplyRules.NeedsRounds( target, false );
	}

	protected override void ExplainRefusal( bool alternate )
	{
		if ( _sinceRefusal < 1 ) return;
		_sinceRefusal = 0;
		string reason;
		if ( !alternate ) reason = "Nobody in front of you is hurt.";
		else reason = Heals ? "You aren't hurt." : SupplyRules.ExplainNoAmmo( Owner.GameObject );
		SupplyRules.Refuse( Owner, reason );
	}

	protected override bool TryUse( bool alternate )
	{
		var holder = Owner.GameObject;
		if ( !alternate && IsBox )
		{
			var aim = Owner.EyeTransform;
			var hand = aim.Position + aim.Forward * 26 + aim.Right * 5 + aim.Down * 2;
			var start = Scene.Trace.Sphere( 6, aim.Position, hand ).IgnoreGameObjectHierarchy( holder )
				.WithoutTags( "trigger", "playerclip" ).Run();
			// Running throws a box farther, up to the game's sprint.
			Throw( holder, start.EndPosition, aim.Forward * (250 + 450 * Math.Min( Owner.Velocity.Length / GameSpeeds.Sprint, 1 )) );
			return true;
		}

		var target = alternate ? holder : FindPatient();
		if ( Heals ? !SupplyRules.Heal( target, SupplyRules.KitHealth ) : !SupplyRules.RefillGuns( target ) ) return false;
		SupplyRules.PlaySound( Heals ? "HealthKit.Use" : "BaseCombatCharacter.AmmoUse", target.WorldPosition + Vector3.Up * 40 );
		if ( target != holder ) target.GetComponent<ISoldier>()?.SayThanks();
		string message;
		if ( !alternate ) message = "You healed them.";
		else message = Heals ? "You healed yourself." : "You refilled your guns.";
		Hint.ShowTo( Owner, message );
		return true;
	}

	/// <summary>The player or soldier in front of the holder, or null.</summary>
	GameObject FindPatient()
	{
		var hit = Scene.Trace.Ray( Owner.EyeTransform.ForwardRay, GiveRange ).IgnoreGameObjectHierarchy( Owner.GameObject )
			.WithoutTags( "trigger", "playerclip" ).Radius( 8 ).Run();
		return hit.GameObject?.GetComponentInParent<PlayerController>()?.GameObject
			?? (hit.GameObject?.GetComponentInParent<ISoldier>() as Component)?.GameObject;
	}

	/// <summary>Throws a box into the world. Soldiers throw theirs with it too.</summary>
	internal void Throw( GameObject thrower, Vector3 from, Vector3 velocity ) =>
		SupplyBox.Throw( thrower, MountContent.OfWeapon( this ), Script?.WorldModel, Heals, from, velocity );

	// The empty item stays in the inventory. It is only put away, once its animation has played.
	protected override void OnUsedUp() => _isUsedUp = true;
	protected override bool OnCanSwitchTo() => base.OnCanSwitchTo() && (!HasOwner || HasPrimaryAmmo());
}
