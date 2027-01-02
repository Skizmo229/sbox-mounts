using System;

namespace Source1.Mcv;

/// <summary>
/// Fits the player who rides a bike or a cyclo to it, on every machine. The Sandbox game's vehicle seats them as in a car. The game's bikes
/// are bigger than real ones, so their arms would be too short for the bars, and the pedals would be under their heels.
/// </summary>
/// <remarks>
/// The rider leans forward and turns their shoulders as far as their hands need to reach the bars. The balls of their feet stay on the
/// pedals, and they point their toes down where a leg is too short. Their head stays up. All positions are in the world.
/// </remarks>
internal sealed class BikeRider
{
	/// <summary>Share of an arm's or leg's length that it is stretched to at most.</summary>
	const float FullStretch = 0.985f;
	/// <summary>In degrees.</summary>
	const float MaxTilt = 62;
	/// <summary>How far the shoulders turn with the bars, as a share of the bars' angle.</summary>
	const float TwistFraction = 0.5f;
	/// <summary>In degrees.</summary>
	const float MaxTwist = 26;
	/// <summary>How far the toes point down at most, in degrees. Beyond this, the leg would get shorter again.</summary>
	const float MaxToePitch = 52;
	/// <summary>Thickness of a shoe under the ball of the foot, in inches.</summary>
	const float SoleThickness = 1;
	/// <summary>Rate at which the rider leans to where they need to be, per second.</summary>
	const float LeanRate = 10;

	/// <summary>An arm or a leg, by the names of its bones in the Sandbox game's bodies.</summary>
	readonly record struct Limb( string Start, string Middle, string End, string Target );

	static readonly Limb[] Arms =
	[
		new( "arm_upper_L", "arm_lower_L", "hand_L", "ik.hand_left" ), new( "arm_upper_R", "arm_lower_R", "hand_R", "ik.hand_right" )
	];
	static readonly Limb[] Legs =
	[
		new( "leg_upper_L", "leg_lower_L", "ankle_L", "ik.foot_left" ), new( "leg_upper_R", "leg_lower_R", "ankle_R", "ik.foot_right" )
	];

	float? _tilt;

	/// <summary>Poses the rider. Runs after the Sandbox game's vehicle has done so.</summary>
	/// <param name="vehicle">The Sandbox game's vehicle.</param>
	/// <param name="leastTilt">How far the rider leans forward if they can reach the bars like that, in degrees.</param>
	/// <param name="heading">The way that the rider faces.</param>
	/// <param name="grips">Places of the wrists, the left one first.</param>
	/// <param name="soles">What the balls of the feet stand on, the left one first.</param>
	/// <param name="shift">How far the rider has moved from where the seat has them.</param>
	internal void Pose( Component vehicle, PlayerController rider, float leastTilt, Rotation heading,
		ReadOnlySpan<Transform> grips, ReadOnlySpan<Vector3> soles, Vector3 shift = default )
	{
		var renderer = rider?.Renderer;
		if ( !renderer.IsValid() || renderer.GameObject == rider.GameObject || renderer.Model is not { } model ) return;
		if ( !model.Bones.HasBone( "pelvis" ) || FindBone( renderer, "pelvis" ) is not { } pelvis ) return;
		var body = renderer.GameObject;
		if ( shift != default )
		{
			body.WorldPosition += shift;
			pelvis += shift;
		}
		Vector3? left = FindBone( renderer, Arms[0].Start ), right = FindBone( renderer, Arms[1].Start );
		if ( left is null || right is null ) return;

		// The vehicle has just leaned the body by this much about its left side.
		var side = vehicle.WorldRotation.Left;
		var current = vehicle.Read<float>( "DriverTilt" );
		var upright = Rotation.FromAxis( side, -current );
		// How far the bars are turned to the left of the way that the rider faces.
		var bars = heading.Inverse * (grips[0].Position - grips[1].Position);
		var barAngle = MathF.Atan2( -bars.x, bars.y ).RadianToDegree();
		var twist = Rotation.FromAxis( heading.Up, (barAngle * TwistFraction).Clamp( -MaxTwist, MaxTwist ) );
		ReadOnlySpan<Vector3> shoulders = [upright * (left.Value - pelvis), upright * (right.Value - pelvis)];
		var wanted = FindTilt( model, pelvis, shoulders, grips, side, twist, leastTilt );
		_tilt = _tilt is { } tilt ? tilt + (wanted - tilt) * (1 - MathF.Exp( -LeanRate * Time.Delta )) : wanted;
		// For the next frame. The vehicle also moves the rider's own view with this.
		Game.TypeLibrary.SetProperty( vehicle, "DriverTilt", _tilt.Value );

		var lean = Rotation.FromAxis( side, current );
		var turn = lean * twist * lean.Inverse;
		body.WorldTransform = new Transform(
			pelvis + turn * (body.WorldPosition - pelvis), turn * body.WorldRotation, body.WorldScale );

		for ( var i = 0; i < 2; i++ ) SetTarget( renderer, Arms[i].Target, grips[i] );
		for ( var i = 0; i < 2; i++ ) PoseFoot( renderer, model, Legs[i], heading, soles[i] );
		RaiseHead( renderer, rider );
	}

