using System;
using Sandbox.Movement;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Who sits where. The first player to get in drives and the next ones ride along, wherever on the vehicle they press use. From there the number
/// keys and the mouse wheel take them to other seats. A soldier who follows one of them gets in too, and out again after them.
/// The seats in a closed hold are only for players who press use at its hatch, and no key leads there. Soldiers don't sit at a vehicle's own guns.
/// </summary>
[Title( "Vehicle Crew" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleCrew : Component, Component.IPressable
{
	[Property] public VehicleSeat Driver { get; set; }
	[Property] public List<VehicleSeat> Passengers { get; set; } = [];
	/// <summary>The seats in its hold.</summary>
	[Property] public List<VehicleSeat> Inside { get; set; } = [];
	/// <summary>The hatch at the back that leads to those.</summary>
	[Property] public BBox Hatch { get; set; }

	/// <summary>Whether it can tow something, where at its back it does so, and for a tractor, the middle of the plate that a semi-trailer lies on.</summary>
	[Property] public bool CanTow { get; set; }
	[Property] public Vector3 Hitch { get; set; }
	[Property] public Vector3? FifthWheel { get; set; }

	/// <summary>How near the vehicle a soldier has to be to get in, and how slow it has to go.</summary>
	const float BoardingRange = 125, BoardingSpeed = 60;

	/// <summary>The keys for the first ten seats, the driver's first.</summary>
	static readonly string[] Keys = [.. Enumerable.Range( 1, 10 ).Select( key => $"Slot{key % 10}" )];

	readonly HashSet<CombatNpc> _aboard = [];
	TimeUntil _nextCheck;
	PlayerController _atWheel;
	VehicleSeat _mySeat;
	PlayerController _me;
	PlayerController _insider;
	bool _wasThirdPerson;

	/// <summary>The driver's seat and then the others, in the order of the number keys.</summary>
	internal IEnumerable<VehicleSeat> Seats => Passengers.Prepend( Driver ).Where( seat => seat.IsValid() );

	/// <summary>Those and the ones inside.</summary>
	IEnumerable<VehicleSeat> AllSeats => Seats.Concat( Inside.Where( seat => seat.IsValid() ) );

	internal bool IsAnybodyAboard => AllSeats.Any( seat => seat.IsOccupied );

	/// <summary>Where the player at this screen sits, if they are aboard.</summary>
	internal VehicleSeat LocalSeat => AllSeats.FirstOrDefault( seat => seat.GetOccupant() is { IsValid: true, IsProxy: false } );

	/// <summary>With no room left inside, the hatch is like any other part of the vehicle.</summary>
	BaseChair SeatFor( IPressable.Event e ) => GetComponent<VehicleTrailer>()?.IsAtEye( e ) != true && e.Source is PlayerController player && player.GetComponentInParent<ISitTarget>() is null
		? (IsAtHatch( e.Ray ?? player.EyeTransform.ForwardRay ) ? AllSeats.OrderByDescending( Inside.Contains ) : Seats).FirstOrDefault( seat => seat.CanEnter( player ) ) : null;

	/// <summary>Whether somebody behind the vehicle looks at the hatch.</summary>
	bool IsAtHatch( Ray look )
	{
		var eye = WorldTransform.PointToLocal( look.Position );
		return Inside.Count > 0 && eye.x < Hatch.Mins.x && Hatch.Trace( new Ray( eye, WorldRotation.Inverse * look.Forward ), 200, out _ );
	}

	bool IPressable.CanPress( IPressable.Event e ) => SeatFor( e ).IsValid();

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => SeatFor( e )?.GetTooltip( e );

	bool IPressable.Press( IPressable.Event e ) => SeatFor( e )?.Press( e ) == true;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var seat = LocalSeat;
		// Which way they looked was from the seat that they left. Getting in does this by itself.
		if ( seat.IsValid() && _mySeat.IsValid() && seat != _mySeat ) seat.GetOccupant().EyeAngles = Angles.Zero;
		// Whoever gets up on a boat that moves is still on its deck, so they go as fast as it does.
		if ( !seat.IsValid() && _mySeat.IsValid() && _me.IsValid() && _me.Body.IsValid() && GetComponent<VehicleHull>().IsValid() )
			_me.Body.Velocity = GetComponent<Rigidbody>()?.GetVelocityAtPoint( _me.WorldPosition ) ?? default;
		_mySeat = seat;
		_me = seat?.GetOccupant();
		HoldView( Inside.Contains( seat ) ? seat.GetOccupant() : null );
		// The same keys do something else in a menu.
		if ( !seat.IsValid() || Input.MouseCursorVisible ) return;

		var seats = Seats.ToArray();
		var wanted = Array.FindIndex( Keys, key => Input.Pressed( key ) ) is >= 0 and var i && i < seats.Length ? seats[i]
			: Input.Pressed( "SlotNext" ) ? FindNext( seats, seat, 1 ) : Input.Pressed( "SlotPrev" ) ? FindNext( seats, seat, -1 ) : null;
		if ( wanted.IsValid() && wanted != seat ) ChangeSeat( seat.GetOccupant(), wanted );
	}

	protected override void OnDisabled() => HoldView( null );

	/// <summary>The hold has nothing in it to see, so whoever is in there looks at the vehicle from outside until they leave.</summary>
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

	/// <summary>The next empty seat that way round, or with none left, the next one that a soldier gives up. From inside, it starts at either end.</summary>
	static VehicleSeat FindNext( VehicleSeat[] seats, VehicleSeat from, int step )
	{
		var start = Array.IndexOf( seats, from );
		var count = seats.Length - 1;
		if ( start < 0 ) (start, count) = (step > 0 ? -1 : seats.Length, seats.Length);
		var others = Enumerable.Range( 1, count ).Select( i => seats[(start + i * step + i * seats.Length) % seats.Length] ).ToArray();
		return others.FirstOrDefault( seat => !seat.IsOccupied ) ?? others.FirstOrDefault( seat => !seat.GetOccupant().IsValid() );
	}

	/// <summary>Moves a player who asks to another seat. Another player keeps theirs. A soldier takes the one that comes free.</summary>
	[Rpc.Host]
	void ChangeSeat( PlayerController player, VehicleSeat to )
	{
		if ( !player.IsValid() || (player.Network.Owner ?? Connection.Host) != Rpc.Caller ) return;
		var from = AllSeats.FirstOrDefault( seat => seat.GetOccupant() == player );
		if ( !from.IsValid() || !to.IsValid() || !Seats.Contains( to ) || to.GetOccupant().IsValid() ) return;

		var soldier = to.GetOccupant<BaseNpc>();
		if ( soldier.IsValid() ) soldier.ExitSeat();

		// The same as the seat does for a player who asks to get in.
		player.GameObject.SetParent( to.SeatPosition, true );
		using ( Rpc.FilterInclude( player.Network.Owner ?? Connection.Host ) )
			to.Sit( player );

		if ( soldier.IsValid() && !from.Aims.IsValid() && soldier.EnterSeat( from ) ) soldier.Animation.SetLookTarget( from.Outlook );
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
		if ( GetComponent<Rigidbody>() is { } body && body.Velocity.Length > BoardingSpeed ) return;
		var players = AllSeats.Select( seat => seat.GetOccupant() ).Where( player => player.IsValid() ).Select( player => player.GameObject ).ToHashSet();
		_aboard.RemoveWhere( soldier => !soldier.IsValid() || !soldier.IsSeated );
		foreach ( var soldier in _aboard.Where( soldier => !players.Contains( soldier.Leader ) ).ToArray() )
		{
			soldier.ExitSeat();
			soldier.Animation.ClearLookTarget();
		}

		if ( players.Count == 0 ) return;
		var followers = Scene.GetAll<IRidesAlong>().OfType<CombatNpc>().Where( soldier => players.Contains( soldier.Leader ) && !soldier.IsSeated && soldier.Health > 0
			&& DistanceTo( soldier.WorldPosition ) < BoardingRange ).OrderBy( soldier => DistanceTo( soldier.WorldPosition ) ).ToList();
		foreach ( var seat in Passengers.Where( seat => seat.IsValid() && !seat.IsOccupied && !seat.Aims.IsValid() ) )
		{
			// One who can't get in, as somebody who lies on the ground can't, doesn't keep the others out.
			if ( followers.Find( soldier => !soldier.IsSeated && soldier.EnterSeat( seat ) ) is not { } follower ) return;
			_aboard.Add( follower );
			follower.Animation.SetLookTarget( seat.Outlook );
		}
	}

	/// <summary>
	/// The Sandbox game gives the controls to whoever has been aboard the longest, in any seat. Its part of a player joins the end of that line
	/// when it is switched on, so switching everybody else's off and on leaves whoever is at the wheel in front.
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

	/// <summary>From the nearest side of the vehicle, which can be a long one.</summary>
	float DistanceTo( Vector3 position )
	{
		var point = WorldTransform.PointToLocal( position );
		return point.Distance( (GetComponent<SkinnedModelRenderer>()?.Model?.Bounds ?? default).ClosestPoint( point ) );
	}

	/// <summary>Puts everybody out of a vehicle that blows up, with the damage of a blast that they sat in.</summary>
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

			var hit = new DamageInfo( damage, attacker.IsValid() ? attacker : GameObject, GameObject ) { Origin = WorldPosition, Position = victim.WorldPosition };
			hit.Tags.Add( DamageTags.Explosion );
			victim.GetComponent<IDamageable>()?.OnDamage( hit );
		}
	}
}
