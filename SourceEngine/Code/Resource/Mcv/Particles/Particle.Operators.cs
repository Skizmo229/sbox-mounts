using System;

namespace Source1;

// Operators, which run on every particle in every frame, and emitters.
internal sealed partial class SourceParticlePrefabLoader
{
	sealed partial class SystemImport
	{
		/// <summary>Index of the color among a particle's attributes in PCF files.</summary>
		const int ColorField = 6;

		/// <summary>False for an operator that isn't read here.</summary>
		bool TryExtraOperator( string name, PcfFile.Element op )
		{
			switch ( name )
			{
				case "alpha fade in simple" when loader.Host.SupportsCsgoParticles:
				case "alpha fade out simple" when loader.Host.SupportsCsgoParticles:
					AlphaFadeSimple( op, isOut: name == "alpha fade out simple" );
					return true;
				case "movement max velocity" when loader.Host.SupportsCsgoParticles:
					root.AddComponent<SourceParticleMaxVelocity>().MaxSpeed = op.Number( "Maximum Velocity" );
					return true;
				// Smoke and gas grenades copy control point 1 into the color, from the range 0 to 255 to the same range, so the point has
				// the color as it is. The game sets it from the grenade's own color, which arrives as the effect's tint
				case "remap control point to vector" when loader.Host.SupportsCsgoParticles
					&& (int)op.Number( "output field" ) == ColorField && (int)op.Number( "input control point number" ) == 1
					&& op.Number( "input maximum" ) == op.Number( "output maximum" )
					&& op.Number( "input minimum" ) == op.Number( "output minimum" ) && op.Number( "input minimum" ) == 0:
					colorFromControlPoint = true;
					return true;
				default:
					return false;
			}
		}

		/// <summary>
		/// Has the particles follow the control point without turning with it. Otherwise a gun's sparks swing around with the view.
		/// </summary>
		void LockOnlyPosition()
		{
			if ( !loader.Host.LocksParticlesWithoutTurning ) return;
			root.AddComponent<SourceParticlePositionLock>().Weight = effect.LocalSpace;
			effect.LocalSpace = 0;
		}

		/// <summary>Along a SimpleSpline, over a fraction of the particle's life.</summary>
		void AlphaFadeSimple( PcfFile.Element op, bool isOut )
		{
			var fraction = op.Number( isOut ? "proportional fade out time" : "proportional fade in time", 0.25f );
			var fade = AlphaOperator<SourceParticleAlphaFade>();
			fade.FadeOut = isOut;
			fade.Offset = 0;
			fade.Duration = new( fraction, fraction );
			fade.Edge = 0;
			fade.Proportional = true;
			fade.Ease = true;
		}

		/// <summary>A control point can scale the rate. An emitter with less than one particle per second needs help.</summary>
		void ScaleEmission( PcfFile.Element op, ParticleEmitter emitter )
		{
			var point = (int)op.Number( "emission count scale control point", -1 );
			var scaled = ReadsPrecipitation && point >= 0;
			// A map can scale any emitter down that far. Depot's embers are one per second, at half of the game's own amount
			if ( loader.Host.SupportsFractionalEmissionRates && (scaled || emitter.Rate.ConstantValue is > 0 and < 1) )
			{
				var slow = root.AddComponent<SourceParticleSlowEmission>();
				slow.Emitter = emitter;
				slow.StartDelay = emitter.Delay.ConstantValue;
				slow.Duration = emitter.Loop ? 0 : emitter.Duration.ConstantValue;
			}
			if ( !scaled ) return;
			var scale = root.AddComponent<SourceParticleEmissionScale>();
			scale.Emitter = emitter;
			scale.ControlPoint = point;
			scale.Rate = emitter.Rate.ConstantValue;
		}
	}
}
