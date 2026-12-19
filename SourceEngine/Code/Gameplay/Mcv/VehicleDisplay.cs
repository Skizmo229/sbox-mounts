using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// What whoever is aboard sees of the vehicle, in the corner of their own screen: how fast it goes, how much it can still take, and for a while
/// after they first get in, what the real one was like.
/// </summary>
[Title( "Vehicle Display" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleDisplay : Component
{
	/// <summary>The part of the Sandbox game that drives.</summary>
	[Property] public Component Vehicle { get; set; }
	[Property] public VehicleCrew Crew { get; set; }
	[Property] public VehicleHealth Health { get; set; }
	[Property] public string Name { get; set; }
	/// <summary>What there is to know about the real one, in the order that it is shown in.</summary>
	[Property] public Dictionary<string, string> Facts { get; set; } = [];
	[Property] public float MaxRpm { get; set; }
	/// <summary>The bar for the engine's speed is red above this.</summary>
	[Property] public float RedLine { get; set; }

	/// <summary>Does nothing else in a seat.</summary>
	const string FactsAction = "Duck";
	/// <summary>In seconds.</summary>
	const float Introduction = 12;
	/// <summary>Inches per second in a mile per hour.</summary>
	const float Mph = 17.6f;

	const string Style = """
		.vehicle { position: absolute; right: 38px; bottom: 38px; flex-direction: column; align-items: flex-end; font-family: Poppins; color: white; }
		.box { flex-direction: column; width: 270px; margin-top: 10px; padding: 12px 20px 16px 20px; background-color: rgba( 0, 0, 0, 0.6 ); border-radius: 10px; }
		.line { flex-direction: row; align-items: center; justify-content: space-between; }
		.bar { height: 10px; margin-top: 6px; background-color: rgba( 255, 255, 255, 0.15 ); border-radius: 5px; }
		.fill { height: 100%; background-color: white; border-radius: 5px; }
		.fill.red { background-color: #ff4a3d; }
		.heading { font-size: 15px; font-weight: 800; letter-spacing: 2px; }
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
		.foot { flex-direction: row; align-items: center; margin-top: 10px; font-size: 13px; }
		.key { padding: 2px 8px; margin-right: 8px; font-weight: 700; border-radius: 4px; background-color: rgba( 255, 255, 255, 0.2 ); }
		""";

	GameObject _screen;
	Panel _facts, _health, _healthFill, _revs;
	Label _speed, _gear, _amount, _condition;
	bool _met, _isFactsOpen;
	TimeUntil _factsClose;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( Crew?.IsLocalPlayerAboard != true )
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
		_facts.SetClass( "closed", !_isFactsOpen );
	}

	protected override void OnDisabled() => Hide();

	void ShowSpeed()
	{
		var speed = Read<float>( "Speed" ) / Mph;
		_speed.Text = $"{MathF.Abs( speed ):0}";
		var isPulling = Read<bool>( "ThrottleDown" );
		_gear.Text = Read<bool>( "Reversing" ) || speed < -1 ? "R" : speed < 1 && !isPulling ? "N" : $"{Read<int>( "Gear" ) + 1}";
		var rpm = Read<float>( "SoundRpm" );
		Fill( _revs, rpm / MaxRpm );
		_revs.SetClass( "red", rpm > RedLine );
	}

	void ShowHealth()
	{
		var (health, most) = (Health.Health, MathF.Max( Health.MaxHealth, 1 ));
		var amount = $"{MathF.Ceiling( health ):0} / {most:0}";
		_amount.Text = _condition.Text = amount;
		Fill( _healthFill, health / most );
		_health.SetClass( "critical", health <= most * 0.2f );
		_health.SetClass( "hurt", health <= most * 0.5f && health > most * 0.2f );
	}

	static void Fill( Panel bar, float share ) => bar.Style.Width = Length.Percent( share.Clamp( 0, 1 ) * 100 );

	T Read<T>( string name ) => Vehicle.IsValid() && Game.TypeLibrary.GetPropertyValue( Vehicle, name ) is T value ? value : default;

	/// <summary>Anything in the Sandbox game can hide its own health display, the camera that takes pictures for one. This goes with it.</summary>
	static bool IsHudHidden => Game.TypeLibrary.GetType( "Hud" )?.Methods.FirstOrDefault( method => method.Name == "IsVisible" ) is { IsStatic: true, Parameters: [{ ParameterType.IsEnum: true } element] } isVisible
		&& Enum.TryParse( element.ParameterType, "Vitals", out var vitals ) && !isVisible.InvokeWithReturn<bool>( null, [vitals] );

	void Hide()
	{
		_screen?.Destroy();
		_screen = null;
	}

	void Show()
	{
		_screen = new GameObject( Scene, true, "MCV vehicle display" ) { NetworkMode = NetworkMode.Never };
		_screen.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = _screen.AddComponent<ScreenPanel>();
		// Below the game's own menus.
		screen.ZIndex = 10;
		var overlay = screen.AddOverlay();
		overlay.StyleSheet.Parse( Style );
		var column = Add( overlay, "vehicle" );

		_facts = Add( column, "box facts" );
		Write( _facts, "name", Name );
		Write( _facts, "about", "What the real one could do" );
		foreach ( var (fact, value) in Facts ) AddFact( fact, value );
		_condition = AddFact( "Health", "" );
		var foot = Add( _facts, "foot" );
		Write( foot, "key", Input.GetButtonOrigin( FactsAction ) ?? FactsAction );
		Write( foot, "", "closes and opens this" );

		_health = Add( column, "box health" );
		var line = Add( _health, "line" );
		Write( line, "heading", "HEALTH" );
		_amount = Write( line, "amount", "" );
		_healthFill = Add( Add( _health, "bar" ), "fill" );

		var speed = Add( column, "box" );
		line = Add( speed, "line" );
		_gear = Write( line, "gear", "" );
		_speed = Write( line, "speed", "" );
		Write( line, "unit", "MPH" );
		_revs = Add( Add( speed, "bar" ), "fill" );
	}

	Label AddFact( string fact, string value )
	{
		var line = Add( _facts, "line" );
		Write( line, "fact", fact );
		return Write( line, "value", value );
	}

	static Panel Add( Panel parent, string classes ) => new( parent, classes );

	static Label Write( Panel parent, string classes, string text )
	{
		var label = new Label { Parent = parent, Text = text };
		label.AddClass( classes );
		return label;
	}
}
