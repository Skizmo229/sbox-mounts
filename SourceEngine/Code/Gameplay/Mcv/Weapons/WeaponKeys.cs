using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// One line in the window with a weapon's keys: what it does, the actions whose keys are pressed together for it, and how they are pressed,
/// such as "Hold". How is null for keys that are just pressed.
/// </summary>
readonly record struct WeaponKey( string Does, string[] Actions, string How = null );

/// <summary>
/// The window under a weapon's card with the keys for what the weapon does besides plain attacks and aiming. It shows the keys that this
/// player has set for the actions.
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

	/// <summary>The lines for a weapon. There are none for a weapon that only attacks.</summary>
	internal static IEnumerable<WeaponKey> Of( Weapon weapon ) => weapon switch
	{
		Binoculars glasses => Binoculars( glasses ),
		Firearm gun => gun.Keys(),
		GrenadeWeapon grenade => Grenade( grenade ),
		Melee blade => Blade( blade ),
		MineLayer =>
		[
			new( "Set up the stake, then the mine at the other end of its wire", ["attack1"] ),
			new( "Disarm a mine you look at", ["use"] )
		],
		GasMask => [new( "Put it on, or take it off", ["attack1"] )],
		Supplies supplies =>
		[
			new( Giving( supplies ), ["attack1"] ),
			new( supplies.Heals ? "Heal yourself" : "Refill your own guns", ["attack2"] )
		],
		_ => []
	};

	/// <summary>What attack1 does with a medical or ammunition box, or with morphine.</summary>
	static string Giving( Supplies supplies )
	{
		if ( !supplies.Drops ) return "Give morphine to whoever is in front of you";
		return supplies.Heals ? "Throw a medical box for others" : "Throw an ammunition box for others";
	}

	static IEnumerable<WeaponKey> Binoculars( Binoculars glasses )
	{
		yield return new( "Look through them", ["attack2"], "Hold" );
		if ( glasses.Chosen != Strike.Kinds.None ) yield return new( "Call in the strike, while you look through them", ["attack1"] );
		if ( glasses.ChangesStrike ) yield return new( "Change the kind of strike", ["reload"] );
	}

	static IEnumerable<WeaponKey> Grenade( GrenadeWeapon grenade )
	{
		if ( grenade.Payload == GrenadeWeapon.Payloads.Charge ) yield return new( "Stick it to a surface within reach", ["attack2"] );
		else
		{
			yield return new( "Toss it underarm, about half as far", ["attack2"] );
			yield return new( "Roll it along the ground", ["duck", "attack2"] );
		}
		if ( grenade.HasSmokes ) yield return new( "Change the color of the smoke", ["reload"] );
	}

	static IEnumerable<WeaponKey> Blade( Melee blade )
	{
		if ( blade.IsFists )
		{
			yield return new( "Punch with the other hand", ["attack2"], "Tap" );
			yield return new( "Draw back, and let go to punch hard and knock a gun away", ["attack2"], "Hold" );
			yield break;
		}
		if ( WeaponCards.Script( blade ) is { AlternateDamage: > 0 } )
			yield return blade.WindsUp ? new( "Wind up, and let go to swing hard", ["attack2"], "Hold" )
				: new( blade.Stabs ? "Stab, which is deadly from behind" : "Strike harder", ["attack2"] );
		if ( blade.CanThrow ) yield return new( "Throw it. Hold to draw back first", ["reload"] );
	}

	/// <summary>Fills the window with one line for each key.</summary>
	internal static void Write( Panel window, IEnumerable<WeaponKey> keys )
	{
		window.DeleteChildren( true );
		foreach ( var key in keys )
		{
			var line = new Panel( window, "special" );
			var combo = new Panel( line, "combo" );
			if ( key.How is { } how ) Add( combo, "how", how );
			for ( var i = 0; i < key.Actions.Length; i++ )
			{
				if ( i > 0 ) Add( combo, "with", "+" );
				Add( combo, "key", Label( key.Actions[i] ) );
			}
			Add( line, "does", key.Does );
		}
	}

	/// <summary>A text that changes when the lines or the player's keys do, to tell when the window has to be written again.</summary>
	internal static string Signature( IEnumerable<WeaponKey> keys ) =>
		string.Join( "|", keys.Select( key => $"{key.How} {string.Join( "+", key.Actions.Select( Label ) )} {key.Does}" ) );

	/// <summary>The key that this player has set for an action, in capitals as on a keyboard, or null if they have set none.</summary>
	internal static string KeyName( string action ) => Input.GetButtonOrigin( action )?.ToUpperInvariant();

	static string Label( string action ) => KeyName( action ) ?? "NO KEY";

	static void Add( Panel parent, string classes, string text ) => new Label { Parent = parent, Text = text }.AddClass( classes );
}
