using System;

namespace Source1.Mcv;

/// <summary>Makes a zombie burn whoever is close to it, and set them on fire.</summary>
[Title( "MCV Zombie Fire" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieFire : ZombieBehaviour
{
	/// <summary>Damage each time that the fire hurts someone.</summary>
	[Property] public float Damage { get; set; } = 1;
	/// <summary>Seconds between two times that the fire hurts someone.</summary>
	[Property] public float Interval { get; set; } = 0.2f;
	/// <summary>Seconds that someone who was touched goes on burning.</summary>
	[Property] public float BurnTime { get; set; } = 2;

	/// <summary>How near someone must be to burn, in inches.</summary>
	const float Reach = 44;
	TimeUntil _next;

	void Ignite( GameObject victim ) => Burning.Ignite( victim, GameObject, GameObject, BurnTime );

	internal override void OnStruck( GameObject victim ) => Ignite( victim );

	public override bool Think( GameObject target )
	{
		if ( _next > 0 ) return false;
		_next = Interval;
		var center = WorldPosition + Vector3.Up * 36;
		foreach ( var victim in Victims( center, Reach ).ToArray() )
		{
			if ( Zombie.Gap( victim ) > Reach || !CanSee( victim ) ) continue;
			Npc.Damage( victim, center, Npcs.CapturePoint( victim ), "burn", Damage );
			Ignite( victim );
		}
		return false;
	}
}
