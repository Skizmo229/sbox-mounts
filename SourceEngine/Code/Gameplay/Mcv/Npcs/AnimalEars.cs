using System;

namespace Source1.Mcv;

/// <summary>Tells an animal about the shots in the scene that it can hear, and about bullets that land beside it.</summary>
/// <param name="listener">The animal's component that listens.</param>
/// <param name="impactRange">A bullet that lands this near scares the animal however far away it was fired, in inches.</param>
/// <param name="frightened">What to do about a shot, given the place that it was fired from.</param>
sealed class AnimalEars( Component listener, float impactRange, Action<Vector3> frightened )
{
	// Seconds between searches for new guns, and how far away a blade is heard, in inches.
	const float ListenInterval = 1, BladeRange = 300;

	TimeSince _listened = 10;
	readonly Dictionary<Weapon, Action<BaseCombatWeapon.ShotEffect>> _heard = [];

	/// <summary>How far away a shot is heard, in inches.</summary>
	internal float Range { get; set; }

	/// <summary>
	/// Finds the guns that have come into the scene since the last search, so that their shots are heard. Runs
	/// every frame, and searches once a second.
	/// </summary>
	internal void Listen()
	{
		if ( _listened < ListenInterval ) return;
		_listened = 0;
		foreach ( var gone in _heard.Keys.Where( weapon => !weapon.IsValid() ).ToArray() ) _heard.Remove( gone );
		foreach ( var weapon in listener.Scene.GetAllComponents<Weapon>() )
		{
			if ( _heard.ContainsKey( weapon ) ) continue;
			Action<BaseCombatWeapon.ShotEffect> heard = shot => Heard( weapon, shot );
			weapon.ShotFired += heard;
			_heard[weapon] = heard;
		}
	}

	void Heard( Weapon weapon, BaseCombatWeapon.ShotEffect shot )
	{
		if ( !Networking.IsHost || !listener.IsValid() || !weapon.IsValid() ) return;
		var from = shot.Origin ?? weapon.WorldPosition;
		// The stroke of a blade hits something close to where it starts, and is only heard close by.
		var range = shot.Hit && from.Distance( shot.HitPosition ) < 120 ? Math.Min( BladeRange, Range ) : Range;
		var at = listener.WorldPosition;
		if ( from.Distance( at ) <= range || shot.Hit && shot.HitPosition.Distance( at ) <= impactRange ) frightened( from );
	}

	/// <summary>Stops listening to every gun.</summary>
	internal void Close()
	{
		foreach ( var (weapon, heard) in _heard )
			if ( weapon.IsValid() ) weapon.ShotFired -= heard;
		_heard.Clear();
	}
}