	/// <summary>Turns the head to where the rider looks. It was aimed while the body was still upright, so it has sunk with that.</summary>
	static void RaiseHead( SkinnedModelRenderer renderer, PlayerController rider )
	{
		var aim = renderer.WorldRotation.Inverse * rider.EyeTransform.Rotation;
		var angles = aim.Angles();
		var parameters = renderer.Animation.Parameters;
		foreach ( var part in new[] { "aim_head", "aim_eyes" } )
		{
			parameters.TrySet( part, aim.Forward );
			parameters.TrySet( $"{part}_pitch", angles.pitch );
			parameters.TrySet( $"{part}_yaw", angles.yaw );
		}
	}

	/// <summary>Forgets how the last rider leaned.</summary>
	internal void Reset() => _tilt = null;

	/// <summary>The least that the rider has to lean for both hands to reach the bars, or what brings them the nearest.</summary>
	/// <param name="shoulders">From the pelvis, while the rider sits upright.</param>
	static float FindTilt( Model model, Vector3 pelvis, ReadOnlySpan<Vector3> shoulders, ReadOnlySpan<Transform> grips, Vector3 side,
		Rotation twist, float leastTilt )
	{
		var (best, bestShortfall) = (leastTilt, float.MaxValue);
		for ( var tilt = leastTilt; tilt <= MaxTilt; tilt += 2 )
		{
			var turn = Rotation.FromAxis( side, tilt ) * twist;
			var shortfall = 0f;
			for ( var i = 0; i < 2; i++ )
				shortfall = MathF.Max( shortfall,
					grips[i].Position.Distance( pelvis + turn * shoulders[i] ) - GetLength( model, Arms[i] ) * FullStretch );
			if ( shortfall <= 0 ) return tilt;
			if ( shortfall < bestShortfall ) (best, bestShortfall) = (tilt, shortfall);
		}
		return best;
	}

	/// <summary>Puts the ball of a foot on something, with the toes down as far as the leg needs.</summary>
	static void PoseFoot( SkinnedModelRenderer renderer, Model model, Limb leg, Rotation heading, Vector3 sole )
	{
		if ( FindBone( renderer, leg.Start ) is not { } hip ) return;
		var (toAnkle, level) = GetFoot( model, leg.End );
		var length = GetLength( model, leg ) * FullStretch;
		for ( var pitch = 0f; ; pitch += 5 )
		{
			var turn = heading * Rotation.FromPitch( pitch );
			var ankle = sole + heading.Up * SoleThickness + turn * toAnkle;
			if ( pitch < MaxToePitch && ankle.Distance( hip ) > length ) continue;
			SetTarget( renderer, leg.Target, new Transform( ankle, turn * level ) );
			return;
		}
	}

	/// <summary>A level foot that points ahead: where its ankle is from its ball, and how the ankle's bone is turned.</summary>
	static (Vector3 AnkleFromBall, Rotation Ankle) GetFoot( Model model, string ankle )
	{
		var rest = model.Bones.GetBone( ankle ).LocalTransform;
		// The bone points down at the toes. Of its rest pose, only that is kept, and not that the feet stand a little outward.
		var down = rest.Rotation.Forward;
		var turn = Rotation.LookAt( new( down.WithZ( 0 ).Length, 0, down.z ), Vector3.Right );
		var ball = ankle.Replace( "ankle", "ball" );
		if ( !model.Bones.HasBone( ball ) ) return (new( -4.2f, 0, 3.2f ), turn);
		var from = rest.Position - model.Bones.GetBone( ball ).LocalTransform.Position;
		return (new( -from.WithZ( 0 ).Length, 0, from.z ), turn);
	}

	static float GetLength( Model model, Limb limb )
	{
		if ( !model.Bones.HasBone( limb.Start ) || !model.Bones.HasBone( limb.Middle ) || !model.Bones.HasBone( limb.End ) ) return 0;
		Vector3 Place( string bone ) => model.Bones.GetBone( bone ).LocalTransform.Position;
		return Place( limb.Start ).Distance( Place( limb.Middle ) ) + Place( limb.Middle ).Distance( Place( limb.End ) );
	}

	/// <summary>
	/// A bone's place on the body as it stands now, in the pose of the last frame. The bones' own objects have moved along with the body.
	/// </summary>
	static Vector3? FindBone( SkinnedModelRenderer renderer, string name )
	{
		if ( !renderer.Model.Bones.HasBone( name ) ) return null;
		if ( !renderer.CreateBoneObjects ) renderer.CreateBoneObjects = true;
		return renderer.GetBoneObject( renderer.Model.Bones.GetBone( name ).Index ) is { IsValid: true } bone ? bone.WorldPosition : null;
	}

	static void SetTarget( SkinnedModelRenderer renderer, string name, Transform world )
	{
		renderer.Animation.Parameters.TrySet( name, renderer.WorldTransform.ToLocal( world ) );
		renderer.Animation.Parameters.TrySet( $"{name}.enabled", true );
	}
}
