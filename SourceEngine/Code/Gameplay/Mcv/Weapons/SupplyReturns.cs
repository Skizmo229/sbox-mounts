namespace Source1.Mcv;

/// <summary>
/// Gives a player who carries boxes or morphine one use back every half a minute. It is on the player, because an item that has been put
/// away does nothing.
/// </summary>
[Hide]
public sealed class SupplyReturns : Component
{
	/// <summary>Seconds until a use is back.</summary>
	const float ReturnTime = 30;
	/// <summary>On the host: when the next use of each kind comes back.</summary>
	readonly Dictionary<BaseAmmoResource, TimeUntil> _next = [];

	/// <summary>On the host: starts giving uses back to a player who has taken an item.</summary>
	internal static void Begin( BaseInventoryComponent inventory )
	{
		if ( !inventory.GetComponent<PlayerController>().IsValid() ) return;
		inventory.GetOrAddComponent<SupplyReturns>().Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<BaseInventoryComponent>() is not { } inventory ) return;
		// The boxes of both sides share one count, so it must rise only once for the two.
		var kinds = inventory.Items.OfType<Supplies>().Select( item => item.PrimaryAmmoType )
			.Where( kind => kind is not null ).Distinct().ToArray();
		foreach ( var kind in kinds )
		{
			var left = inventory.GetAmmo( kind );
			if ( left >= Supplies.Most || !_next.TryGetValue( kind, out var next ) ) _next[kind] = ReturnTime;
			else if ( next )
			{
				_next[kind] = ReturnTime;
				inventory.SetAmmo( kind, left + 1 );
			}
		}
	}
}
