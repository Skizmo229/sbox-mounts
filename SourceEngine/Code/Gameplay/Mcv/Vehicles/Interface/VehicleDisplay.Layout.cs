using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>The panels of the display and their style.</summary>
public sealed partial class VehicleDisplay
{
	const string StyleRules = """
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
		.trailer { padding: 4px 16px 14px 16px; }
		.trailer.closed { display: none; }
		.trailer .foot { font-size: 15px; font-weight: 600; }
		.key.closed { display: none; }
		.key { padding: 2px 8px; margin-right: 8px; font-weight: 700; border-radius: 4px; background-color: rgba( 255, 255, 255, 0.2 ); }
		""";

	/// <summary>The object that holds the panels while they are on the screen.</summary>
	GameObject _screen;
	Panel _factsBox, _healthBox, _healthFill, _rpmFill;
	Label _speedText, _gearText, _seatText, _seatNumberText;
	/// <summary>The health in its own box.</summary>
	Label _healthText;
	/// <summary>The health among the facts.</summary>
	Label _healthFact;
	/// <summary>One for each seat.</summary>
	Panel[] _seatSquares;
	/// <summary>What the driver can do about a trailer.</summary>
	Panel _trailerBox;
	Label _trailerKey, _trailerText;

	void Show()
	{
		_screen = new GameObject( Scene, true, "MCV vehicle display" ) { NetworkMode = NetworkMode.Never };
		_screen.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = _screen.AddComponent<ScreenPanel>();
		// Below the game's own menus.
		screen.ZIndex = 10;
		var overlay = screen.AddOverlay();
		overlay.StyleSheet.Parse( StyleRules );
		var column = AddPanel( overlay, "vehicle" );

		AddFacts( column );
		AddTrailer( column );
		AddSeats( column );
		AddHealth( column );
		AddSpeed( column );
	}

	void Hide()
	{
		_screen?.Destroy();
		_screen = null;
	}

	void AddFacts( Panel column )
	{
		_factsBox = AddPanel( column, "box facts" );
		AddLabel( _factsBox, "name", VehicleName );
		AddLabel( _factsBox, "about", "What the real one could do" );
		foreach ( var (fact, value) in Facts ) AddFact( fact, value );
		_healthFact = AddFact( "Health", "" );
		var foot = AddPanel( _factsBox, "foot" );
		AddLabel( foot, "key", StatsKey.Label );
		AddLabel( foot, "", "closes and opens this" );
		foot = AddPanel( _factsBox, "foot" );
		AddLabel( foot, "key", $"1 - {Math.Min( Crew.Seats.Count(), 10 ) % 10}" );
		AddLabel( foot, "", "or the mouse wheel changes seats" );
		if ( !Crew.CanTow ) return;
		foot = AddPanel( _factsBox, "foot" );
		AddLabel( foot, "key", VehicleCrew.HitchKeyLabel );
		AddLabel( foot, "", "hitches a trailer or towed gun behind this" );
	}

	void AddTrailer( Panel column )
	{
		_trailerBox = AddPanel( column, "box trailer closed" );
		var line = AddPanel( _trailerBox, "foot" );
		_trailerKey = AddLabel( line, "key", "" );
		_trailerText = AddLabel( line, "", "" );
	}

	void AddSeats( Panel column )
	{
		var seats = AddPanel( column, "box" );
		var line = AddPanel( seats, "line" );
		_seatText = AddLabel( line, "heading", "" );
		_seatNumberText = AddLabel( line, "amount", "" );
		var row = AddPanel( seats, "seats" );
		_seatSquares = [.. Crew.Seats.Select( ( _, i ) => AddLabel( row, "seat", $"{i + 1}" ) )];
	}

	void AddHealth( Panel column )
	{
		_healthBox = AddPanel( column, "box health" );
		var line = AddPanel( _healthBox, "line" );
		AddLabel( line, "heading", "HEALTH" );
		_healthText = AddLabel( line, "amount", "" );
		_healthFill = AddPanel( AddPanel( _healthBox, "bar" ), "fill" );
	}

	void AddSpeed( Panel column )
	{
		var speed = AddPanel( column, "box" );
		var line = AddPanel( speed, "line" );
		_gearText = AddLabel( line, "gear", "" );
		_speedText = AddLabel( line, "speed", "" );
		AddLabel( line, "unit", Hull.IsValid() && !Hull.IsAmphibious ? "KNOTS" : "MPH" );
		_rpmFill = AddPanel( AddPanel( speed, "bar" ), "fill" );
	}

	/// <summary>Adds a line to the facts. Returns the label of its value.</summary>
	Label AddFact( string fact, string value )
	{
		var line = AddPanel( _factsBox, "line" );
		AddLabel( line, "fact", fact );
		return AddLabel( line, "value", value );
	}

	static Panel AddPanel( Panel parent, string classes ) => new( parent, classes );

	static Label AddLabel( Panel parent, string classes, string text )
	{
		var label = new Label { Parent = parent, Text = text };
		label.AddClass( classes );
		return label;
	}
}
