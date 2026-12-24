using System;

namespace Source1.Mcv;

/// <summary>What an animal hears of the guns in the scene: shots fired within its hearing, and bullets landing beside it.</summary>
/// <param name="impactRange">A shot whose bullet lands this near frightens it from however far off it was fired.</param>
sealed class AnimalEars( Component listener, float impactRange, Action<Vector3> frightened )
{
	// How often it looks for new guns, and how far off a blade is heard.
	const float ListenInterval = 1, BladeRange = 300;

	TimeSince _listened = 10;
	readonly Dictionary<Weapon, Action<BaseCombatWeapon.ShotEffect>> _heard = [];

	/// <summary>How far off a shot is heard.</summary>
	internal float Range { get; set; }

	/// <summary>Picks up the guns in the scene as they come, so that it hears them fire.</summary>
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
		// A blade's stroke ends where it starts, and is heard only close by.
		var range = shot.Hit && from.Distance( shot.HitPosition ) < 120 ? Math.Min( BladeRange, Range ) : Range;
		var at = listener.WorldPosition;
		if ( from.Distance( at ) <= range || shot.Hit && shot.HitPosition.Distance( at ) <= impactRange ) frightened( from );
	}

	internal void Close()
	{
		foreach ( var (weapon, heard) in _heard )
			if ( weapon.IsValid() ) weapon.ShotFired -= heard;
		_heard.Clear();
	}
}
