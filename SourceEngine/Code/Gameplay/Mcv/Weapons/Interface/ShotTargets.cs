using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// Shows a gun's accuracy on its card: three targets with the holes of ten shots each. The shots are aimed one by one while standing still,
/// so only the gun's own spread separates them.
/// </summary>
static class ShotTargets
{
	const int ShotsPerTarget = 10;
	static readonly int[] TargetDistancesYards = [10, 30, 60];
	/// <summary>A target has one ring per foot.</summary>
	const int TargetWidthFeet = 4;
	/// <summary>The same for all guns, so that only they differ. With this seed, as many shots hit as on average.</summary>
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

	internal static void AddTo( Panel card, WeaponScriptData gun )
	{
		// Aimed, and in the fire mode that the gun starts in.
		var cone = gun.GetSpread( gun.Modes.FirstOrDefault( FireModes.Semi ), 1, false );
		var bullets = gun.Bullets ?? 1;
		var pellets = bullets > 1 ? $" of {bullets} pellets" : "";
		WeaponCard.AddLabel( card, "how", $"{ShotsPerTarget} aimed shots{pellets}, standing, at {TargetWidthFeet} ft targets" );

		var ranges = new Panel( card, "ranges" );
		foreach ( var yards in TargetDistancesYards )
		{
			var range = new Panel( ranges, "range" );
			var target = new Panel( range, "target" );
			AddRings( target );
			var hits = AddHoles( target, yards, cone, ShotsPerTarget * bullets );
			WeaponCard.AddLabel( range, "distance", $"{yards} yards" );
			WeaponCard.AddLabel( range, "hits", $"{hits} of {ShotsPerTarget * bullets} hit" );
		}
	}

	static void AddRings( Panel target )
	{
		for ( var ring = TargetWidthFeet; ring > 0; ring-- )
		{
			var style = new Panel( target, "ring" ).Style;
			style.Width = style.Height = Length.Percent( 100f * ring / TargetWidthFeet );
			style.Left = style.Top = Length.Percent( 50 - 50f * ring / TargetWidthFeet );
		}
	}

	/// <summary>Fires at a target and draws the holes.</summary>
	/// <param name="coneDegrees">The full angle of the gun's cone.</param>
	/// <returns>How many bullets hit the target.</returns>
	static int AddHoles( Panel target, int yards, float coneDegrees, int bullets )
	{
		var random = new Random( Seed + yards );
		var hits = 0;
		for ( var bullet = 0; bullet < bullets; bullet++ )
		{
			var direction = Vector3.Forward.WithAimCone( coneDegrees, coneDegrees, random );
			// Where the bullet passes through the target: 0 is the middle, 1 the edge. There are 36 inches in a yard and 6 in half a foot.
			var hole = new Vector2( direction.y, direction.z ) / direction.x * (yards * 36 / (TargetWidthFeet * 6f));
			if ( hole.Length > 1 ) continue;
			hits++;
			var style = new Panel( target, "hole" ).Style;
			style.Left = Length.Percent( 50 - 50 * hole.x );
			style.Top = Length.Percent( 50 - 50 * hole.y );
		}
		return hits;
	}
}
