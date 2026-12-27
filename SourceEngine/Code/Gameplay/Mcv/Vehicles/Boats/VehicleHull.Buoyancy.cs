using System;

namespace Source1.Mcv;

/// <summary>Works out what the water does to the panels of a hull: buoyancy, planing lift, drag and resistance to sideslip.</summary>
public sealed partial class VehicleHull
{
	/// <summary>Mean dynamic pressure coefficient of panels that move into the water. It carries most of a planing hull's weight.</summary>
	const float PressureCoefficient = 0.9f;
	/// <summary>The same for a panel that moves away from the water.</summary>
	const float SuctionCoefficient = 0.35f;
	const float SkinFrictionCoefficient = 0.0035f;
	/// <summary>Added to a panel's speed (m/s), so that bobbing is damped by wave making and not only by quadratic drag.</summary>
	const float WaveDampingSpeed = 1.2f;
	const float LateralDragCoefficient = 3.5f;
	/// <summary>Height of the sideways drag above the center of mass, in meters. It makes the boat bank into a turn.</summary>
	const float LateralForceHeight = 0.4f;
	/// <summary>Distance behind the center of mass where a hull without a keel stops resisting sideslip, in meters.</summary>
	const float LateralDragFadeDistance = 3.5f;
	/// <summary>Steepest bow wave that a boat has to climb to get onto the plane, as height over length.</summary>
	const float MaxBowWaveSlope = 0.08f;
	/// <summary>
	/// Froude number (speed / √(length × gravity)) at which the bow wave is the steepest. It is then about 1.4 times as long as the boat.
	/// </summary>
	const float HumpFroudeNumber = 0.47f;

	/// <summary>Lower than water's if the model is bigger than the vehicle, so that the model floats as deep for its size.</summary>
	float EffectiveWaterDensity => Units.WaterDensity / (ModelScale * ModelScale * ModelScale);

	/// <summary>Draft of the hull with a mass on it, lying level, in inches.</summary>
	float ComputeDraft( float mass )
	{
		var (low, high) = (0f, 120f);
		for ( var i = 0; i < 20; i++ )
		{
			var draft = (low + high) / 2;
			var volume = _panels.Sum(
				panel => panel.ProjectedArea * panel.SubmergedDepth( draft / Units.InchesPerMeter - panel.Center.z ) );
			if ( volume * EffectiveWaterDensity < mass ) low = draft;
			else high = draft;
		}
		return low;
	}

	/// <summary>Slope of the bow wave that the boat climbs, as height over length. Negative in reverse.</summary>
	/// <param name="speed">Forward speed in meters per second.</param>
	/// <param name="gravity">In meters per second squared.</param>
	float ComputeBowWaveSlope( float speed, float gravity )
	{
		var hullLength = (Sections[^1].x - Sections[0].x) / Units.InchesPerMeter;
		// The speed as a fraction of the one that makes the biggest wave.
		var ratio = MathF.Abs( speed ) / (HumpFroudeNumber * MathF.Sqrt( hullLength * gravity ));
		var waveSize = ratio < 1 ? ratio * ratio * MathF.Exp( 1 - ratio * ratio ) : 2 / (1 + ratio * ratio);
		return MathF.Sign( speed ) * MaxBowWaveSlope * (IsPlaningHull ? waveSize : waveSize * waveSize * FormDragScale);
	}

