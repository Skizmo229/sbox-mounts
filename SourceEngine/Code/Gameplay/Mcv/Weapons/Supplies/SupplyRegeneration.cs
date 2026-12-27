namespace Source1.Mcv;

/// <summary>
/// Gives a player who carries boxes or morphine their uses back, one at a time. It is a component on the player because items that are put
/// away don't update.
/// </summary>
[Hide]
public sealed class SupplyRegeneration : Component
{
	const float RegenerationInterval = 30;

	readonly Dictionary<BaseAmmoResource, TimeUntil> _nextUse = [];

	/// <summary>Called on the host when a player receives an item.</summary>
	internal static void StartFor( BaseInventoryComponent inventory )
	{
		if ( !inventory.GetComponent<PlayerController>().IsValid() ) return;
		inventory.GetOrAddComponent<SupplyRegeneration>().Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<BaseInventoryComponent>() is not { } inventory ) return;
		// The boxes of both sides share one ammunition type, which must only grow once.
		var ammoTypes = inventory.Items.OfType<SupplyItem>().Select( item => item.PrimaryAmmoType )
			.Where( ammoType => ammoType is not null ).Distinct().ToArray();
		foreach ( var ammoType in ammoTypes )
		{
			var count = inventory.GetAmmo( ammoType );
			if ( count >= SupplyItem.MaxUses || !_nextUse.TryGetValue( ammoType, out var next ) ) _nextUse[ammoType] = RegenerationInterval;
			else if ( next )
			{
				_nextUse[ammoType] = RegenerationInterval;
				inventory.SetAmmo( ammoType, count + 1 );
			}
		}
	}
}
