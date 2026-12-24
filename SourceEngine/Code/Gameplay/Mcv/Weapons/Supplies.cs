using System;

namespace Source1.Mcv;

/// <summary>
/// Medical and ammunition boxes and morphine in the hand. A box is thrown for others with attack1 and used on oneself with attack2.
/// Morphine is given to whoever is in front with attack1, and used on oneself with attack2. The holder keeps the item when it is used up,
/// and gets one use back every half a minute.
/// </summary>
public sealed class Supplies : Tool
{
	/// <summary>Whether it heals. If not, it refills ammunition.</summary>
	[Property] public bool Heals { get; set; }
	/// <summary>Whether it is a box, which attack1 throws. If not, attack1 gives it to someone.</summary>
	[Property] public bool Drops { get; set; }

	/// <summary>How many uses someone can carry, and how many boxes of a kind they can have lying about.</summary>
	internal const int Most = 3;
	/// <summary>How far away someone can be to be given morphine, in units.</summary>
	const float Reach = 96;
	/// <summary>The time since the holder was last told why they can't use it.</summary>
	TimeSince _refused = 10;
	/// <summary>Whether the last use has just been spent, and whether this player has been told the keys.</summary>
	bool _spent, _explained;

	// As in the game, a box is thrown at the press of the key. The game's code has no morphine. Here it works once the needle is in.
	protected override float Moment => Drops ? 0 : base.Moment;
	protected override float Cycle => 1;
	protected override string Activity( bool alternate )
	{
		if ( alternate ) return "ACT_VM_SELF";
		return Drops ? "ACT_VM_THROW" : "ACT_VM_GIVE";
	}

	internal override IEnumerable<(string Name, bool Loop)> AdditionalViewSequences => Drops ? [("throw", false)] : [];

	/// <summary>The player or soldier right in front of the holder, or null.</summary>
	GameObject Patient()
	{
		var hit = Scene.Trace.Ray( Owner.EyeTransform.ForwardRay, Reach ).IgnoreGameObjectHierarchy( Owner.GameObject )
			.WithoutTags( "trigger", "playerclip" ).Radius( 8 ).Run();
		return hit.GameObject?.GetComponentInParent<PlayerController>()?.GameObject
			?? (hit.GameObject?.GetComponentInParent<IFighter>() as Component)?.GameObject;
	}

	protected override bool CanUse( bool alternate )
	{
		if ( !alternate && Drops ) return true;
		var target = alternate ? Owner.GameObject : Patient();
		return Heals ? Aid.IsHurt( target ) : Aid.NeedsRounds( target, false );
	}

	protected override void Refuse( bool alternate )
	{
		if ( _refused < 1 ) return;
		_refused = 0;
		string why;
		if ( !alternate ) why = "Nobody in front of you is hurt.";
		else why = Heals ? "You aren't hurt." : Aid.FullMessage( Owner.GameObject );
		Aid.Refuse( Owner, why );
	}

	protected override bool Use( bool alternate )
	{
		var holder = Owner.GameObject;
		if ( !alternate && Drops )
		{
			var aim = Owner.EyeTransform;
			var hand = aim.Position + aim.Forward * 26 + aim.Right * 5 + aim.Down * 2;
			var start = Scene.Trace.Sphere( 6, aim.Position, hand ).IgnoreGameObjectHierarchy( holder )
				.WithoutTags( "trigger", "playerclip" ).Run();
			// Someone who runs throws a box farther. At the game's sprint, 268.5 units a second, it's the farthest.
			Throw( holder, start.EndPosition, aim.Forward * (250 + 450 * Math.Min( Owner.Velocity.Length / 268.5f, 1 )) );
			return true;
		}

		var target = alternate ? holder : Patient();
		if ( Heals ? !Aid.Heal( target, Aid.Kit ) : !Aid.Refill( target ) ) return false;
		Aid.PlaySound( Heals ? "HealthKit.Use" : "BaseCombatCharacter.AmmoUse", target.WorldPosition + Vector3.Up * 40 );
		if ( target != holder ) target.GetComponent<IFighter>()?.Thank();
		string done;
		if ( !alternate ) done = "You healed them.";
		else done = Heals ? "You healed yourself." : "You refilled your guns.";
		Hint.Tell( Owner, done );
		return true;
	}

	/// <summary>Throws a box into the world. Soldiers throw theirs with this as well.</summary>
	internal void Throw( GameObject thrower, Vector3 from, Vector3 velocity ) =>
		SupplyBox.Throw( thrower, MountContent.OfWeapon( this ), Script?.WorldModel, Heals, from, velocity );

	// The empty item stays with the holder. It's only put away once its clip has played.
	protected override void OnSpent() => _spent = true;
	protected override bool OnCanSwitchTo() => base.OnCanSwitchTo() && (!HasOwner || HasPrimaryAmmo());

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_spent = false;
		if ( _explained || !HasOwner || Owner.IsProxy ) return;
		_explained = true;
		string keys;
		if ( !Drops ) keys = "Attack: give morphine to whoever is in front of you. Aim: heal yourself.";
		else if ( Heals ) keys = "Attack: throw a medical box for others. Aim: heal yourself.";
		else keys = "Attack: throw an ammunition box for others. Aim: refill your own guns.";
		WeaponCards.Explain( this, keys );
	}

	protected override void OnAdded( BaseInventoryComponent inventory )
	{
		base.OnAdded( inventory );
		if ( Networking.IsHost ) SupplyReturns.Begin( inventory );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( !Networking.IsHost || !_spent || !NextPrimaryFire ) return;
		_spent = false;
		if ( HasOwner && Inventory.IsValid() && Inventory.ActiveItem == this && !HasPrimaryAmmo() ) Inventory.SwitchToBest();
	}
}
