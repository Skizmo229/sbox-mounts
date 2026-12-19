using System;
using Sandbox.Movement;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Who gets in where. The first player to get in drives and the next ones ride along, wherever on the vehicle they press use. A soldier who follows
/// the driver gets in too, and out again after them.
/// </summary>
[Title( "Vehicle Crew" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleCrew : Component, Component.IPressable
{
	[Property] public VehicleSeat Driver { get; set; }
	[Property] public List<VehicleSeat> Passengers { get; set; } = [];

	/// <summary>How near the vehicle a soldier has to be to get in, and how slow it has to go.</summary>
	const float BoardingRange = 160, BoardingSpeed = 60;

	readonly HashSet<CombatNpc> _aboard = [];
	TimeUntil _nextCheck;

	IEnumerable<VehicleSeat> Seats => Passengers.Prepend( Driver ).Where( seat => seat.IsValid() );

	internal bool IsAnybodyAboard => Seats.Any( seat => seat.IsOccupied );

	/// <summary>Whether the player at this screen is aboard.</summary>
	internal bool IsLocalPlayerAboard => Seats.Any( seat => seat.GetOccupant() is { IsValid: true, IsProxy: false } );

	BaseChair SeatFor( Component source ) => source is PlayerController player && player.GetComponentInParent<ISitTarget>() is null
		? Seats.FirstOrDefault( seat => seat.CanEnter( player ) ) : null;

	bool IPressable.CanPress( IPressable.Event e ) => SeatFor( e.Source ).IsValid();

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => SeatFor( e.Source )?.GetTooltip( e );

	bool IPressable.Press( IPressable.Event e ) => SeatFor( e.Source )?.Press( e ) == true;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_nextCheck || !Driver.IsValid() ) return;
		_nextCheck = 0.25f;

		// Games give the controls to whoever has been in the longest. With nobody at the wheel that is a passenger, so they slide over to it.
		if ( !Driver.IsOccupied && Passengers.Select( seat => seat.GetOccupant() ).FirstOrDefault( rider => rider.IsValid() ) is { } next )
			SlideOver( next );

		if ( GetComponent<Rigidbody>() is { } body && body.Velocity.Length > BoardingSpeed ) return;
		var driver = Driver.GetOccupant();
		_aboard.RemoveWhere( soldier => !soldier.IsValid() || !soldier.IsSeated );
		foreach ( var soldier in _aboard.Where( soldier => !driver.IsValid() || soldier.Leader != driver.GameObject ).ToArray() )
		{
			soldier.ExitSeat();
			soldier.Animation.ClearLookTarget();
		}

		if ( !driver.IsValid() ) return;
		foreach ( var seat in Passengers.Where( seat => seat.IsValid() && !seat.IsOccupied ) )
		{
			var follower = Scene.GetAll<Soldier>().Where( soldier => soldier.Leader == driver.GameObject && !soldier.IsSeated && soldier.Health > 0
				&& soldier.WorldPosition.Distance( WorldPosition ) < BoardingRange ).MinBy( soldier => soldier.WorldPosition.Distance( WorldPosition ) );
			if ( follower is null || !follower.EnterSeat( seat ) ) return;
			_aboard.Add( follower );
			follower.Animation.SetLookTarget( seat.Outlook );
		}
	}

	/// <summary>Puts everybody out of a vehicle that blows up, with the damage of a blast that they sat in.</summary>
	internal void BlowUp( float damage, GameObject attacker )
	{
		foreach ( var seat in Seats )
		{
			GameObject victim;
			if ( seat.GetOccupant() is { IsValid: true } player )
			{
				seat.Eject( player );
				victim = player.GameObject;
			}
			else if ( seat.GetOccupant<BaseNpc>() is { IsValid: true } soldier )
			{
				soldier.ExitSeat();
				victim = soldier.GameObject;
			}
			else continue;

			var hit = new DamageInfo( damage, attacker.IsValid() ? attacker : GameObject, GameObject ) { Origin = WorldPosition, Position = victim.WorldPosition };
			hit.Tags.Add( DamageTags.Explosion );
			victim.GetComponent<IDamageable>()?.OnDamage( hit );
		}
	}

	/// <summary>The same as the seat does for a player who asks to get in.</summary>
	void SlideOver( PlayerController player )
	{
		player.GameObject.SetParent( Driver.SeatPosition, true );
		using ( Rpc.FilterInclude( player.Network.Owner ?? Connection.Host ) )
			Driver.Sit( player );
	}
}
