using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// Three targets on a gun's card, with the holes of ten shots at the middle of each. Whoever fired them stood still and took aim afresh for every
/// one, so they are as far apart as the gun alone puts them.
/// </summary>
static class ShotTargets
{
	const int Shots = 10;
	static readonly int[] Yards = [10, 30, 60];
	/// <summary>Across each target, in feet, with a ring for every one of them. A unit is an inch.</summary>
	const int Feet = 4;
	/// <summary>The same shots for every gun, so that only the guns differ from card to card. These hit as often as the average of a great many do.</summary>
	const int Seed = 26170;

	internal const string Style = """
		.how { font-size: 13px; opacity: 0.6; margin-top: 12px; margin-bottom: 6px; }
		.ranges { flex-direction: row; justify-content: space-between; }
		.range { flex-direction: column; align-items: center; }
		.target { position: relative; width: 108px; height: 108px; margin-bottom: 4px; }
		.ring { position: absolute; border: 1px solid rgba( 255, 255, 255, 0.28 ); border-radius: 54px; background-color: rgba( 255, 255, 255, 0.05 ); }
		.hole { position: absolute; width: 5px; height: 5px; margin-left: -2.5px; margin-top: -2.5px; border-radius: 2.5px; background-color: #ffc94d; }
		.distance { font-size: 15px; font-weight: 600; line-height: 18px; }
		.hits { font-size: 13px; opacity: 0.7; line-height: 16px; }
		""";

	internal static void Add( Panel card, ScriptWeapon gun )
	{
		// Down its sights, which every gun has, and in the fire mode that it comes in.
		var cone = gun.Cone( gun.Modes.FirstOrDefault( FireModes.Semi ), 1, false );
		var bullets = gun.Bullets ?? 1;
		Write( card, "how", $"{Shots} aimed shots{(bullets > 1 ? $" of {bullets} pellets" : "")}, standing, at {Feet} ft targets" );

		var ranges = new Panel( card, "ranges" );
		foreach ( var yards in Yards )
		{
			var range = new Panel( ranges, "range" );
			var target = new Panel( range, "target" );
			for ( var ring = Feet; ring > 0; ring-- )
			{
				var style = new Panel( target, "ring" ).Style;
				style.Width = style.Height = Length.Percent( 100f * ring / Feet );
				style.Left = style.Top = Length.Percent( 50 - 50f * ring / Feet );
			}

			var random = new Random( Seed + yards );
			var hits = 0;
			for ( var bullet = 0; bullet < Shots * bullets; bullet++ )
			{
				var way = Vector3.Forward.WithAimCone( cone, cone, random );
				// Where it goes through the target, from its middle to its edge.
				var hole = new Vector2( way.y, way.z ) / way.x * (yards * 36 / (Feet * 6f));
				if ( hole.Length > 1 ) continue;
				hits++;
				var style = new Panel( target, "hole" ).Style;
				style.Left = Length.Percent( 50 - 50 * hole.x );
				style.Top = Length.Percent( 50 - 50 * hole.y );
			}
			Write( range, "distance", $"{yards} yards" );
			Write( range, "hits", $"{hits} of {Shots * bullets} hit" );
		}
	}

	static void Write( Panel parent, string classes, string text ) => new Label { Parent = parent, Text = text }.AddClass( classes );
}
