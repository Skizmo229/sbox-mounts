using System;

namespace Source1.Mcv;

/// <summary>Tells an animal about shots within its hearing, and about bullets that land beside it. Host only.</summary>
/// <param name="listener">The component whose position counts.</param>
/// <param name="impactRange">A bullet that lands within this distance (inches) is noticed, however far away it was fired.</param>
/// <param name="onShotHeard">Gets the place that the shot was fired from.</param>
sealed class GunfireListener( Component listener, float impactRange, Action<Vector3> onShotHeard )
{
	/// <summary>Seconds between two searches for new weapons.</summary>
	const float SearchInterval = 1;
	/// <summary>In inches.</summary>
	const float MeleeHearingRange = 300;
	/// <summary>A shot that hits nearer than this (inches) to where it started is taken for the stroke of a melee weapon.</summary>
	const float MeleeReach = 120;

	TimeSince _sinceSearch = 10;
	readonly Dictionary<Weapon, Action<BaseCombatWeapon.ShotEffect>> _handlers = [];

	/// <summary>In inches.</summary>
	internal float HearingRange { get; set; }

	/// <summary>Call every frame. Searches the scene for new weapons once per <see cref="SearchInterval"/>.</summary>
	internal void SubscribeToNewWeapons()
	{
		if ( _sinceSearch < SearchInterval ) return;
		_sinceSearch = 0;
		foreach ( var removed in _handlers.Keys.Where( weapon => !weapon.IsValid() ).ToArray() ) _handlers.Remove( removed );
		foreach ( var weapon in listener.Scene.GetAllComponents<Weapon>() )
		{
			if ( _handlers.ContainsKey( weapon ) ) continue;
			Action<BaseCombatWeapon.ShotEffect> handler = shot => OnShotFired( weapon, shot );
			weapon.ShotFired += handler;
			_handlers[weapon] = handler;
		}
	}

	void OnShotFired( Weapon weapon, BaseCombatWeapon.ShotEffect shot )
	{
		if ( !Networking.IsHost || !listener.IsValid() || !weapon.IsValid() ) return;
		var origin = shot.Origin ?? weapon.WorldPosition;
		var isMelee = shot.Hit && origin.Distance( shot.HitPosition ) < MeleeReach;
		var range = isMelee ? Math.Min( MeleeHearingRange, HearingRange ) : HearingRange;
		var position = listener.WorldPosition;
		if ( origin.Distance( position ) <= range || shot.Hit && shot.HitPosition.Distance( position ) <= impactRange )
			onShotHeard( origin );
	}

	internal void UnsubscribeAll()
	{
		foreach ( var (weapon, handler) in _handlers )
			if ( weapon.IsValid() ) weapon.ShotFired -= handler;
		_handlers.Clear();
	}
}