	/// <summary>Adds the forces of the water on every panel.</summary>
	/// <param name="waterHeight">Height of the water over the center of mass, in meters.</param>
	/// <param name="waterSlope">Rise of the water per unit along the map's x and y.</param>
	/// <param name="gravity">In meters per second squared.</param>
	/// <returns>The displaced volume in cubic meters.</returns>
	float ApplyWaterForces( HullMotion motion, float waterHeight, Vector3 waterSlope, float gravity )
	{
		Span<float> depths = stackalloc float[_panels.Length];
		// The section furthest ahead that is in the water.
		var frontSection = -1;
		for ( var i = 0; i < _panels.Length; i++ )
		{
			var arm = motion.ArmTo( _panels[i].Center );
			depths[i] = waterHeight + waterSlope.Dot( arm ) - arm.z;
			if ( depths[i] > -_panels[i].Height / 2 ) frontSection = Math.Max( frontSection, _panels[i].SectionIndex );
		}
		if ( frontSection < 0 ) return 0;

		var waterNormal = (Vector3.Up - waterSlope).Normal;
		var stern = Sections[0].x - 10;
		var bow = frontSection == 0 ? Sections[0].x + 10 : (Sections[frontSection].x + Sections[frontSection - 1].x) / 2;
		var massCenterX = GetComponent<Rigidbody>().MassCenterOverride.x;
		var displacedVolume = 0f;
		for ( var i = 0; i < _panels.Length; i++ )
		{
			var panel = _panels[i];
			var depth = panel.SubmergedDepth( depths[i] );
			if ( depth <= 0 ) continue;
			var arm = motion.ArmTo( panel.Center );
			var velocity = motion.VelocityAt( arm );
			var sectionX = Sections[panel.SectionIndex].x;

			var buoyancy = waterNormal * (EffectiveWaterDensity * gravity * panel.ProjectedArea * depth);
			var wettedFraction = (depths[i] / panel.Height + 0.5f).Clamp( 0, 1 );
			// The pressure is highest where the water first meets the bottom, and falls off to nothing at the stern.
			var pressureCoefficient = PressureCoefficient * 2 * ((sectionX - stern) / (bow - stern)).Clamp( 0, 1 );
			var normal = motion.Rotation * panel.Normal;
			AddForce( arm, ComputePanelForce( panel, velocity, normal, buoyancy, wettedFraction, pressureCoefficient ) );

			var sternFade = HasKeel
				? 1
				: 1 - ((massCenterX - sectionX) / Units.InchesPerMeter / LateralDragFadeDistance).Clamp( 0, 1 );
			AddSideslipDrag( motion, panel, arm, velocity, depth, sternFade );
			displacedVolume += panel.ProjectedArea * depth * EffectiveWaterDensity / Units.WaterDensity;
		}
		return displacedVolume;
	}

	/// <summary>Buoyancy, dynamic pressure and skin friction on a panel, in newtons.</summary>
	/// <param name="velocity">In meters per second.</param>
	/// <param name="normal">The panel's normal in the world.</param>
	/// <param name="pressureCoefficient">For a panel that moves into the water.</param>
	Vector3 ComputePanelForce(
		HullPanel panel, Vector3 velocity, Vector3 normal, Vector3 buoyancy, float wettedFraction, float pressureCoefficient )
	{
		var speed = velocity.Length;
		var approachSpeed = velocity.Dot( normal );
		var halfDensityArea = 0.5f * Units.WaterDensity * panel.ProjectedArea * panel.SlantFactor * wettedFraction;
		var coefficient = approachSpeed > 0 ? pressureCoefficient : SuctionCoefficient;
		// A displacement hull only makes waves as it bobs. Going along, it just parts the water.
		var speedProduct = IsPlaningHull
			? (speed + WaveDampingSpeed) * approachSpeed
			: speed * approachSpeed * FormDragScale + WaveDampingSpeed * velocity.z * normal.z;
		var force = buoyancy;
		force -= normal * (halfDensityArea * coefficient * speedProduct);
		force -= (velocity - normal * approachSpeed) * (halfDensityArea * SkinFrictionCoefficient * speed);
		return force;
	}

	/// <summary>Adds the resistance of the hull's sides and its sharp bow to sideslip, at one panel.</summary>
	/// <param name="velocity">Velocity of the panel in meters per second.</param>
	/// <param name="sternFade">Fraction of the resistance that is left this far behind the center of mass.</param>
	void AddSideslipDrag( HullMotion motion, HullPanel panel, Vector3 arm, Vector3 velocity, float depth, float sternFade )
	{
		var (left, up) = (motion.Rotation.Left, motion.Rotation.Up);
		var lateralDrag = 0.5f * Units.WaterDensity * LateralDragCoefficient * LateralDragScale * sternFade
			* MathF.Min( depth, 0.6f ) * MathF.Sqrt( panel.ProjectedArea );
		// This force is above the center of mass, so counting the roll would rock the boat harder. A displacement hull rolls easily, so for
		// that only sideslip and yaw count.
		var slidingVelocity = IsPlaningHull
			? velocity
			: motion.Velocity + (up * motion.AngularVelocity.Dot( up )).Cross( arm );
		AddForce(
			arm - up * arm.Dot( up ) + up * LateralForceHeight,
			left * (-lateralDrag * (velocity.Length + 0.3f) * slidingVelocity.Dot( left )) );
	}
}
