using System;

namespace Source1.Mcv;

/// <summary>Lets the driver hitch and unhitch a trailer without getting out, and tells them when they can.</summary>
public sealed partial class VehicleCrew
{
	const float TrailerCheckInterval = 0.25f;
	/// <summary>The driver reads how far a trailer is from the hitch when it is nearer than this, in inches.</summary>
	const float TrailerHintRange = 600;

	/// <summary>The key that hitches and unhitches a trailer from the driver's seat.</summary>
	[Title( "Key To Hitch A Trailer" ), Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_hitch_key", ConVarFlags.Saved,
		Help = "The key that hitches a trailer or towed gun to Military Conflict: Vietnam's vehicles, and lets go of it, while you drive." )]
	public static string HitchKey { get; set; } = "H";

	/// <summary>The key as the player reads it.</summary>
	internal static string HitchKeyLabel => HitchKey?.ToUpperInvariant() ?? "";

	/// <summary>What the local driver can do about a trailer now, or null if there is none nearby.</summary>
	internal string TowingHint { get; private set; }
	/// <summary>Whether the key does that now. Otherwise, the vehicle has to get nearer first.</summary>
	internal bool IsHitchKeyReady { get; private set; }

	/// <summary>The trailer that the local driver could hitch now.</summary>
	VehicleTrailer _trailerInReach;
	RealTimeUntil _nextTrailerCheck;

	/// <param name="seat">The seat of this machine's player, or null.</param>
	void UpdateTowing( VehicleSeat seat )
	{
		if ( !CanTow || !seat.IsValid() || seat != Driver )
		{
			_trailerInReach = null;
			TowingHint = null;
			return;
		}
		if ( _nextTrailerCheck )
		{
			_nextTrailerCheck = TrailerCheckInterval;
			FindTrailer();
		}
		if ( string.IsNullOrEmpty( HitchKey ) || !Input.Keyboard.Pressed( HitchKey ) ) return;
		_nextTrailerCheck = 0;
		var trailer = VehicleTrailer.FindTowedBy( this ) ?? VehicleTrailer.FindNear( this );
		if ( trailer.IsValid() ) trailer.ToggleHitchFromSeat( seat.GetOccupant(), this );
		else Hint.Show( Scene, "Back up to the drawbar of a trailer or towed gun to hitch it" );
	}

	/// <summary>Looks for the trailer that the driver tows, can hitch, or could back up to.</summary>
	void FindTrailer()
	{
		if ( VehicleTrailer.FindTowedBy( this ) is { } towed )
		{
			_trailerInReach = null;
			(TowingHint, IsHitchKeyReady) = ($"lets go of the {towed.Title}", true);
			return;
		}
		var inReach = VehicleTrailer.FindNear( this );
		if ( inReach.IsValid() && inReach != _trailerInReach ) Hint.Show( Scene, $"Press {HitchKeyLabel} to hitch the {inReach.Title}" );
		_trailerInReach = inReach;
		IsHitchKeyReady = inReach.IsValid();
		if ( IsHitchKeyReady ) TowingHint = $"hitches the {inReach.Title}";
		else if ( VehicleTrailer.FindNearest( this, TrailerHintRange ) is { } near )
			TowingHint = $"Back up to hitch the {near.Trailer.Title}, {MathF.Ceiling( near.Distance / 12 ):0} ft to go";
		else TowingHint = null;
	}
}
