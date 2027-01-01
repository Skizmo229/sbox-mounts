using System;

namespace Source1;

// Initializers of CS:GO's branch: steps that run once for each new particle.
internal sealed partial class SourceParticlePrefabLoader
{
	sealed partial class SystemImport
	{
		/// <summary>Steps that read each particle's velocity. They run after the velocity is set.</summary>
		readonly List<SourceParticleInitializer> lateInitializers = new();
		/// <summary>Has the points where this system's particles meet the world, for child systems. Can be null.</summary>
		SourceParticleImpactLifetime impactLifetime;
		SourceParticleLifetimes lifetimes;
		SourceParticleLifetimes Lifetimes => lifetimes ??= root.AddComponent<SourceParticleLifetimes>();
		/// <summary>Whether the color is always that of control point 1, which arrives as the effect's tint.</summary>
		bool colorFromControlPoint;
		/// <summary>For sprites that take their color from another picture than their shape.</summary>
		(int First, int Last) secondSequences;
		bool startsAtParent;
		/// <summary>Takes the light where a map places the effect. Null if the effect doesn't.</summary>
		SourceParticleWorldTint worldTint;

		bool ReadsPrecipitation => loader.Host?.SupportsParticlePrecipitation == true;

		/// <summary>Source ends a particle in the frame after its life runs out, however short the life is.</summary>
		float ClampLifetime( float life ) => loader.Host.SupportsCsgoParticles ? Math.Max( life, MinLifetime ) : life;

		/// <summary>False for an initializer that isn't read here.</summary>
		bool TryExtraInitializer( string name, PcfFile.Element op )
		{
			switch ( name )
			{
				// With a random lifetime from 0, glows would stay on Military Conflict: Vietnam's debris forever
				case "lifetime random" when loader.Host.SupportsCsgoParticles && op.Number( "lifetime_min", 0 ) < MinLifetime:
					timedFields.Remove( LifetimeField );
					var longest = Math.Max( op.Number( "lifetime_max", 0 ), MinLifetime );
					effect.Lifetime = RandomRange( MinLifetime, longest, op.Number( "lifetime_random_exponent", 1 ) );
					return true;
				case "color lit per particle" when loader.Host.SupportsCsgoParticles:
					ColorLitPerParticle( op );
					return true;
				case "sequence two random" when loader.Host.SupportsDualSequenceSprites:
					secondSequences = ((int)op.Number( "sequence_min" ), (int)op.Number( "sequence_max" ));
					return true;
				// These systems are placed at control point 1, so an offset from that point is one from the effect
				case "position modify offset random" when ReadsPrecipitation && sphere is not null
					&& op.Number( "control_point_number" ) == sphere.Number( "control_point_number" ):
					PositionOffset( op );
					return true;
				case "lifetime from time to impact" when ReadsPrecipitation:
					LifetimeFromImpact( op );
					return true;
				case "cull relative to ray trace environment" when ReadsPrecipitation:
					CullByEnvironment( op );
					return true;
				case "position from parent cache" when ReadsPrecipitation:
					PositionFromParentImpact( op );
					return true;
				default:
					return false;
			}
		}

		/// <summary>Lets the light around the effect change the color of its particles. False if the mount doesn't.</summary>
		bool AddWorldTint( PcfFile.Element op )
		{
			if ( !loader.Host.LightsMapParticles ) return false;
			worldTint = root.GetOrAddComponent<SourceParticleWorldTint>();
			worldTint.Amount = op.Number( "tint_perc" );
			worldTint.Mode = (SourceParticleWorldTint.BlendMode)(int)op.Number( "tint blend mode" );
			worldTint.Minimum = ColorValue( op, "tint clamp min", Color.Black );
			worldTint.Maximum = ColorValue( op, "tint clamp max", Color.White );
			worldTint.Amplification = op.Number( "light amplification amount", 1 );
			return true;
		}

		/// <summary>A random color between two, each blended toward the light. The particles are drawn as if in full light.</summary>
		void ColorLitPerParticle( PcfFile.Element op )
		{
			var alpha = ColorValue( system, "color", Color.White ).a;
			var fullLight = ColorValue( op, "tint clamp max", Color.White ) * op.Number( "light amplification amount", 1 );
			Color Lit( string key ) =>
				Color.Lerp( ColorValue( op, key, Color.White ), fullLight, op.Number( "light bias" ) ).WithAlpha( alpha );
			effect.Gradient = new ParticleGradient
			{
				Type = ParticleGradient.ValueType.Range,
				Evaluation = ParticleGradient.EvaluationType.Particle,
				ConstantA = Lit( "color1" ),
				ConstantB = Lit( "color2" )
			};
		}

