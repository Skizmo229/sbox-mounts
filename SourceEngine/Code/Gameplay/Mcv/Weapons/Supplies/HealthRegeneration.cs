using System;

namespace Source1.Mcv;

/// <summary>
/// Lets the health of someone who was healed by a box go on rising until they are hurt again. A medic's own health stops at three quarters.
/// </summary>
[Hide]
public sealed class HealthRegeneration : Component
{
	const float Interval = 0.5f;
	/// <summary>Fraction of their full health at which a medic stops.</summary>
	const float MedicMaxFraction = 0.75f;
	/// <summary>Health after the previous step. Less than this means that they have been hurt since.</summary>
	float _lastHealth;
	TimeUntil _nextStep;

	internal static void StartFor( GameObject target )
	{
		var regeneration = target.GetOrAddComponent<HealthRegeneration>();
		regeneration.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked;
		regeneration._lastHealth = Npcs.HealthOf( target ).Health;
		regeneration._nextStep = Interval;
	}

	/// <summary>A soldier of that class, or a player who carries medical boxes.</summary>
	static bool IsMedic( GameObject person )
	{
		if ( person.GetComponent<ISoldier>() is { } soldier ) return soldier.IsMedic;
		return person.GetComponent<BaseInventoryComponent>()?.Items.Any( item => item is SupplyItem { Heals: true, IsBox: true } ) == true;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_nextStep ) return;
		_nextStep = Interval;
		var health = Npcs.HealthOf( GameObject );
		var limit = health is null ? 0 : health.MaxHealth * (IsMedic( GameObject ) ? MedicMaxFraction : 1);
		if ( health is not { Health: > 0 } || health.Health < _lastHealth || health.Health >= limit )
		{
			Destroy();
			return;
		}
		health.Health = _lastHealth = Math.Min( health.Health + health.MaxHealth / 100, limit );
	}
}
