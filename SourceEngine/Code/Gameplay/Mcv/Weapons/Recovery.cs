using System;

namespace Source1.Mcv;

/// <summary>
/// The health of someone whom a box has healed: it goes on rising by itself until they are hurt again. A medic's own health stops rising at
/// three quarters.
/// </summary>
[Hide]
public sealed class Recovery : Component
{
	/// <summary>Seconds between two steps, and the share of their full health at which a medic stops.</summary>
	const float Interval = 0.5f, MedicShare = 0.75f;
	/// <summary>The health after the last step. If they have less than this now, they have been hurt.</summary>
	float _last;
	TimeUntil _next;

	/// <summary>Starts, or starts again, after a box has healed someone.</summary>
	internal static void Begin( GameObject target )
	{
		var recovery = target.GetOrAddComponent<Recovery>();
		recovery.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked;
		recovery._last = Npcs.HealthOf( target ).Health;
		recovery._next = Interval;
	}

	/// <summary>Whether someone is a medic: a soldier of that class, or a player who carries medical boxes.</summary>
	static bool IsMedic( GameObject person )
	{
		if ( person.GetComponent<IFighter>() is { } soldier ) return soldier.IsMedic;
		return person.GetComponent<BaseInventoryComponent>()?.Items.Any( item => item is Supplies { Heals: true, Drops: true } ) == true;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_next ) return;
		_next = Interval;
		var health = Npcs.HealthOf( GameObject );
		var most = health is null ? 0 : health.MaxHealth * (IsMedic( GameObject ) ? MedicShare : 1);
		if ( health is not { Health: > 0 } || health.Health < _last || health.Health >= most )
		{
			Destroy();
			return;
		}
		health.Health = _last = Math.Min( health.Health + health.MaxHealth / 100, most );
	}
}
