using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// What somebody aboard sees of the vehicle, in the corner of their own screen: how fast it goes, how much damage it can still take, and
/// for a while after they first get in, what the real vehicle was like.
/// </summary>
[Title( "Vehicle Display" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleDisplay : Component
{
	/// <summary>The component of the Sandbox game that drives the vehicle.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>Who is aboard.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>How much damage the vehicle can still take.</summary>
	[Property] public VehicleHealth Health { get; set; }
	/// <summary>Name of the vehicle.</summary>
	[Property] public string Name { get; set; }
	/// <summary>What there is to know about the real vehicle, in the order that it is shown in.</summary>
	[Property] public Dictionary<string, string> Facts { get; set; } = [];
	/// <summary>Engine speed at which the bar for it is full, in turns per minute.</summary>
	[Property] public float MaxRpm { get; set; }
	/// <summary>Engine speed above which the bar for it is red, in turns per minute.</summary>
	[Property] public float RedLine { get; set; }
	/// <summary>What drives the vehicle on water. A boat's speed is in knots, and it has no gears.</summary>
	[Property] public VehicleHull Hull { get; set; }

	/// <summary>The button that opens and closes the facts. It does nothing else in a seat.</summary>
	const string FactsAction = "Duck";
	/// <summary>How long the facts are open when somebody first gets in, in seconds.</summary>
	const float Introduction = 12;
	/// <summary>One mile per hour and one knot in inches per second.</summary>
	const float Mph = 17.6f, Knot = 20.254f;

	/// <summary>What the display looks like.</summary>
	const string Style = """
		.vehicle { position: absolute; right: 38px; bottom: 38px; flex-direction: column; align-items: flex-end; font-family: Poppins; color: white; }
		.box { flex-direction: column; width: 270px; margin-top: 10px; padding: 12px 20px 16px 20px; background-color: rgba( 0, 0, 0, 0.6 ); border-radius: 10px; }
		.line { flex-direction: row; align-items: center; justify-content: space-between; }
		.bar { height: 10px; margin-top: 6px; background-color: rgba( 255, 255, 255, 0.15 ); border-radius: 5px; }
		.fill { height: 100%; background-color: white; border-radius: 5px; }
		.fill.red { background-color: #ff4a3d; }
		.heading { white-space: nowrap; font-size: 15px; font-weight: 800; letter-spacing: 2px; }
		.amount { font-size: 15px; font-weight: 700; }
		.health .fill { background-color: #7cb55c; }
		.health.hurt .fill { background-color: #f2c14e; }
		.health.critical .fill { background-color: #ff4a3d; }
		.health.critical .amount { color: #ff4a3d; }
		.gear { font-size: 32px; font-weight: 700; color: #a9c77b; }
		.speed { font-size: 62px; font-weight: 800; line-height: 62px; margin-left: auto; }
		.unit { font-size: 16px; font-weight: 600; margin-left: 8px; margin-top: 26px; opacity: 0.7; }
		.facts { width: 390px; }
		.facts.closed { display: none; }
		.name { font-size: 22px; font-weight: 800; }
		.about { font-size: 13px; opacity: 0.6; margin-bottom: 8px; }
		.fact { font-size: 15px; width: 125px; opacity: 0.7; line-height: 20px; }
		.value { font-size: 15px; font-weight: 600; flex-grow: 1; line-height: 20px; }
		.seats { flex-direction: row; flex-wrap: wrap; margin-top: 4px; }
		.seat { width: 20px; height: 20px; margin: 4px 3px 0 0; line-height: 20px; text-align: center; font-size: 12px; font-weight: 700; border-radius: 4px; background-color: rgba( 255, 255, 255, 0.15 ); }
		.seat.soldier { background-color: #7cb55c; }
		.seat.player { background-color: #ff4a3d; }
		.seat.mine { background-color: white; color: black; }
		.foot { flex-direction: row; align-items: center; margin-top: 10px; font-size: 13px; }
		.key { padding: 2px 8px; margin-right: 8px; font-weight: 700; border-radius: 4px; background-color: rgba( 255, 255, 255, 0.2 ); }
		""";

	/// <summary>The object of the display while it is on the screen.</summary>
	GameObject _screen;
	/// <summary>The box of the facts, that of the health and the bar in it, and the bar for the engine speed.</summary>
	Panel _facts, _health, _healthFill, _revs;
	/// <summary>
	/// The texts that change: speed, gear, health in its own box and among the facts, what kind of seat the player is in, and its number.
	/// </summary>
	Label _speed, _gear, _amount, _condition, _seat, _seatNumber;
	/// <summary>The squares of the seats.</summary>
	Panel[] _seats;
	/// <summary>Whether the player has been in the vehicle before, and whether the facts are open.</summary>
	bool _met, _isFactsOpen;
	/// <summary>When the facts close by themselves.</summary>
	TimeUntil _factsClose;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( Crew?.LocalSeat.IsValid() != true )
		{
			_isFactsOpen = false;
			Hide();
			return;
		}

		if ( !_met )
		{
			_met = _isFactsOpen = true;
			_factsClose = Introduction;
		}
		else if ( Input.Pressed( FactsAction ) )
		{
			_isFactsOpen = !_isFactsOpen;
			_factsClose = float.PositiveInfinity;
		}
		else if ( _factsClose ) _isFactsOpen = false;

		if ( IsHudHidden )
		{
			Hide();
			return;
		}
		if ( !_screen.IsValid() ) Show();
		ShowSpeed();
		ShowHealth();
		ShowSeats();
		_facts.SetClass( "closed", !_isFactsOpen );
	}

	protected override void OnDisabled() => Hide();

	/// <summary>Shows the speed, the gear and the engine speed.</summary>
	void ShowSpeed()
	{
		var isBoat = Hull.IsValid() && !Hull.IsAmphibious;
		var speed = Vehicle.Read<float>( "Speed" ) / (isBoat ? Knot : Mph);
		_speed.Text = $"{MathF.Abs( speed ):0}";
		_gear.Text = GearText( isBoat, speed );
		var rpm = isBoat ? Hull.Rpm : Vehicle.Read<float>( "SoundRpm" );
		Fill( _revs, rpm / MaxRpm );
		_revs.SetClass( "red", rpm > RedLine );
	}

	/// <summary>
	/// The gear: its number, R for reverse or N for neutral. A boat only has F for ahead, R for astern and N for neither.
	/// </summary>
	string GearText( bool isBoat, float speed )
	{
		var isPulling = Vehicle.Read<bool>( "ThrottleDown" );
		var isReversing = Vehicle.Read<bool>( "Reversing" );
		if ( isBoat )
		{
			if ( !isPulling || Vehicle.Read<bool>( "WheelsLocked" ) ) return "N";
			return isReversing ? "R" : "F";
		}
		if ( isReversing || speed < -1 ) return "R";
		return speed < 1 && !isPulling ? "N" : $"{Vehicle.Read<int>( "Gear" ) + 1}";
	}

	/// <summary>Shows how much damage the vehicle can still take.</summary>
	void ShowHealth()
	{
		var (health, most) = (Health.Health, MathF.Max( Health.MaxHealth, 1 ));
		var amount = $"{MathF.Ceiling( health ):0} / {most:0}";
		_amount.Text = _condition.Text = amount;
		Fill( _healthFill, health / most );
		_health.SetClass( "critical", health <= most * 0.2f );
		_health.SetClass( "hurt", health <= most * 0.5f && health > most * 0.2f );
	}

	/// <summary>Shows who sits where, and the player's own seat.</summary>
	void ShowSeats()
	{
		var mine = Crew.LocalSeat;
		foreach ( var (seat, i) in Crew.Seats.Take( _seats.Length ).Select( ( seat, i ) => (seat, i) ) )
		{
			var rider = seat.GetOccupant();
			_seats[i].SetClass( "mine", seat == mine );
			_seats[i].SetClass( "player", seat != mine && rider.IsValid() );
			_seats[i].SetClass( "soldier", !rider.IsValid() && seat.IsOccupied );
		}
		var inside = Crew.Inside.IndexOf( mine );
		_seat.Text = SeatText( mine );
		_seatNumber.Text = inside >= 0
			? $"Seat {inside + 1} of {Crew.Inside.Count}"
			: $"Seat {Crew.Seats.TakeWhile( seat => seat != mine ).Count() + 1} of {_seats.Length}";
	}

	/// <summary>What kind of seat this is.</summary>
	string SeatText( VehicleSeat seat )
	{
		if ( seat == Crew.Driver ) return "DRIVER";
		if ( seat.Aims.IsValid() ) return "GUNNER";
		return Crew.Inside.Contains( seat ) ? "INSIDE" : "PASSENGER";
	}

	/// <summary>Fills a bar up to a share of it.</summary>
	static void Fill( Panel bar, float share ) => bar.Style.Width = Length.Percent( share.Clamp( 0, 1 ) * 100 );

	/// <summary>
	/// Whether the Sandbox game hides its own health display, which this one goes with. Anything in that game can hide it, such as the
	/// camera that takes pictures. The game is asked by the names of its type and method, as other games don't have them.
	/// </summary>
	internal static bool IsHudHidden
	{
		get
		{
			var method = Game.TypeLibrary.GetType( "Hud" )?.Methods.FirstOrDefault( other => other.Name == "IsVisible" );
			if ( method is not { IsStatic: true, Parameters: [{ ParameterType.IsEnum: true } element] } isVisible ) return false;
			return Enum.TryParse( element.ParameterType, "Vitals", out var vitals ) && !isVisible.InvokeWithReturn<bool>( null, [vitals] );
		}
	}

	/// <summary>Takes the display off the screen.</summary>
	void Hide()
	{
		_screen?.Destroy();
		_screen = null;
	}

	/// <summary>Puts the display on the screen.</summary>
	void Show()
	{
		_screen = new GameObject( Scene, true, "MCV vehicle display" ) { NetworkMode = NetworkMode.Never };
		_screen.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = _screen.AddComponent<ScreenPanel>();
		// The display is below the game's own menus.
		screen.ZIndex = 10;
		var overlay = screen.AddOverlay();
		overlay.StyleSheet.Parse( Style );
		var column = Add( overlay, "vehicle" );

		AddFacts( column );
		AddSeats( column );
		AddHealth( column );
		AddSpeed( column );
	}

	/// <summary>Adds the box of what the real vehicle was like.</summary>
	void AddFacts( Panel column )
	{
		_facts = Add( column, "box facts" );
		Write( _facts, "name", Name );
		Write( _facts, "about", "What the real one could do" );
		foreach ( var (fact, value) in Facts ) AddFact( fact, value );
		_condition = AddFact( "Health", "" );
		var foot = Add( _facts, "foot" );
		Write( foot, "key", Input.GetButtonOrigin( FactsAction ) ?? FactsAction );
		Write( foot, "", "closes and opens this" );
		foot = Add( _facts, "foot" );
		Write( foot, "key", $"1 - {Math.Min( Crew.Seats.Count(), 10 ) % 10}" );
		Write( foot, "", "or the mouse wheel changes seats" );
	}

	/// <summary>Adds the box of the seats.</summary>
	void AddSeats( Panel column )
	{
		var seats = Add( column, "box" );
		var line = Add( seats, "line" );
		_seat = Write( line, "heading", "" );
		_seatNumber = Write( line, "amount", "" );
		var row = Add( seats, "seats" );
		_seats = [.. Crew.Seats.Select( ( _, i ) => Write( row, "seat", $"{i + 1}" ) )];
	}

	/// <summary>Adds the box of the vehicle's health.</summary>
	void AddHealth( Panel column )
	{
		_health = Add( column, "box health" );
		var line = Add( _health, "line" );
		Write( line, "heading", "HEALTH" );
		_amount = Write( line, "amount", "" );
		_healthFill = Add( Add( _health, "bar" ), "fill" );
	}

	/// <summary>Adds the box of the speed.</summary>
	void AddSpeed( Panel column )
	{
		var speed = Add( column, "box" );
		var line = Add( speed, "line" );
		_gear = Write( line, "gear", "" );
		_speed = Write( line, "speed", "" );
		Write( line, "unit", Hull.IsValid() && !Hull.IsAmphibious ? "KNOTS" : "MPH" );
		_revs = Add( Add( speed, "bar" ), "fill" );
	}

	/// <summary>Adds a line to the facts.</summary>
	/// <returns>The text of its value.</returns>
	Label AddFact( string fact, string value )
	{
		var line = Add( _facts, "line" );
		Write( line, "fact", fact );
		return Write( line, "value", value );
	}

	/// <summary>Adds a panel with some classes of the style.</summary>
	static Panel Add( Panel parent, string classes ) => new( parent, classes );

	/// <summary>Adds a text with some classes of the style.</summary>
	static Label Write( Panel parent, string classes, string text )
	{
		var label = new Label { Parent = parent, Text = text };
		label.AddClass( classes );
		return label;
	}
}
