using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

// Whom a zombie is after, and how it moves toward them. Host only.
partial class Zombie
{
	/// <summary>Seconds that the zombie keeps after prey that it can't see.</summary>
	const float PreyMemoryTime = 12;
	const float RepathInterval = 0.25f;
	/// <summary>
	/// If smoke hides the prey, the zombie goes to where it last saw them, and gives up within this distance of the place. In inches.
	/// </summary>
	const float LostPreyDistance = 40;

	GameObject _prey;
	TimeSince _sincePreySeen;
	Vector3 _preyLastKnownPosition;
	bool _isPreyInSmoke;
	TimeSince _sincePath = 10;

	/// <summary>Whether it saw its prey within the last half second.</summary>
	internal bool SeesPrey => _sincePreySeen < 0.5f;

	protected override GameObject SelectCombatTarget()
	{
		if ( base.SelectCombatTarget() is { } seen && seen.IsValid() )
		{
			// Some factions ignore monsters until they are hurt, so this makes an NPC hostile to the zombie that comes for it.
			if ( _prey != seen && seen.GetComponentInParent<BaseNpc>() is { } hunted
				&& hunted.GetDisposition( GameObject ) == Disposition.Neutral )
				hunted.SetRelationship( GameObject, Disposition.Hostile );
			_prey = seen;
			_sincePreySeen = 0;
			_preyLastKnownPosition = seen.WorldPosition;
			_isPreyInSmoke = false;
		}
		else if ( !_prey.IsValid() || _sincePreySeen > PreyMemoryTime || !IsLiveTarget( _prey )
			|| GetDisposition( _prey ) != Disposition.Hostile ) _prey = null;
		else
		{
			// It knows which way its prey went around a corner. In smoke it only knows where they were.
			_isPreyInSmoke = SmokeScreen.BlocksSight( Scene, EyePosition, CombatNpc.Body( _prey ).Center );
			if ( !_isPreyInSmoke ) _preyLastKnownPosition = _prey.WorldPosition;
			else if ( WorldPosition.WithZ( 0 ).Distance( _preyLastKnownPosition.WithZ( 0 ) ) < LostPreyDistance ) _prey = null;
		}
		return _prey;
	}

	/// <param name="stopDistance">In inches.</param>
	internal void Chase( GameObject target, float stopDistance )
	{
		if ( IsAirborne || Movement is not { } mover ) return;
		if ( GetGroundDistance( target ) <= stopDistance )
		{
			Halt( target );
			return;
		}
		if ( _sincePath < RepathInterval ) return;
		_sincePath = 0;
		if ( _isPreyInSmoke ) mover.MoveTo( _preyLastKnownPosition, LostPreyDistance * 0.5f, ChaseSpeed );
		else mover.MoveTo( target.WorldPosition, stopDistance * 0.9f, ChaseSpeed, target );
	}

	/// <summary>In inches per second: that of the first behavior that asks for one, or else <see cref="RunSpeed"/>.</summary>
	internal float ChaseSpeed =>
		_zombieBehaviours.Select( behaviour => behaviour.ChaseSpeed ).FirstOrDefault( speed => speed is not null ) ?? RunSpeed;

	/// <summary>Stops, and turns to face someone unless it's null.</summary>
	internal void Halt( GameObject facing = null )
	{
		if ( Movement?.MoveTarget is not null ) Movement.Stop();
		if ( !facing.IsValid() ) return;
		var away = (facing.WorldPosition - WorldPosition).WithZ( 0 );
		if ( away.LengthSquared > 1 )
			WorldRotation = Rotation.Slerp( WorldRotation, Rotation.LookAt( away ), Math.Min( Time.Delta * 8, 1 ) );
	}

	/// <summary>Horizontal distance in inches. For someone on another floor it is more than any attack reaches.</summary>
	internal float GetGroundDistance( GameObject target )
	{
		var between = target.WorldPosition - WorldPosition;
		return MathF.Abs( between.z ) > 80 ? between.Length + 80 : between.WithZ( 0 ).Length;
	}
}
