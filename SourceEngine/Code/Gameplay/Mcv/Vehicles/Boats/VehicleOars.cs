using System;

namespace Source1.Mcv;

/// <summary>
/// Moves the oars of a rowboat and splashes with their blades, on every machine. The rower's hands follow the oars. Side 0 is the left oar,
/// and side 1 the right one.
/// </summary>
[Title( "Vehicle Oars" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleOars : Component
{
	const string BladeEntrySound = "Player.Wade";
	const string BladeExitSound = "Player.Swim";
	/// <summary>Rate at which effort and hold follow the rower's, per second.</summary>
	const float EaseRate = 3;

	/// <summary>The hull that is rowed.</summary>
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>Makes the splashes.</summary>
	[Property] public VehicleWake Wake { get; set; }
	/// <summary>Name of the mount that has the game's sounds.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>The left and the right oar, each at its pivot.</summary>
	[Property] public List<GameObject> Oars { get; set; } = [];
	/// <summary>Rotation of each oar in the middle of a stroke.</summary>
	[Property] public List<Rotation> RestRotations { get; set; } = [];
	/// <summary>The hand on each oar. The right hand is on the left one.</summary>
	[Property] public List<GameObject> Hands { get; set; } = [];
	/// <summary>Distance from each oar's pivot to the hand on it, in inches.</summary>
	[Property] public List<float> InboardLengths { get; set; } = [];
	/// <summary>Distance from an oar's pivot to the tip of its blade, in inches.</summary>
	[Property] public float TipDistance { get; set; }
	/// <summary>Degrees that the oars swing to either side in a stroke.</summary>
	[Property] public float Sweep { get; set; } = 15;
	/// <summary>Degrees that the oars tilt to lift the blades out of the water.</summary>
	[Property] public float Lift { get; set; } = 11;

	float _strokePhase;
	// Smoothed copies of the hull's OarEffort and OarHold.
	Vector2 _effort, _hold;
	readonly bool[] _isBladeInWater = new bool[2];

	protected override void OnUpdate()
	{
		if ( !Hull.IsValid() || Oars.Count < 2 || RestRotations.Count < 2 || Time.Delta <= 0 ) return;
		// Each machine keeps time by itself and drifts toward the host's phase.
		_strokePhase = (_strokePhase + Time.Delta * Hull.Rpm / 60) % 1;
		var phaseError = (Hull.StrokePhase - _strokePhase + 1.5f) % 1 - 0.5f;
		_strokePhase = (_strokePhase + phaseError * MathF.Min( 1, Time.Delta * 4 ) + 1) % 1;
		var ease = MathF.Min( 1, Time.Delta * EaseRate );
		_effort += (Hull.OarEffort - _effort) * ease;
		_hold += (Hull.OarHold - _hold) * ease;

		for ( var side = 0; side < 2; side++ )
		{
			var (effort, hold) = side == 0 ? (_effort.x, _hold.x) : (_effort.y, _hold.y);
			// An idle blade is out of the water. One that is held is in it, straight across.
			effort *= 1 - hold;
			var lift = MathX.Lerp( 1, ComputeLift( _strokePhase ), MathF.Min( 1, MathF.Abs( effort ) * 3 ) ) * (1 - hold);
			var swing = effort * Sweep * ComputeSwing( _strokePhase ) * (side == 0 ? 1 : -1);
			var oar = Oars[side];
			oar.LocalRotation = Rotation.FromYaw( swing ) * RestRotations[side] * Rotation.FromPitch( -Lift * lift );
			if ( side < Hands.Count && Hands[side].IsValid() )
				Hands[side].LocalPosition = oar.LocalTransform.PointToWorld( new Vector3( -InboardLengths[side], 0, 0 ) );
			Splash( side, oar, MathF.Max( MathF.Abs( effort ), hold ) );
		}
	}

	/// <summary>How far ahead the hands are, from -1 to 1. They push ahead during the drive.</summary>
	static float ComputeSwing( float phase ) => phase < VehicleHull.DriveFraction
		? -MathF.Cos( MathF.PI * phase / VehicleHull.DriveFraction )
		: MathF.Cos( MathF.PI * (phase - VehicleHull.DriveFraction) / (1 - VehicleHull.DriveFraction) );

	/// <summary>How far the blades are out of the water, from 0 to 1. They come out fast, and go in just before the next stroke.</summary>
	static float ComputeLift( float phase )
	{
		static float Ease( float share )
		{
			share = share.Clamp( 0, 1 );
			return share * share * (3 - 2 * share);
		}
		return Ease( (phase - VehicleHull.DriveFraction + 0.02f) / 0.08f ) * (1 - Ease( (phase - 0.93f) / 0.07f ));
	}

	/// <summary>Splashes where the oar crosses the surface when its blade enters or leaves the water.</summary>
	/// <param name="effort">How hard the oar is moved, from 0 to 1.</param>
	void Splash( int side, GameObject oar, float effort )
	{
		if ( Wake?.WaterLevel is not { } level ) return;
		var (thole, tip) = (oar.WorldPosition, oar.WorldTransform.PointToWorld( new Vector3( TipDistance, 0, 0 ) ));
		var isInWater = tip.z < level - 2;
		if ( isInWater == _isBladeInWater[side] ) return;
		_isBladeInWater[side] = isInWater;
		if ( effort < 0.1f || thole.z <= tip.z ) return;
		var at = Vector3.Lerp( thole, tip, ((thole.z - level) / (thole.z - tip.z)).Clamp( 0, 1 ) ).WithZ( level );
		Wake.Splash( at, Vector3.Zero, isInWater ? effort : effort * 0.4f );
		if ( !Application.IsDedicatedServer && Sounds.Sound( isInWater ? BladeEntrySound : BladeExitSound, MountName ) is { } sound )
			Sound.Play( sound, at );
	}
}
