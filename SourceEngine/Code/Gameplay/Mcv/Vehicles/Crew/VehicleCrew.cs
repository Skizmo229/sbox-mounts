using System;
using Sandbox.Movement;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>Who sits where in a vehicle, how players and soldiers get in, and how players change seats.</summary>
/// <remarks>
/// The first player who presses use on the vehicle drives, and the next ones ride along. The number keys and the mouse wheel change seats.
/// Soldiers get in and out after the player that they follow, but don't man guns. A closed hold is only reached by pressing use at its
/// hatch, and no key leads there.
/// </remarks>
[Title( "Vehicle Crew" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class VehicleCrew : Component, Component.IPressable
{
	/// <summary>Distance from the vehicle within which soldiers get in, in inches.</summary>
	const float BoardingRange = 125;
	/// <summary>Soldiers don't get in or out while the vehicle is faster than this, in inches per second.</summary>
	const float MaxBoardingSpeed = 60;
	/// <summary>The keys for the first ten seats, the driver's first.</summary>
	static readonly string[] SeatKeys = [.. Enumerable.Range( 1, 10 ).Select( key => $"Slot{key % 10}" )];

	/// <summary>The driver's seat.</summary>
	[Property] public VehicleSeat Driver { get; set; }
	/// <summary>The other seats outside of a closed hold, the gunners' first.</summary>
	[Property] public List<VehicleSeat> Passengers { get; set; } = [];
	/// <summary>The seats in a closed hold.</summary>
	[Property] public List<VehicleSeat> Inside { get; set; } = [];
	/// <summary>Box around the hatch at the rear that leads to the hold.</summary>
	[Property] public BBox Hatch { get; set; }

	/// <summary>Whether the vehicle can tow a trailer.</summary>
	[Property] public bool CanTow { get; set; }
	/// <summary>Point at the rear where the vehicle tows a trailer.</summary>
	[Property] public Vector3 Hitch { get; set; }
	/// <summary>For a tractor: center of the plate that a semi-trailer rests on.</summary>
	[Property] public Vector3? FifthWheel { get; set; }

	/// <summary>On the host: the soldiers who got in after a player.</summary>
	readonly HashSet<CombatNpc> _seatedSoldiers = [];
	/// <summary>On the host.</summary>
	TimeUntil _nextSoldierCheck;
	/// <summary>On the host: the driver who was given the controls.</summary>
	PlayerController _currentDriver;
	/// <summary>Seat of this machine's player in the last frame.</summary>
	VehicleSeat _lastLocalSeat;
	PlayerController _lastLocalPlayer;
	/// <summary>This machine's player while they are in the hold.</summary>
	PlayerController _playerInHold;
	/// <summary>Whether that player had a third-person view before.</summary>
	bool _wasThirdPerson;

	/// <summary>The seats outside of a closed hold in the order of the number keys, the driver's first.</summary>
	internal IEnumerable<VehicleSeat> Seats => Passengers.Prepend( Driver ).Where( seat => seat.IsValid() );

	/// <summary>Those and the seats in the hold.</summary>
	IEnumerable<VehicleSeat> AllSeats => Seats.Concat( Inside.Where( seat => seat.IsValid() ) );

	internal bool IsAnybodyAboard => AllSeats.Any( seat => seat.IsOccupied );

	/// <summary>The seat of this machine's player, or null if they aren't aboard.</summary>
	internal VehicleSeat LocalSeat => AllSeats.FirstOrDefault( seat => seat.GetOccupant() is { IsValid: true, IsProxy: false } );

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var seat = LocalSeat;
		UpdateTowing( seat );
		// Eye angles are relative to the seat, so they start over in another one. Getting in does this by itself.
		if ( seat.IsValid() && _lastLocalSeat.IsValid() && seat != _lastLocalSeat ) seat.GetOccupant().EyeAngles = Angles.Zero;
		// Whoever gets up on a moving boat keeps its speed, as they are still on deck.
		var hasLeft = !seat.IsValid() && _lastLocalSeat.IsValid() && _lastLocalPlayer.IsValid() && _lastLocalPlayer.Body.IsValid();
		if ( hasLeft && GetComponent<VehicleHull>().IsValid() )
			_lastLocalPlayer.Body.Velocity = GetComponent<Rigidbody>()?.GetVelocityAtPoint( _lastLocalPlayer.WorldPosition ) ?? default;
		_lastLocalSeat = seat;
		_lastLocalPlayer = seat?.GetOccupant();
		UpdateHoldCamera( Inside.Contains( seat ) ? seat.GetOccupant() : null );
		// The same keys do other things in a menu.
		if ( !seat.IsValid() || Input.MouseCursorVisible ) return;

		var wanted = FindRequestedSeat( Seats.ToArray(), seat );
		if ( wanted.IsValid() && wanted != seat ) ChangeSeat( seat.GetOccupant(), wanted );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !Driver.IsValid() ) return;
		if ( Driver.GetOccupant() is var driver && driver != _currentDriver )
		{
			_currentDriver = driver;
			if ( driver.IsValid() ) GiveControls( driver );
		}

		if ( !_nextSoldierCheck ) return;
		_nextSoldierCheck = 0.25f;
		SeatSoldiers();
	}

	protected override void OnDisabled() => UpdateHoldCamera( null );

	/// <summary>
	/// The seat that a player who presses use gets, or null. The hatch of a full hold is like any other part of the vehicle.
	/// </summary>
	BaseChair FindSeatFor( IPressable.Event e )
	{
		if ( e.Source is not PlayerController player || player.GetComponentInParent<ISitTarget>() is not null ) return null;
		var isAtHatch = IsLookingAtHatch( e.Ray ?? player.EyeTransform.ForwardRay );
		var seats = isAtHatch ? AllSeats.OrderByDescending( Inside.Contains ) : Seats;
		return seats.FirstOrDefault( seat => seat.CanEnter( player ) );
	}

	/// <summary>Whether somebody behind the vehicle looks at the hatch.</summary>
	bool IsLookingAtHatch( Ray look )
	{
		var eye = WorldTransform.PointToLocal( look.Position );
		return Inside.Count > 0 && eye.x < Hatch.Mins.x
			&& Hatch.Trace( new Ray( eye, WorldRotation.Inverse * look.Forward ), 200, out _ );
	}

	// A trailer that is backed up to often has its drawbar under the vehicle, so whoever looks there looks at the vehicle.

	bool IPressable.CanPress( IPressable.Event e ) => VehicleTrailer.FindAt( e ).IsValid() || FindSeatFor( e ).IsValid();

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) =>
		VehicleTrailer.FindAt( e ) is { } trailer ? trailer.GetHitchTooltip() : FindSeatFor( e )?.GetTooltip( e );

	bool IPressable.Press( IPressable.Event e )
	{
		if ( VehicleTrailer.FindAt( e ) is not { } trailer ) return FindSeatFor( e )?.Press( e ) == true;
		trailer.ToggleHitch( e.Source as PlayerController );
		return true;
	}

	/// <summary>The seat that the keys or the mouse wheel ask for in this frame, or null.</summary>
	static VehicleSeat FindRequestedSeat( VehicleSeat[] seats, VehicleSeat from )
	{
		var number = Array.FindIndex( SeatKeys, key => Input.Pressed( key ) );
		if ( number >= 0 && number < seats.Length ) return seats[number];
		if ( Input.Pressed( "SlotNext" ) ) return FindNextSeat( seats, from, 1 );
		return Input.Pressed( "SlotPrev" ) ? FindNextSeat( seats, from, -1 ) : null;
	}

	/// <summary>Keeps a player in the hold in third person, as there is nothing to see in there.</summary>
	/// <param name="player">This machine's player if they are in the hold, or null.</param>
	void UpdateHoldCamera( PlayerController player )
	{
		if ( player != _playerInHold )
		{
			if ( _playerInHold.IsValid() ) _playerInHold.ThirdPerson = _wasThirdPerson;
			_playerInHold = player;
			if ( player.IsValid() ) _wasThirdPerson = player.ThirdPerson;
		}
		if ( !player.IsValid() ) return;
		player.ThirdPerson = true;
		Input.Clear( player.ToggleCameraModeButton );
	}

	/// <summary>The next empty seat, or else the next one with an NPC in it. From the hold, the search starts at either end.</summary>
	/// <param name="step">1 to search forward, or -1 to search backward.</param>
	static VehicleSeat FindNextSeat( VehicleSeat[] seats, VehicleSeat from, int step )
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

	/// <summary>For an [Rpc.Host] method: whether the player that it names called it. The host speaks for one without an owner.</summary>
	internal static bool IsSender( PlayerController player ) =>
		player.IsValid() && (player.Network.Owner ?? Connection.Host) == Rpc.Caller;

	/// <summary>Moves a player to a seat without a player. An NPC there gets the seat that comes free.</summary>
	[Rpc.Host]
	void ChangeSeat( PlayerController player, VehicleSeat to )
	{
		if ( !IsSender( player ) ) return;
		var from = AllSeats.FirstOrDefault( seat => seat.GetOccupant() == player );
		if ( !from.IsValid() || !to.IsValid() || !Seats.Contains( to ) || to.GetOccupant().IsValid() ) return;

		var soldier = to.GetOccupant<BaseNpc>();
		if ( soldier.IsValid() ) soldier.ExitSeat();

		// The same as what BaseChair does for a player who gets in.
		player.GameObject.SetParent( to.SeatPosition, true );
		using ( Rpc.FilterInclude( player.Network.Owner ?? Connection.Host ) )
			to.Sit( player );

		if ( soldier.IsValid() && !from.Turret.IsValid() && soldier.EnterSeat( from ) )
			soldier.Animation.SetLookTarget( from.LookTarget );
	}

	/// <summary>Has soldiers get out after the player that they follow, or get in after them.</summary>
	void SeatSoldiers()
	{
		if ( GetComponent<Rigidbody>() is { } body && body.Velocity.Length > MaxBoardingSpeed ) return;
		var players = AllSeats
			.Select( seat => seat.GetOccupant() )
			.Where( player => player.IsValid() )
			.Select( player => player.GameObject )
			.ToHashSet();
		_seatedSoldiers.RemoveWhere( soldier => !soldier.IsValid() || !soldier.IsSeated );
		foreach ( var soldier in _seatedSoldiers.Where( soldier => !players.Contains( soldier.Leader ) ).ToArray() )
		{
			soldier.ExitSeat();
			soldier.Animation.ClearLookTarget();
		}

		if ( players.Count == 0 ) return;
		var followers = Scene.GetAll<IVehicleFollower>().OfType<CombatNpc>()
			.Where( soldier => players.Contains( soldier.Leader ) && !soldier.IsSeated && soldier.Health > 0
				&& DistanceTo( soldier.WorldPosition ) < BoardingRange )
			.OrderBy( soldier => DistanceTo( soldier.WorldPosition ) )
			.ToList();
		foreach ( var seat in Passengers.Where( seat => seat.IsValid() && !seat.IsOccupied && !seat.Turret.IsValid() ) )
		{
			// Skips soldiers who can't get in, such as one who lies on the ground.
			if ( followers.Find( soldier => !soldier.IsSeated && soldier.EnterSeat( seat ) ) is not { } follower ) return;
			_seatedSoldiers.Add( follower );
			follower.Animation.SetLookTarget( seat.LookTarget );
		}
	}

	/// <summary>
	/// Gives the controls to the driver. The Sandbox game gives them to whoever's Player component has been enabled the longest, in any
	/// seat, so toggling everybody else's puts the driver first.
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

	/// <summary>Distance to the nearest side of the vehicle, in inches.</summary>
	float DistanceTo( Vector3 position )
	{
		var point = WorldTransform.PointToLocal( position );
		return point.Distance( (GetComponent<SkinnedModelRenderer>()?.Model?.Bounds ?? default).ClosestPoint( point ) );
	}

	/// <summary>Throws everybody out of a vehicle that blows up, and damages them with the explosion.</summary>
	internal void EjectAndDamage( float damage, GameObject attacker )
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
