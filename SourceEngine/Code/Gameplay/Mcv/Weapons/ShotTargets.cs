using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// Three targets on a gun's card, with the holes of ten shots at the middle of each. The shots are fired standing still, and each is aimed
/// anew. So the holes are as far apart as the gun alone puts them.
/// </summary>
static class ShotTargets
{
	/// <summary>How many shots are fired at each target, and how far away the targets are, in yards.</summary>
	const int Shots = 10;
	static readonly int[] Yards = [10, 30, 60];
	/// <summary>
	/// How wide each target is, in feet. It has a ring for every foot of that. A unit in the game is an inch.
	/// </summary>
	const int Feet = 4;
	/// <summary>
	/// The seed for the random shots. Every gun has the same ones, so that the cards differ only by the guns. With this seed, as many shots
	/// hit as on average over a great many of them.
	/// </summary>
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

	/// <summary>Adds the targets to a gun's card.</summary>
	internal static void Add( Panel card, ScriptWeapon gun )
	{
		// The shots are aimed, as every gun has sights, and in the fire mode that the gun comes in.
		var cone = gun.Cone( gun.Modes.FirstOrDefault( FireModes.Semi ), 1, false );
		var bullets = gun.Bullets ?? 1;
		var pellets = bullets > 1 ? $" of {bullets} pellets" : "";
		Write( card, "how", $"{Shots} aimed shots{pellets}, standing, at {Feet} ft targets" );

		var ranges = new Panel( card, "ranges" );
		foreach ( var yards in Yards )
		{
			var range = new Panel( ranges, "range" );
			var target = new Panel( range, "target" );
			AddRings( target );
			var hits = AddHoles( target, yards, cone, Shots * bullets );
			Write( range, "distance", $"{yards} yards" );
			Write( range, "hits", $"{hits} of {Shots * bullets} hit" );
		}
	}

	static void AddRings( Panel target )
	{
		for ( var ring = Feet; ring > 0; ring-- )
		{
			var style = new Panel( target, "ring" ).Style;
			style.Width = style.Height = Length.Percent( 100f * ring / Feet );
			style.Left = style.Top = Length.Percent( 50 - 50f * ring / Feet );
		}
	}

	/// <summary>Fires at a target and draws the holes. Returns how many bullets hit it.</summary>
	/// <param name="target">The panel of the target.</param>
	/// <param name="yards">How far away it is.</param>
	/// <param name="cone">The full angle of the gun's cone, in degrees.</param>
	/// <param name="bullets">How many bullets are fired.</param>
	static int AddHoles( Panel target, int yards, float cone, int bullets )
	{
		var random = new Random( Seed + yards );
		var hits = 0;
		for ( var bullet = 0; bullet < bullets; bullet++ )
		{
			var way = Vector3.Forward.WithAimCone( cone, cone, random );
			// Where the bullet goes through the target, with the middle at 0 and the edge at 1.
			var hole = new Vector2( way.y, way.z ) / way.x * (yards * 36 / (Feet * 6f));
			if ( hole.Length > 1 ) continue;
			hits++;
			var style = new Panel( target, "hole" ).Style;
			style.Left = Length.Percent( 50 - 50 * hole.x );
			style.Top = Length.Percent( 50 - 50 * hole.y );
		}
		return hits;
	}

	static void Write( Panel parent, string classes, string text ) => new Label { Parent = parent, Text = text }.AddClass( classes );
}