		void LifetimeFromImpact( PcfFile.Element op )
		{
			impactLifetime = AddLateInitializer<SourceParticleImpactLifetime>();
			impactLifetime.TraceLength = op.Number( "maximum trace length", 1024 );
			impactLifetime.TraceOffset = op.Number( "trace offset" );
			impactLifetime.Bias = Vector( op, "bias distance", Vector3.One );
			impactLifetime.ReuseTolerance = op.Number( "trace recycle tolerance", 64 );
			impactLifetime.MaxCachedPoints = (int)op.Number( "maximum points to cache", 16 );
			impactLifetime.SetsLifetime = !IsLifetimeSetLater( op );
			impactLifetime.Lifetimes = Lifetimes;
		}

		void CullByEnvironment( PcfFile.Element op )
		{
			var adjusts = op.Boolean( "velocity test adjust lifespan" );
			if ( adjusts && IsLifetimeSetLater( op ) ) return;
			var environment = op.Text( "ray trace environment name", "PRECIPITATION" );
			if ( !environment.StartsWith( "PRECIPITATION", StringComparison.OrdinalIgnoreCase ) )
			{
				Skip( op, $"ray trace environment {environment}" );
				return;
			}
			var cull = AddLateInitializer<SourceParticleEnvironmentCull>();
			cull.UseBlockers = environment.Equals( "PRECIPITATIONBLOCKER", StringComparison.OrdinalIgnoreCase );
			cull.Direction = Vector( op, "test direction", Vector3.Up );
			cull.CullNormal = Vector( op, "cull normal" );
			cull.UseVelocity = op.Boolean( "use velocity for test direction" );
			cull.CullOnMiss = op.Boolean( "cull on miss" );
			cull.AdjustLifespan = adjusts;
			cull.Lifetimes = Lifetimes;
		}

		void PositionFromParentImpact( PcfFile.Element op )
		{
			var position = AddInitializer<SourceParticleImpactPosition>();
			position.Source = parentImport?.impactLifetime;
			position.Offset = VectorRange( Vector( op, "Local Offset Min" ), Vector( op, "Local Offset Max" ) );
			position.Lifetimes = Lifetimes;
		}

		bool IsLifetimeSetLater( PcfFile.Element op ) => Ops( "initializers" ).SkipWhile( x => x != op ).Skip( 1 )
			.Any( x => Name( x ).ToLowerInvariant() is "lifetime random" or "lifetime from sequence" );

		T AddLateInitializer<T>() where T : SourceParticleInitializer, new()
		{
			var step = root.AddComponent<T>();
			lateInitializers.Add( step );
			return step;
		}

		void StartAtParent( SourceParticleParentPosition parent )
		{
			if ( loader.Host?.EndsOrphanedParticles == true ) parent.Lifetimes = Lifetimes;
			startsAtParent = true;
		}

		/// <summary>
		/// A lock to the control point lets go of a particle at some distance, and one that starts at a parent's particle is already
		/// farther away.
		/// </summary>
		bool IsLockIneffective( PcfFile.Element op ) =>
			startsAtParent && loader.Host?.EndsOrphanedParticles == true && op.Number( "distance fade range" ) > 0;

		/// <summary>
		/// Sets the velocity as a step just before those that read it. All of them have to be in one list, because the engine's particle
		/// controllers don't keep the order they were added in. False if no step reads it.
		/// </summary>
		bool TryAddLateVelocity()
		{
			if ( lateInitializers.Count == 0 ) return false;
			var step = root.AddComponent<SourceParticleLocalVelocity>();
			step.Velocity = VectorRange( velocity.LocalMin, velocity.LocalMax );
			lateInitializers.Insert( 0, step );
			return true;
		}

		/// <summary>Finishes what depends on several initializers and operators.</summary>
		void FinishInitializers()
		{
			if ( colorFromControlPoint )
			{
				// The game writes this color every frame, so it wins over the initial one and any fade. The tint has the color itself
				effect.Gradient = Color.White.WithAlpha( ColorValue( system, "color", Color.White ).a );
				colorFades.Clear();
				root.Tags.Add( ControlPointColorTag );
			}
			if ( lateInitializers.Count > 0 )
				root.GetComponent<SourceParticleInitialization>( true ).Steps = [.. initializers, .. lateInitializers];
		}

		/// <summary>Needs the final colors, which depend on the material.</summary>
		void FinishWorldTint()
		{
			if ( !worldTint.IsValid() ) return;
			var fadesLater = root.GetComponent<SourceParticleColorFade>( true ).IsValid();
			worldTint.IsConverted = spriteCard && !fadesLater;
			// The colors of these already have the fade in them, which the light mustn't change
			if ( colorFades.Count > 0 && !fadesLater ) worldTint.Destroy();
		}
	}
}
