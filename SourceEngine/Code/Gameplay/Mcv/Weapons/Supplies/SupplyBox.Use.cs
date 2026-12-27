namespace Source1.Mcv;

/// <summary>Pressing use on a box: someone takes what is left, or the thrower takes the box back.</summary>
public sealed partial class SupplyBox : Component.IPressable
{
	/// <summary>
	/// A prop's <see cref="LiveWeapon"/> while it is on. The use key only asks the first component that answers it, so the box has to pass
	/// everything on.
	/// </summary>
	IPressable ActiveLiveWeapon => GetComponent<LiveWeapon>() is { Live: true } live ? live : null;

	// A prop that nobody needs as a box can still be carried around, so then this answers false.
	bool IPressable.CanPress( IPressable.Event e )
	{
		if ( ActiveLiveWeapon is { } live ) return live.CanPress( e );
		if ( IsEmpty || e.Source?.GetComponentInParent<PlayerController>() is not { } player ) return false;
		return Source != Sources.Prop || IsNeededBy( player.GameObject );
	}

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		if ( ActiveLiveWeapon is { } live ) return live.GetTooltip( e );
		if ( IsEmpty || e.Source?.GetComponentInParent<PlayerController>()?.GameObject is not { } person ) return null;
		string what;
		if ( IsNeededBy( person ) ) what = Heals ? "Heal yourself" : "Take ammunition";
		else if ( FindReturnItem( person ) is not null ) what = "Take it back";
		else what = Heals ? "You aren't hurt" : "You need no ammunition";
		return new IPressable.Tooltip( Heals ? "Medical Box" : "Ammunition Box", Heals ? "medical_services" : "inventory_2", what );
	}

	bool IPressable.Press( IPressable.Event e )
	{
		if ( ActiveLiveWeapon is { } live ) return live.Press( e );
		Take( e.Source.GameObject );
		return true;
	}

	/// <summary>Gives the box to a player who pressed use, or puts it back into the item that it came from.</summary>
	[Rpc.Host]
	void Take( GameObject source )
	{
		if ( IsEmpty || PlayerRequest.FindSender( source ) is not { } player || !PlayerRequest.IsInReach( player, GameObject ) ) return;
		if ( TryGiveAll( player.GameObject ) ) return;
		if ( FindReturnItem( player.GameObject ) is { } item )
		{
			item.Inventory.SetAmmo( item.PrimaryAmmoType, item.Inventory.GetAmmo( item.PrimaryAmmoType ) + 1 );
			SupplyRules.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
			GameObject.Destroy();
		}
		else SupplyRules.Refuse( player, Heals ? "You aren't hurt." : SupplyRules.ExplainNoAmmo( player.GameObject ) );
	}

	/// <summary>Where the thrower can put the box back. Null for anyone else, or if they carry as many as they can.</summary>
	SupplyItem FindReturnItem( GameObject person )
	{
		if ( person != Thrower ) return null;
		return person.GetComponent<BaseInventoryComponent>()?.Items.OfType<SupplyItem>().FirstOrDefault( item =>
			item.IsBox && item.Heals == Heals && item.Inventory.GetAmmo( item.PrimaryAmmoType ) < SupplyItem.MaxUses );
	}
}
