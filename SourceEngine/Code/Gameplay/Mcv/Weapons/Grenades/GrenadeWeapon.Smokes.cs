using System;

namespace Source1.Mcv;

/// <summary>The smokes that a player can cycle through with reload, by the skins and colors in the game's scripts.</summary>
public sealed partial class GrenadeWeapon : ISkinChoice
{
	/// <summary>
	/// The scripts whose smokes the player can cycle through with reload, for a smoke whose colors are spread over several scripts. Null if
	/// its own script has them all.
	/// </summary>
	[Property] public string[] SmokeScripts { get; set; }
	/// <summary>Index of the chosen smoke, or -1 for the one in the weapon's own script.</summary>
	[Sync] public int SmokeChoice { get; set; } = -1;

	/// <summary>A smoke to choose: the skin of the model and the color that goes with it.</summary>
	readonly record struct Smoke( int Skin, Color Color );

	List<Smoke> _smokes;

	/// <summary>Sorted by skin. Kept once all of the scripts could be read.</summary>
	List<Smoke> Smokes
	{
		get
		{
			if ( _smokes is not null ) return _smokes;
			var found = new SortedDictionary<int, Color>();
			var isComplete = true;
			foreach ( var name in SmokeScripts ?? [null] )
			{
				var script = name is null ? Script : ContentMount?.FindWeaponScript( null, null, null, name ) as WeaponScriptData;
				if ( script is null )
				{
					isComplete = false;
					continue;
				}
				CollectSmokes( script, found );
			}
			var smokes = found.Select( smoke => new Smoke( smoke.Key, smoke.Value ) ).ToList();
			if ( isComplete ) _smokes = smokes;
			return smokes;
		}
	}

	/// <summary>Adds the colors of a script by their skins.</summary>
	static void CollectSmokes( WeaponScriptData script, SortedDictionary<int, Color> found )
	{
		var colors = script.SmokeColors;
		// Without a color, the smoke is gray. The M18 has a gray one too, but its script only says so in the block for another game mode.
		if ( colors.Count == 0 ) found.TryAdd( script.Skin, SmokeGrenade.DefaultSmokeColor );
		// A single color belongs to the script's own skin. A list has one color for each skin, in order.
		for ( var i = 0; i < colors.Count; i++ ) found[colors.Count == 1 ? script.Skin : i] = colors[i];
	}

	/// <summary>The smoke that belongs to the script's own skin.</summary>
	static Color DefaultColorOf( WeaponScriptData script ) => script.SmokeColors.Count == 0 ? SmokeGrenade.DefaultSmokeColor
		: script.SmokeColors[Math.Min( script.Skin, script.SmokeColors.Count - 1 )];

	int SmokeIndex => SmokeChoice >= 0 ? SmokeChoice % Smokes.Count
		: Math.Max( Smokes.FindIndex( smoke => smoke.Skin == Script?.Skin ), 0 );
	internal bool HasSmokeChoice => Smokes.Count > 1;
	/// <summary>Null if there is no choice.</summary>
	Smoke? ChosenSmoke => Smokes.Count > 1 ? Smokes[SmokeIndex] : null;

	int ISkinChoice.ChosenSkin => ChosenSmoke?.Skin ?? Script?.Skin ?? 0;

	void CycleSmoke()
	{
		if ( !IsLocalPlayer || Smokes.Count < 2 || IsDeploying || NextPrimaryFire > 0 || !CanPrimaryAttack()
			|| Input.Down( "attack1" ) || Input.Down( "attack2" ) ) return;
		SmokeChoice = (SmokeIndex + 1) % Smokes.Count;
		var names = Script?.SkinNames;
		var (skin, color) = Smokes[SmokeChoice];
		var isNamed = names is not null && skin < names.Length;
		Hint.Show( Scene, isNamed ? $"{names[skin]} smoke" : "Another smoke", HintColor( color ) );
	}

	/// <summary>
	/// Smokes are named in their own color, except that the gray smoke (211) and the white one (224) are too alike to tell apart. Gray gets
	/// a darker gray, and white gets pure white.
	/// </summary>
	static Color HintColor( Color smoke )
	{
		var saturation = MathF.Max( smoke.r, MathF.Max( smoke.g, smoke.b ) ) - MathF.Min( smoke.r, MathF.Min( smoke.g, smoke.b ) );
		if ( saturation > 0.05f || smoke.r < 0.35f ) return smoke;
		return smoke.r >= 0.86f ? Color.White : new Color( 0.6f, 0.6f, 0.6f );
	}
}
