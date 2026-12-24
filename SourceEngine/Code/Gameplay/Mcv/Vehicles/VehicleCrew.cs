using System;
using Sandbox.Movement;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Who sits where in a vehicle. The first player to get in drives and the next ones ride along, wherever on the vehicle they press use.
/// From there the number keys and the mouse wheel take them to other seats. A soldier who follows one of them gets in too, and out again
/// after them. The seats in a closed hold are only for players who press use at its hatch, and no key leads there. Soldiers don't sit at a
/// vehicle's own guns.
/// </summary>
[Title( "Vehicle Crew" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleCrew : Component, Component.IPressable
{
	/// <summary>The driver's seat.</summary>
	[Property] public VehicleSeat Driver { get; set; }
	/// <summary>The other seats that aren't in a closed hold, those of the gunners first.</summary>
	[Property] public List<VehicleSeat> Passengers { get; set; } = [];
	/// <summary>The seats in a closed hold.</summary>
	[Property] public List<VehicleSeat> Inside { get; set; } = [];
	/// <summary>Box of the hatch at the back that leads to the hold.</summary>
	[Property] public BBox Hatch { get; set; }

	/// <summary>Whether the vehicle can tow something.</summary>
	[Property] public bool CanTow { get; set; }
	/// <summary>Point at the back of the vehicle where it tows something.</summary>
	[Property] public Vector3 Hitch { get; set; }
	/// <summary>For a tractor, the middle of the plate that a semi-trailer lies on.</summary>
	[Property] public Vector3? FifthWheel { get; set; }

	/// <summary>
	/// How near the vehicle a soldier has to be to get in, in inches, and the fastest that it may go for that, in inches per second.
	/// </summary>
	const float BoardingRange = 125, BoardingSpeed = 60;

	/// <summary>The keys for the first ten seats, the driver's first.</summary>
	static readonly string[] Keys = [.. Enumerable.Range( 1, 10 ).Select( key => $"Slot{key % 10}" )];

	/// <summary>On the host, the soldiers who got in after a player.</summary>
	readonly HashSet<CombatNpc> _aboard = [];
	/// <summary>When the host next looks for soldiers who want to get in or out.</summary>
	TimeUntil _nextCheck;
	/// <summary>On the host, the driver that was given the controls.</summary>
	PlayerController _atWheel;
	/// <summary>Where the player at this screen sat in the last frame, and who they are.</summary>
	VehicleSeat _mySeat;
	PlayerController _me;
	/// <summary>
	/// The player at this screen while they are in the hold, and whether they looked at themselves from outside before that.
	/// </summary>
	PlayerController _insider;
	bool _wasThirdPerson;

	/// <summary>The driver's seat and then the others, in the order of the number keys.</summary>
	internal IEnumerable<VehicleSeat> Seats => Passengers.Prepend( Driver ).Where( seat => seat.IsValid() );

	/// <summary>All seats, those in the hold last.</summary>
	IEnumerable<VehicleSeat> AllSeats => Seats.Concat( Inside.Where( seat => seat.IsValid() ) );

	/// <summary>Whether a player or a soldier is in any seat.</summary>
	internal bool IsAnybodyAboard => AllSeats.Any( seat => seat.IsOccupied );

	/// <summary>The seat of the player at this screen, or null if they aren't aboard.</summary>
	internal VehicleSeat LocalSeat => AllSeats.FirstOrDefault( seat => seat.GetOccupant() is { IsValid: true, IsProxy: false } );

	/// <summary>
	/// The seat that somebody gets who looks at the vehicle, or null. With no room left inside, the hatch is like any other part of the
	/// vehicle.
	/// </summary>
	BaseChair SeatFor( IPressable.Event e )
	{
		if ( GetComponent<VehicleTrailer>()?.IsAtEye( e ) == true ) return null;
		if ( e.Source is not PlayerController player || player.GetComponentInParent<ISitTarget>() is not null ) return null;
		var isAtHatch = IsAtHatch( e.Ray ?? player.EyeTransform.ForwardRay );
		var seats = isAtHatch ? AllSeats.OrderByDescending( Inside.Contains ) : Seats;
		return seats.FirstOrDefault( seat => seat.CanEnter( player ) );
	}

	/// <summary>Whether somebody behind the vehicle looks at the hatch.</summary>
	bool IsAtHatch( Ray look )
	{
		var eye = WorldTransform.PointToLocal( look.Position );
		return Inside.Count > 0 && eye.x < Hatch.Mins.x
			&& Hatch.Trace( new Ray( eye, WorldRotation.Inverse * look.Forward ), 200, out _ );
	}

	bool IPressable.CanPress( IPressable.Event e ) => SeatFor( e ).IsValid();

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => SeatFor( e )?.GetTooltip( e );

	bool IPressable.Press( IPressable.Event e ) => SeatFor( e )?.Press( e ) == true;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var seat = LocalSeat;
		// A player's view is seen from their seat, so it starts over in another one. Getting in does this by itself.
		if ( seat.IsValid() && _mySeat.IsValid() && seat != _mySeat ) seat.GetOccupant().EyeAngles = Angles.Zero;
		// Whoever gets up on a boat that moves is still on its deck, so they go as fast as the boat does.
		var hasLeft = !seat.IsValid() && _mySeat.IsValid() && _me.IsValid() && _me.Body.IsValid();
		if ( hasLeft && GetComponent<VehicleHull>().IsValid() )
			_me.Body.Velocity = GetComponent<Rigidbody>()?.GetVelocityAtPoint( _me.WorldPosition ) ?? default;
		_mySeat = seat;
		_me = seat?.GetOccupant();
		HoldView( Inside.Contains( seat ) ? seat.GetOccupant() : null );
		// In a menu, the same keys do something else.
		if ( !seat.IsValid() || Input.MouseCursorVisible ) return;

		var wanted = FindWanted( Seats.ToArray(), seat );
		if ( wanted.IsValid() && wanted != seat ) ChangeSeat( seat.GetOccupant(), wanted );
	}

	/// <summary>The seat that the keys and the mouse wheel ask for in this frame, or null.</summary>
	static VehicleSeat FindWanted( VehicleSeat[] seats, VehicleSeat from )
	{
		var number = Array.FindIndex( Keys, key => Input.Pressed( key ) );
		if ( number >= 0 && number < seats.Length ) return seats[number];
		if ( Input.Pressed( "SlotNext" ) ) return FindNext( seats, from, 1 );
		return Input.Pressed( "SlotPrev" ) ? FindNext( seats, from, -1 ) : null;
	}

	protected override void OnDisabled() => HoldView( null );

	/// <summary>
	/// Has a player who is in the hold look at the vehicle from outside until they leave, as there is nothing to see in there.
	/// </summary>
	/// <param name="player">The player at this screen if they are in the hold, or null.</param>
	void HoldView( PlayerController player )
	{
		if ( player != _insider )
		{
			if ( _insider.IsValid() ) _insider.ThirdPerson = _wasThirdPerson;
			_insider = player;
			if ( player.IsValid() ) _wasThirdPerson = player.ThirdPerson;
		}
		if ( !player.IsValid() ) return;
		player.ThirdPerson = true;
		Input.Clear( player.ToggleCameraModeButton );
	}

	/// <summary>
	/// The next empty seat, or with none left, the next one that a soldier gives up. From inside the hold, the search starts at either end.
	/// </summary>
	/// <param name="seats">The seats in the order of the number keys.</param>
	/// <param name="from">The seat that the player is in.</param>
	/// <param name="step">1 to search forward, or -1 to search backward.</param>
	static VehicleSeat FindNext( VehicleSeat[] seats, VehicleSeat from, int step )
	{
		var start = Array.IndexOf( seats, from );
		var count = seats.Length - 1;
		if ( start < 0 ) (start, count) = (step > 0 ? -1 : seats.Length, seats.Length);
		var others = Enumerable.Range( 1, count )
			.Select( i => seats[(start + i * step + i * seats.Length) % seats.Length] )
			.ToArray();
		return others.FirstOrDefault( seat => !seat.IsOccupied )
			?? others.FirstOrDefault( seat => !seat.GetOccupant().IsValid() );
	}

	/// <summary>
	/// Moves a player who asks the host to another seat. Another player keeps theirs. A soldier takes the seat that comes free instead.
	/// </summary>
	[Rpc.Host]
	void ChangeSeat( PlayerController player, VehicleSeat to )
	{
		if ( !player.IsValid() || (player.Network.Owner ?? Connection.Host) != Rpc.Caller ) return;
		var from = AllSeats.FirstOrDefault( seat => seat.GetOccupant() == player );
		if ( !from.IsValid() || !to.IsValid() || !Seats.Contains( to ) || to.GetOccupant().IsValid() ) return;

		var soldier = to.GetOccupant<BaseNpc>();
		if ( soldier.IsValid() ) soldier.ExitSeat();

		// The seat does the same for a player who asks to get in.
		player.GameObject.SetParent( to.SeatPosition, true );
		using ( Rpc.FilterInclude( player.Network.Owner ?? Connection.Host ) )
			to.Sit( player );

		if ( soldier.IsValid() && !from.Aims.IsValid() && soldier.EnterSeat( from ) )
			soldier.Animation.SetLookTarget( from.Outlook );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !Driver.IsValid() ) return;
		if ( Driver.GetOccupant() is var driver && driver != _atWheel )
		{
			_atWheel = driver;
			if ( driver.IsValid() ) GiveControls( driver );
		}

		if ( !_nextCheck ) return;
		_nextCheck = 0.25f;
		SeatSoldiers();
	}

	/// <summary>
	/// Has soldiers get out after the player they follow, or get in after them. A vehicle that goes too fast doesn't let them.
	/// </summary>
	void SeatSoldiers()
	{
		if ( GetComponent<Rigidbody>() is { } body && body.Velocity.Length > BoardingSpeed ) return;
		var players = AllSeats
			.Select( seat => seat.GetOccupant() )
			.Where( player => player.IsValid() )
			.Select( player => player.GameObject )
			.ToHashSet();
		_aboard.RemoveWhere( soldier => !soldier.IsValid() || !soldier.IsSeated );
		foreach ( var soldier in _aboard.Where( soldier => !players.Contains( soldier.Leader ) ).ToArray() )
		{
			soldier.ExitSeat();
			soldier.Animation.ClearLookTarget();
		}

		if ( players.Count == 0 ) return;
		var followers = Scene.GetAll<IRidesAlong>().OfType<CombatNpc>()
			.Where( soldier => players.Contains( soldier.Leader ) && !soldier.IsSeated && soldier.Health > 0
				&& DistanceTo( soldier.WorldPosition ) < BoardingRange )
			.OrderBy( soldier => DistanceTo( soldier.WorldPosition ) )
			.ToList();
		foreach ( var seat in Passengers.Where( seat => seat.IsValid() && !seat.IsOccupied && !seat.Aims.IsValid() ) )
		{
			// A soldier who can't get in, such as one who lies on the ground, doesn't keep the others out.
			if ( followers.Find( soldier => !soldier.IsSeated && soldier.EnterSeat( seat ) ) is not { } follower ) return;
			_aboard.Add( follower );
			follower.Animation.SetLookTarget( seat.Outlook );
		}
	}

	/// <summary>
	/// Gives the controls to the driver. The Sandbox game gives them to whoever has been aboard the longest, in any seat. Its component of
	/// a player joins the end of that line when it is switched on, so switching everybody else's off and on leaves the driver in front.
	/// </summary>
	void GiveControls( PlayerController driver )
	{
		if ( Game.TypeLibrary.GetType<Component>( "Player" ) is not { } type ) return;
		foreach ( var rider in AllSeats.Select( seat => seat.GetOccupant() ).Where( rider => rider.IsValid() && rider != driver ) )
		{
			if ( rider.Components.Get( type.TargetType ) is not { } player ) continue;
			player.Enabled = false;
			player.Enabled = true;
		}
	}

	/// <summary>Distance in inches to the nearest side of the vehicle, which can be a long one.</summary>
	float DistanceTo( Vector3 position )
	{
		var point = WorldTransform.PointToLocal( position );
		return point.Distance( (GetComponent<SkinnedModelRenderer>()?.Model?.Bounds ?? default).ClosestPoint( point ) );
	}

	/// <summary>Puts everybody out of a vehicle that blows up, with the damage of a blast that they sat in.</summary>
	/// <param name="damage">Damage of the blast.</param>
	/// <param name="attacker">Whoever blew the vehicle up, if anybody did.</param>
	internal void BlowUp( float damage, GameObject attacker )
	{
		foreach ( var seat in AllSeats )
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

			var hit = new DamageInfo( damage, attacker.IsValid() ? attacker : GameObject, GameObject )
			{
				Origin = WorldPosition,
				Position = victim.WorldPosition
			};
			hit.Tags.Add( DamageTags.Explosion );
			victim.GetComponent<IDamageable>()?.OnDamage( hit );
		}
	}
}
