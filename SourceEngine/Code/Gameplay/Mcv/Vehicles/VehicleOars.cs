using System;

namespace Source1.Mcv;

/// <summary>
/// Moves the oars of a boat that is rowed, from what the host says that the rower does, and has the water splash where the blades go in and
/// come out. Every player's machine does it. The rower's hands are on the oars, as the driver of another vehicle has them on its steering
/// wheel. Side 0 is the left oar, and side 1 the right one.
/// </summary>
[Title( "Vehicle Oars" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleOars : Component
{
	/// <summary>What drives the boat.</summary>
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>What makes the foam and the spray of the boat.</summary>
	[Property] public VehicleWake Wake { get; set; }
	/// <summary>Name of the mount that has the game's sounds.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>The left oar and the right one, each at the point where it turns.</summary>
	[Property] public List<GameObject> Oars { get; set; } = [];
	/// <summary>How each oar is turned in the middle of a stroke.</summary>
	[Property] public List<Rotation> Rest { get; set; } = [];
	/// <summary>The hand on each oar. The right hand rows the left one.</summary>
	[Property] public List<GameObject> Hands { get; set; } = [];
	/// <summary>How far each hand is from the point where its oar turns, in inches.</summary>
	[Property] public List<float> Inboard { get; set; } = [];
	/// <summary>How far the tip of a blade is from the point where its oar turns, in inches.</summary>
	[Property] public float Tip { get; set; }
	/// <summary>Degrees that the oars swing back and forth in a stroke.</summary>
	[Property] public float Sweep { get; set; } = 15;
	/// <summary>Degrees that the oars tip to lift the blades out of the water.</summary>
	[Property] public float Lift { get; set; } = 11;

	/// <summary>Sounds of the game for a blade that goes into the water, and for one that comes out.</summary>
	const string Dipping = "Player.Wade", Dripping = "Player.Swim";
	/// <summary>How quickly an oar gets to where the rower wants it, as the share of the way that it goes in a second.</summary>
	const float Easing = 3;

	/// <summary>How far through a stroke the oars are, from 0 to 1.</summary>
	float _stroke;
	/// <summary>How hard each oar is rowed and held still, with x as the left one.</summary>
	Vector2 _pull, _hold;
	/// <summary>Whether each blade is in the water.</summary>
	readonly bool[] _isIn = new bool[2];

	protected override void OnUpdate()
	{
		if ( !Hull.IsValid() || Oars.Count < 2 || Rest.Count < 2 || Time.Delta <= 0 ) return;
		// Each machine keeps time by itself, and catches up with the host.
		_stroke = (_stroke + Time.Delta * Hull.Rpm / 60) % 1;
		var behind = (Hull.Stroke - _stroke + 1.5f) % 1 - 0.5f;
		_stroke = (_stroke + behind * MathF.Min( 1, Time.Delta * 4 ) + 1) % 1;
		var ease = MathF.Min( 1, Time.Delta * Easing );
		_pull += (Hull.Oars - _pull) * ease;
		_hold += (Hull.Holding - _hold) * ease;

		for ( var side = 0; side < 2; side++ )
		{
			var (pull, hold) = side == 0 ? (_pull.x, _hold.x) : (_pull.y, _hold.y);
			// The blade is out of the water while nobody rows it, and in it, across, while it is held still.
			pull *= 1 - hold;
			var lift = MathX.Lerp( 1, Lifted( _stroke ), MathF.Min( 1, MathF.Abs( pull ) * 3 ) ) * (1 - hold);
			var swing = pull * Sweep * Swing( _stroke ) * (side == 0 ? 1 : -1);
			var oar = Oars[side];
			oar.LocalRotation = Rotation.FromYaw( swing ) * Rest[side] * Rotation.FromPitch( -Lift * lift );
			if ( side < Hands.Count && Hands[side].IsValid() )
				Hands[side].LocalPosition = oar.LocalTransform.PointToWorld( new Vector3( -Inboard[side], 0, 0 ) );
			Splash( side, oar, MathF.Max( MathF.Abs( pull ), hold ) );
		}
	}

	/// <summary>
	/// How far ahead the hands are in a stroke, from -1 to 1. They push the oars ahead while the blades are in the water.
	/// </summary>
	static float Swing( float stroke ) => stroke < VehicleHull.Catch
		? -MathF.Cos( MathF.PI * stroke / VehicleHull.Catch )
		: MathF.Cos( MathF.PI * (stroke - VehicleHull.Catch) / (1 - VehicleHull.Catch) );

	/// <summary>
	/// How far out of the water the blades are in a stroke, from 0 to 1. They come out quickly at the end of a stroke, and go in just
	/// before the next.
	/// </summary>
	static float Lifted( float stroke )
	{
		static float Ease( float share )
		{
			share = share.Clamp( 0, 1 );
			return share * share * (3 - 2 * share);
		}
		return Ease( (stroke - VehicleHull.Catch + 0.02f) / 0.08f ) * (1 - Ease( (stroke - 0.93f) / 0.07f ));
	}

	/// <summary>Has the water splash where a blade goes in or comes out, which is where the oar meets the surface.</summary>
	/// <param name="side">The oar's side.</param>
	/// <param name="oar">The oar.</param>
	/// <param name="pull">How hard the oar is moved, from 0 to 1.</param>
	void Splash( int side, GameObject oar, float pull )
	{
		if ( Wake?.Surface is not { } level ) return;
		var (thole, tip) = (oar.WorldPosition, oar.WorldTransform.PointToWorld( new Vector3( Tip, 0, 0 ) ));
		var isIn = tip.z < level - 2;
		if ( isIn == _isIn[side] ) return;
		_isIn[side] = isIn;
		if ( pull < 0.1f || thole.z <= tip.z ) return;
		var at = Vector3.Lerp( thole, tip, ((thole.z - level) / (thole.z - tip.z)).Clamp( 0, 1 ) ).WithZ( level );
		Wake.Dip( at, Vector3.Zero, isIn ? pull : pull * 0.4f );
		if ( !Application.IsDedicatedServer && Sounds.Sound( isIn ? Dipping : Dripping, MountName ) is { } sound )
			Sound.Play( sound, at );
	}
}
