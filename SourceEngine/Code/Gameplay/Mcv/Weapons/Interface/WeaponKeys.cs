using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>A line in the window with a weapon's keys.</summary>
/// <param name="Description">What the keys do.</param>
/// <param name="Actions">The input actions whose keys are pressed together.</param>
/// <param name="PressStyle">"Hold" or "Tap", or null for an ordinary press.</param>
readonly record struct WeaponKey( string Description, string[] Actions, string PressStyle = null );

/// <summary>
/// The window under a <see cref="WeaponCard"/> that lists what a weapon does besides plain attacks and aiming, with the keys that this
/// player has bound to it.
/// </summary>
static class WeaponKeys
{
	internal const string Style = """
		.keys { flex-direction: column; margin-top: 8px; padding: 12px 20px 14px 20px; font-family: Poppins; color: white; background-color: rgba( 0, 0, 0, 0.6 ); border-radius: 10px; }
		.special { flex-direction: row; align-items: center; margin-top: 3px; margin-bottom: 3px; }
		.combo { flex-direction: row; align-items: center; width: 145px; flex-shrink: 0; }
		.key { font-size: 13px; font-weight: 700; line-height: 18px; padding-left: 7px; padding-right: 7px; border-radius: 4px; background-color: rgba( 255, 255, 255, 0.2 ); }
		.with { font-size: 13px; opacity: 0.7; margin-left: 4px; margin-right: 4px; }
		.how { font-size: 13px; opacity: 0.7; margin-right: 5px; }
		.does { font-size: 15px; font-weight: 600; flex-grow: 1; flex-shrink: 1; line-height: 18px; }
		""";

	/// <summary>Empty for a weapon that only attacks.</summary>
	internal static IEnumerable<WeaponKey> GetKeys( Weapon weapon ) => weapon switch
	{
		Binoculars glasses => BinocularsKeys( glasses ),
		Firearm gun => gun.GetKeys(),
		GrenadeWeapon grenade => GrenadeKeys( grenade ),
		Melee blade => MeleeKeys( blade ),
		MineLayer =>
		[
			new( "Set up the stake, then the mine at the other end of its wire", ["attack1"] ),
			new( "Disarm a mine you look at", ["use"] )
		],
		GasMask => [new( "Put it on, or take it off", ["attack1"] )],
		SupplyItem supplies =>
		[
			new( DescribeGiving( supplies ), ["attack1"] ),
			new( supplies.Heals ? "Heal yourself" : "Refill your own guns", ["attack2"] )
		],
		_ => []
	};

	static string DescribeGiving( SupplyItem supplies )
	{
		if ( !supplies.IsBox ) return "Give morphine to whoever is in front of you";
		return supplies.Heals ? "Throw a medical box for others" : "Throw an ammunition box for others";
	}

	static IEnumerable<WeaponKey> BinocularsKeys( Binoculars glasses )
	{
		yield return new( "Look through them", ["attack2"], "Hold" );
		if ( glasses.CurrentStrike != Strike.Kinds.None )
			yield return new( "Call in the strike, while you look through them", ["attack1"] );
		if ( glasses.CanChangeStrike ) yield return new( "Change the kind of strike", ["reload"] );
	}

	static IEnumerable<WeaponKey> GrenadeKeys( GrenadeWeapon grenade )
	{
		if ( grenade.Payload == GrenadeWeapon.Payloads.Charge ) yield return new( "Stick it to a surface within reach", ["attack2"] );
		else
		{
			yield return new( "Toss it underarm, about half as far", ["attack2"] );
			yield return new( "Roll it along the ground", ["duck", "attack2"] );
		}
		if ( grenade.HasSmokeChoice ) yield return new( "Change the color of the smoke", ["reload"] );
	}

	static IEnumerable<WeaponKey> MeleeKeys( Melee blade )
	{
		if ( blade.IsFists )
		{
			yield return new( "Punch with the other hand", ["attack2"], "Tap" );
			yield return new( "Draw back, and let go to punch hard and knock a gun away", ["attack2"], "Hold" );
			yield break;
		}
		if ( WeaponCardSystem.FindScript( blade ) is { AlternateDamage: > 0 } )
			yield return blade.WindsUp ? new( "Wind up, and let go to swing hard", ["attack2"], "Hold" )
				: new( blade.Stabs ? "Stab, which is deadly from behind" : "Strike harder", ["attack2"] );
		if ( blade.CanThrow ) yield return new( "Throw it. Hold to draw back first", ["reload"] );
	}

	internal static void FillWindow( Panel window, IEnumerable<WeaponKey> keys )
	{
		window.DeleteChildren( true );
		foreach ( var key in keys )
		{
			var line = new Panel( window, "special" );
			var combo = new Panel( line, "combo" );
			if ( key.PressStyle is { } how ) WeaponCard.AddLabel( combo, "how", how );
			for ( var i = 0; i < key.Actions.Length; i++ )
			{
				if ( i > 0 ) WeaponCard.AddLabel( combo, "with", "+" );
				WeaponCard.AddLabel( combo, "key", LabelOf( key.Actions[i] ) );
			}
			WeaponCard.AddLabel( line, "does", key.Description );
		}
	}

	/// <summary>Changes whenever the lines or the player's key bindings do.</summary>
	internal static string GetSignature( IEnumerable<WeaponKey> keys ) =>
		string.Join( "|", keys.Select( key => $"{key.PressStyle} {string.Join( "+", key.Actions.Select( LabelOf ) )} {key.Description}" ) );

	/// <summary>The key bound to an action, in capitals, or null if there is none.</summary>
	internal static string KeyName( string action ) => Input.GetButtonOrigin( action )?.ToUpperInvariant();

	static string LabelOf( string action ) => KeyName( action ) ?? "NO KEY";
}
