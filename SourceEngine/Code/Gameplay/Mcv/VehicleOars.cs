using System;

namespace Source1.Mcv;

/// <summary>
/// Moves the oars of a boat that is rowed, from what the host says that the rower does, and has the water splash where the blades go in and come out.
/// Everybody's own machine does it. Whoever rows has their hands on them, as the driver of another vehicle has them on its wheel.
/// </summary>
[Title( "Vehicle Oars" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleOars : Component
{
	[Property] public VehicleHull Hull { get; set; }
	[Property] public VehicleWake Wake { get; set; }
	[Property] public string MountName { get; set; }
	/// <summary>The left one and the right one, each where it turns, and which way it lies in the middle of a stroke.</summary>
	[Property] public List<GameObject> Oars { get; set; } = [];
	[Property] public List<Rotation> Rest { get; set; } = [];
	/// <summary>The hand on each, and how far along it from where it turns that is. The right hand rows the left one.</summary>
	[Property] public List<GameObject> Hands { get; set; } = [];
	[Property] public List<float> Inboard { get; set; } = [];
	/// <summary>How far from where it turns the tip of a blade is, in inches.</summary>
	[Property] public float Tip { get; set; }
	/// <summary>How far they swing back and forth in a stroke, and tip to lift the blades out, in degrees.</summary>
	[Property] public float Sweep { get; set; } = 15;
	[Property] public float Lift { get; set; } = 11;

	const string Dipping = "Player.Wade", Dripping = "Player.Swim";
	/// <summary>How quickly, a second, an oar comes to be rowed as hard as it is, and the blades to be held.</summary>
	const float Easing = 3;

	float _stroke;
	Vector2 _pull, _hold;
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
			// Out of the water while they don't row it, and in it, across, while they hold it.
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

	/// <summary>How far ahead the hands are in a stroke, from -1 to 1. They push them ahead while the blades are in the water.</summary>
	static float Swing( float stroke ) => stroke < VehicleHull.Catch
		? -MathF.Cos( MathF.PI * stroke / VehicleHull.Catch )
		: MathF.Cos( MathF.PI * (stroke - VehicleHull.Catch) / (1 - VehicleHull.Catch) );

	/// <summary>How far out of the water the blades are, from 0 to 1. They come out quickly at the end of a stroke, and go in just before the next.</summary>
	static float Lifted( float stroke )
	{
		static float Ease( float share )
		{
			share = share.Clamp( 0, 1 );
			return share * share * (3 - 2 * share);
		}
		return Ease( (stroke - VehicleHull.Catch + 0.02f) / 0.08f ) * (1 - Ease( (stroke - 0.93f) / 0.07f ));
	}

	/// <summary>Water where the blade goes in or out, which is where the oar meets the surface.</summary>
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
		if ( !Application.IsDedicatedServer && Sounds.Sound( isIn ? Dipping : Dripping, MountName ) is { } sound ) Sound.Play( sound, at );
	}
}
