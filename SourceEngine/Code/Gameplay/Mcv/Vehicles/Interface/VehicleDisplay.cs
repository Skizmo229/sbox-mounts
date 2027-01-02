using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// The panel in the corner of the screen of somebody aboard: speed, gear and engine speed, health, seats, and for a while after they first
/// get in, facts about the real vehicle.
/// </summary>
[Title( "Vehicle Display" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class VehicleDisplay : Component
{
	/// <summary>Seconds that the facts stay open when somebody first gets in.</summary>
	const float IntroductionTime = 12;

	/// <summary>The component of the Sandbox game that drives the vehicle.</summary>
	[Property] public Component Vehicle { get; set; }
	[Property] public VehicleCrew Crew { get; set; }
	[Property] public VehicleHealth Health { get; set; }
	[Property] public string VehicleName { get; set; }
	/// <summary>Facts about the real vehicle by their headings, in the order that they are shown.</summary>
	[Property] public Dictionary<string, string> Facts { get; set; } = [];
	/// <summary>Engine speed at which its bar is full.</summary>
	[Property] public float MaxRpm { get; set; }
	/// <summary>Engine speed above which the bar is red.</summary>
	[Property] public float RedlineRpm { get; set; }
	/// <summary>The hull, for a vehicle that swims. A boat shows knots, and has no gears.</summary>
	[Property] public VehicleHull Hull { get; set; }

	bool _wasIntroduced, _isFactsOpen;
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

		if ( !_wasIntroduced )
		{
			_wasIntroduced = _isFactsOpen = true;
			_factsClose = IntroductionTime;
		}
		else if ( StatsKey.IsPressed )
		{
			_isFactsOpen = !_isFactsOpen;
			_factsClose = float.PositiveInfinity;
		}
		else if ( _factsClose ) _isFactsOpen = false;

		if ( PlayerHud.IsHidden )
		{
			Hide();
			return;
		}
		if ( !_screen.IsValid() ) Show();
		UpdateSpeed();
		UpdateHealth();
		UpdateSeats();
		UpdateTrailer();
		_factsBox.SetClass( "closed", !_isFactsOpen );
	}

	protected override void OnDisabled() => Hide();

	void UpdateSpeed()
	{
		var isBoat = Hull.IsValid() && !Hull.IsAmphibious;
		var speed = Vehicle.Read<float>( "Speed" ) / (isBoat ? Units.InchesPerSecondPerKnot : Units.InchesPerSecondPerMph);
		_speedText.Text = $"{MathF.Abs( speed ):0}";
		_gearText.Text = GetGearText( isBoat, speed );
		var rpm = isBoat ? Hull.Rpm : Vehicle.Read<float>( "SoundRpm" );
		SetFill( _rpmFill, rpm / MaxRpm );
		_rpmFill.SetClass( "red", rpm > RedlineRpm );
	}

	/// <summary>The number of the gear, R or N. A boat only has F for ahead, R for astern and N.</summary>
	string GetGearText( bool isBoat, float speed )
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

	void UpdateHealth()
	{
		var (health, maxHealth) = (Health.Health, MathF.Max( Health.MaxHealth, 1 ));
		var amount = $"{MathF.Ceiling( health ):0} / {maxHealth:0}";
		_healthText.Text = _healthFact.Text = amount;
		SetFill( _healthFill, health / maxHealth );
		_healthBox.SetClass( "critical", health <= maxHealth * 0.2f );
		_healthBox.SetClass( "hurt", health <= maxHealth * 0.5f && health > maxHealth * 0.2f );
	}

	void UpdateSeats()
	{
		var mine = Crew.LocalSeat;
		foreach ( var (seat, i) in Crew.Seats.Take( _seatSquares.Length ).Select( ( seat, i ) => (seat, i) ) )
		{
			var rider = seat.GetOccupant();
			_seatSquares[i].SetClass( "mine", seat == mine );
			_seatSquares[i].SetClass( "player", seat != mine && rider.IsValid() );
			_seatSquares[i].SetClass( "soldier", !rider.IsValid() && seat.IsOccupied );
		}
		var inside = Crew.Inside.IndexOf( mine );
		_seatText.Text = GetSeatText( mine );
		_seatNumberText.Text = inside >= 0
			? $"Seat {inside + 1} of {Crew.Inside.Count}"
			: $"Seat {Crew.Seats.TakeWhile( seat => seat != mine ).Count() + 1} of {_seatSquares.Length}";
	}

	void UpdateTrailer()
	{
		var hint = Crew.TowingHint;
		_trailerBox.SetClass( "closed", hint is null );
		if ( hint is null ) return;
		_trailerText.Text = hint;
		_trailerKey.Text = VehicleCrew.HitchKeyLabel;
		_trailerKey.SetClass( "closed", !Crew.IsHitchKeyReady );
	}

	string GetSeatText( VehicleSeat seat )
	{
		if ( seat == Crew.Driver ) return "DRIVER";
		if ( seat.Turret.IsValid() ) return "GUNNER";
		return Crew.Inside.Contains( seat ) ? "INSIDE" : "PASSENGER";
	}

	static void SetFill( Panel bar, float fraction ) => bar.Style.Width = Length.Percent( fraction.Clamp( 0, 1 ) * 100 );
}
