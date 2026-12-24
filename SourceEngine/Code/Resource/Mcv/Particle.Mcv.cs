using System;

namespace Source1;

/// <summary>
/// The parts of particle systems that only Military Conflict: Vietnam's mount reads, by the switches of <see cref="SourceGameMount"/>. The
/// shared loader calls these methods first and does its own reading where they return false.
/// </summary>
internal sealed partial class SourceParticlePrefabLoader
{
	/// <summary>
	/// Marks a system that takes its color from control point 1, which the game sets as the effect's tint (Military Conflict: Vietnam's
	/// smoke and gas).
	/// </summary>
	internal const string ControlPointColorTag = "source1_cp1_color";

	/// <summary>
	/// The shortest life of a particle that s&amp;box ends by itself, in seconds. Below about 0.0001 a particle stays for good.
	/// </summary>
	const float ShortestLife = 0.001f;

	/// <summary>The path of the PCF file that the system comes from.</summary>
	string SourcePath => sourcePath;

	/// <summary>Limits a costly system that names a cheaper one to play instead while enough of the costly one are playing.</summary>
	void AddLimit( GameObject root, PcfFile.Element system )
	{
		if ( !Host.HasFadedContent || system.Text( "fallback replacement definition" ) is not { Length: > 0 } cheaper
			|| system.Number( "fallback max count", -1 ) is not (> 0 and var most) ) return;
		var limit = root.AddComponent<SourceParticleLimit>();
		limit.System = system.Name;
		limit.Count = (int)most;
		limit.Replacement = cheaper;
	}

	/// <summary>
	/// Reads a Refract material, whose normal map bends the scene behind the particle. Such a material has no picture of its own.
	/// </summary>
	/// <param name="material">The material's path.</param>
	/// <param name="source">The material's file.</param>
	/// <param name="parameters">The material's parameters.</param>
	/// <param name="normal">The normal map.</param>
	/// <param name="bend">The normal map as the engine's refraction needs it (<see cref="RefractNormal"/>).</param>
	/// <returns>Whether the material is a Refract one.</returns>
	bool TryRefractMaterial( string material, out VmtFile source, out VmtParameters parameters, out SourceTexture normal, out Texture bend )
	{
		source = null;
		parameters = default;
		normal = null;
		bend = null;
		try
		{
			var asset = Host.GetSourceMaterial( material );
			if ( !asset.RefractiveBeam || string.IsNullOrWhiteSpace( asset.BeamTexturePath ) ) return false;
			source = asset.Source;
			parameters = new VmtParameters( VmtFile.SelectParameters( source ), material );
			normal = Host.GetSourceTexture( asset.BeamTexturePath );
			bend = RefractNormal( normal, asset.BeamTexturePath );
			return true;
		}
		catch ( FileNotFoundException e )
		{
			unsupported.Add( $"missing particle art: {e.FileName}" );
			return false;
		}
	}

	/// <summary>
	/// Makes a normal map for the engine's refraction. Source's Refract scales the bend by the normal map's alpha, if the map has one: a
	/// rain drop's map bends only where the drop is. The engine reads only red and green, so this multiplies the alpha into them. Maps that
	/// are cut into sequences are left as they are.
	/// </summary>
	Texture RefractNormal( SourceTexture source, string path )
	{
		if ( (source.Header.Flags & (VtfFlags.ONEBITALPHA | VtfFlags.EIGHTBITALPHA)) == 0 || source.Sheet is { Sequences.Length: > 0 } )
			return source.GetFrame( 0 );
		var vtf = source.ReadFrame( 0 );
		var pixels = vtf.ReadRgbaPixels( 0, (0, 0, vtf.Header.Width, vtf.Header.Height) );
		var rgba = new byte[pixels.Length * 4];
		static byte Byte( float value ) => (byte)MathF.Round( Math.Clamp( value, 0, 1 ) * 255 );
		for ( var i = 0; i < pixels.Length; i++ )
		{
			var pixel = pixels[i];
			rgba[i * 4] = Byte( 0.5f + (pixel.x - 0.5f) * pixel.w );
			rgba[i * 4 + 1] = Byte( 0.5f + (pixel.y - 0.5f) * pixel.w );
			rgba[i * 4 + 2] = Byte( pixel.z );
			rgba[i * 4 + 3] = Byte( pixel.w );
		}
		return Texture.Create( vtf.Header.Width, vtf.Header.Height )
			.WithName( $"source1/{Host.Ident}/{VmtFile.NormalizePath( path, ".vtf" )}.refract" )
			.WithData( rgba ).WithMips().Finish();
	}

	sealed partial class SystemImport
	{
		/// <summary>The number that PCF files give a particle's color among its attributes.</summary>
		const int ColorField = 6;

		/// <summary>The steps that read each particle's velocity. They run after the velocity is set.</summary>
		readonly List<SourceParticleInitializer> lateInitializers = new();
		/// <summary>
		/// Finds where this system's particles meet the world, for child systems that start there. Null for a system that doesn't.
		/// </summary>
		SourceParticleImpactLifetime impactLifetime;
		SourceParticleLifetimes lifetimes;
		/// <summary>Ends this system's particles early. The component is added the first time that something needs it.</summary>
		SourceParticleLifetimes Lifetimes => lifetimes ??= root.AddComponent<SourceParticleLifetimes>();
		/// <summary>
		/// Whether the particles have control point 1's color all the time, which the game hands over as the effect's tint.
		/// </summary>
		bool colorFromControlPoint;
		/// <summary>
		/// The range that each sprite's second sequence is picked from, for sprites whose color is another picture than their shape.
		/// </summary>
		(int First, int Last) secondSequences;
		/// <summary>Whether particles start at the particles of the parent system.</summary>
		bool startsAtParent;
		/// <summary>For the renderer that is being read: the normal map of a refracting sprite, and pictures of shapes in colors.</summary>
		Texture bend, coloredShapes;
		/// <summary>For the renderer that is being read: whether it is a glow drawn over the world.</summary>
		bool drawsWhileVisible;

		/// <summary>Whether to read the steps that only CS:GO's particle precipitation uses.</summary>
		bool ReadsPrecipitation => loader.Host?.HasParticlePrecipitation == true;

		/// <summary>
		/// A lifetime in seconds, made at least as long as s&amp;box needs to end the particle. Source ends a particle in the frame after
		/// its life runs out, however short the life is.
		/// </summary>
		float Lasting( float life ) => loader.Host.HasFadedContent ? Math.Max( life, ShortestLife ) : life;

		// Initializers: steps that run once for each new particle

		/// <summary>Reads an initializer of CS:GO's branch.</summary>
		/// <returns>Whether the initializer was one of those, and is done.</returns>
		bool ExtraInitializer( string name, PcfFile.Element op )
		{
			switch ( name )
			{
				// s&box keeps a particle that starts with less than about 0.0001 seconds to live for good. A random life from 0 left glows
				// on Military Conflict: Vietnam's debris forever.
				case "lifetime random" when loader.Host.HasFadedContent && op.Number( "lifetime_min", 0 ) < ShortestLife:
					timedFields.Remove( LifetimeField );
					var longest = Math.Max( op.Number( "lifetime_max", 0 ), ShortestLife );
					effect.Lifetime = RandomRange( ShortestLife, longest, op.Number( "lifetime_random_exponent", 1 ) );
					return true;
				case "color lit per particle" when loader.Host.HasFadedContent:
					ColorLitPerParticle( op );
					return true;
				case "sequence two random" when loader.Host.HasTwoPartSprites:
					secondSequences = ((int)op.Number( "sequence_min" ), (int)op.Number( "sequence_max" ));
					return true;
				// The mount places precipitation's systems at control point 1, where their particles start, so an offset from that point is
				// an offset from the effect.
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

		/// <summary>
		/// Picks a color at random between two, each blended toward the light where the particle starts. The particles are drawn as if they
		/// were in full light.
		/// </summary>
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

		/// <summary>Ends particles where they meet the world, and keeps those points for child systems.</summary>
		void LifetimeFromImpact( PcfFile.Element op )
		{
			impactLifetime = AddLateInitializer<SourceParticleImpactLifetime>();
			impactLifetime.Length = op.Number( "maximum trace length", 1024 );
			impactLifetime.Offset = op.Number( "trace offset" );
			impactLifetime.Bias = Vector( op, "bias distance", Vector3.One );
			impactLifetime.Tolerance = op.Number( "trace recycle tolerance", 64 );
			impactLifetime.Cached = (int)op.Number( "maximum points to cache", 16 );
			impactLifetime.SetsLifetime = !LifetimeSetLater( op );
			impactLifetime.Lifetimes = Lifetimes;
		}

		/// <summary>Culls particles by the map's precipitation volumes or their blockers.</summary>
		void CullByEnvironment( PcfFile.Element op )
		{
			var adjusts = op.Boolean( "velocity test adjust lifespan" );
			if ( adjusts && LifetimeSetLater( op ) ) return;
			var environment = op.Text( "ray trace environment name", "PRECIPITATION" );
			if ( !environment.StartsWith( "PRECIPITATION", StringComparison.OrdinalIgnoreCase ) )
			{
				Skip( op, $"ray trace environment {environment}" );
				return;
			}
			var cull = AddLateInitializer<SourceParticleEnvironmentCull>();
			cull.Blockers = environment.Equals( "PRECIPITATIONBLOCKER", StringComparison.OrdinalIgnoreCase );
			cull.Direction = Vector( op, "test direction", Vector3.Up );
			cull.Normal = Vector( op, "cull normal" );
			cull.UseVelocity = op.Boolean( "use velocity for test direction" );
			cull.CullOnMiss = op.Boolean( "cull on miss" );
			cull.AdjustLifespan = adjusts;
			cull.Lifetimes = Lifetimes;
		}

		/// <summary>Starts particles where the parent system's particles met the world.</summary>
		void PositionFromParentImpact( PcfFile.Element op )
		{
			var position = AddInitializer<SourceParticleImpactPosition>();
			position.Source = parentImport?.impactLifetime;
			position.Offset = VectorRange( Vector( op, "Local Offset Min" ), Vector( op, "Local Offset Max" ) );
			position.Lifetimes = Lifetimes;
		}

		/// <summary>Whether an initializer after this one sets the particle's lifetime again.</summary>
		bool LifetimeSetLater( PcfFile.Element op ) => Ops( "initializers" ).SkipWhile( x => x != op ).Skip( 1 )
			.Any( x => Name( x ).ToLowerInvariant() is "lifetime random" or "lifetime from sequence" );

		/// <summary>Adds a step that reads the particle's velocity.</summary>
		T AddLateInitializer<T>() where T : SourceParticleInitializer, new()
		{
			var step = root.AddComponent<T>();
			lateInitializers.Add( step );
			return step;
		}

		/// <summary>
		/// Notes that particles start at the parent system's particles, and ends those that find none if the mount wants that.
		/// </summary>
		void StartAtParent( SourceParticleParentPosition parent )
		{
			if ( loader.Host?.EndsParentlessParticles == true ) parent.Lifetimes = Lifetimes;
			startsAtParent = true;
		}

		/// <summary>
		/// Whether an operator that locks particles to their control point never holds any. The lock lets go of a particle at some distance
		/// from the point, and one that starts at a parent's particle is already farther away.
		/// </summary>
		bool StartsPastFade( PcfFile.Element op ) =>
			startsAtParent && loader.Host?.EndsParentlessParticles == true && op.Number( "distance fade range" ) > 0;

		/// <summary>
		/// Sets the velocity as a step just before those of <see cref="lateInitializers"/>, which read it. All of them have to be in one
		/// list, because the engine's particle controllers don't keep the order they were added in.
		/// </summary>
		/// <returns>Whether there are such steps. Without any, the velocity isn't set here.</returns>
		bool AddLateVelocity()
		{
			if ( lateInitializers.Count == 0 ) return false;
			var step = root.AddComponent<SourceParticleLocalVelocity>();
			step.Velocity = VectorRange( velocity.LocalMin, velocity.LocalMax );
			lateInitializers.Insert( 0, step );
			return true;
		}

		/// <summary>Finishes what depends on several initializers and operators, once all of them are read.</summary>
		void FinishInitializers()
		{
			if ( colorFromControlPoint )
			{
				// The game writes this color every frame, so it wins over the color at the start and any fade. The tint has the color
				// itself.
				effect.Gradient = Color.White.WithAlpha( ColorValue( system, "color", Color.White ).a );
				colorFades.Clear();
				root.Tags.Add( ControlPointColorTag );
			}
			if ( lateInitializers.Count > 0 )
				root.GetComponent<SourceParticleInitialization>( true ).Steps = [.. initializers, .. lateInitializers];
		}

		// Operators: steps that run on every particle, every frame

		/// <summary>Reads an operator of CS:GO's branch.</summary>
		/// <returns>Whether the operator was one of those, and is done.</returns>
		bool ExtraOperator( string name, PcfFile.Element op )
		{
			switch ( name )
			{
				case "alpha fade in simple" when loader.Host.HasFadedContent:
				case "alpha fade out simple" when loader.Host.HasFadedContent:
					AlphaFadeSimple( op, isOut: name == "alpha fade out simple" );
					return true;
				case "movement max velocity" when loader.Host.HasFadedContent:
					root.AddComponent<SourceParticleMaxVelocity>().Maximum = op.Number( "Maximum Velocity" );
					return true;
				// Military Conflict: Vietnam's smoke and gas grenades copy control point 1 into the particles' color, from the range 0 to
				// 255 to the same range, so the point's value is the color as it is. The game sets the point from the grenade's own color,
				// which reaches the effect as its tint.
				case "remap control point to vector" when loader.Host.HasFadedContent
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
		/// Fades the alpha in or out along a SimpleSpline over a share of the particle's life, from or to its alpha at the start.
		/// </summary>
		void AlphaFadeSimple( PcfFile.Element op, bool isOut )
		{
			var share = op.Number( isOut ? "proportional fade out time" : "proportional fade in time", 0.25f );
			var fade = AlphaOperator<SourceParticleAlphaFade>();
			fade.FadeOut = isOut;
			fade.Offset = 0;
			fade.Duration = new( share, share );
			fade.Edge = 0;
			fade.Proportional = true;
			fade.Ease = true;
		}

		// Emitters

		/// <summary>
		/// Has a control point scale how many particles an emitter makes, and makes the particles of an emitter that is slow.
		/// </summary>
		void ScaleEmission( PcfFile.Element op, ParticleEmitter emitter )
		{
			var point = (int)op.Number( "emission count scale control point", -1 );
			var scaled = ReadsPrecipitation && point >= 0;
			// A map can scale any emitter down below one particle a second. Depot's embers are one a second, at half of the game's own
			// amount.
			if ( loader.Host.HasSlowEmitters && (scaled || emitter.Rate.ConstantValue is > 0 and < 1) )
			{
				var slow = root.AddComponent<SourceParticleSlowEmission>();
				slow.Emitter = emitter;
				slow.Start = emitter.Delay.ConstantValue;
				slow.Duration = emitter.Loop ? 0 : emitter.Duration.ConstantValue;
			}
			if ( !scaled ) return;
			var scale = root.AddComponent<SourceParticleEmissionScale>();
			scale.Emitter = emitter;
			scale.ControlPoint = point;
			scale.Rate = emitter.Rate.ConstantValue;
		}

		// Renderers

		/// <summary>Reads "Render lights" of CS:GO's branch, the flash of an explosion: a dynamic light at each particle.</summary>
		/// <returns>Whether the renderer was that one, and is done.</returns>
		bool ExtraRenderer( string name, PcfFile.Element op )
		{
			(bend, coloredShapes, drawsWhileVisible) = (null, null, false);
			if ( name != "Render lights" || !loader.Host.HasFadedContent ) return false;
			var lights = root.AddComponent<SourceParticleLights>();
			lights.Primary = ColorValue( op, "Primary Color", Color.White );
			lights.Secondary = ColorValue( op, "Secondary Color", Color.White );
			lights.Exponent = (int)op.Number( "Exponent" );
			lights.Radius = new( op.Number( "Radius Min", 100 ), op.Number( "Radius Max", 100 ) );
			lights.Lifetime = op.Number( "Lifetime" );
			return true;
		}

		/// <summary>
		/// Reads the material of a sprite that refracts the scene behind it. Its normal map takes the place of a picture. Screen-space
		/// systems, such as drops on the lens, aren't drawn.
		/// </summary>
		bool TryRefractMaterial( string name, string material, out VmtFile source, out VmtParameters parameters, out SourceTexture normal )
		{
			if ( name != "render_rope" && !system.Boolean( "screen space effect" ) && loader.Host.RefractsParticles( loader.SourcePath ) )
				return loader.TryRefractMaterial( material, out source, out parameters, out normal, out bend );
			(source, parameters, normal) = (null, default, null);
			return false;
		}

		/// <summary>
		/// Draws a glow over the world (in the overlay layer) while its control point can be seen, as Military Conflict: Vietnam's flares,
		/// fires and fuses glow.
		/// </summary>
		/// <returns>Whether the renderer is such a glow.</returns>
		bool DrawsWhileVisible( PcfFile.Element op )
		{
			if ( !loader.Host.HasFadedContent || op.Number( "Visibility Proxy Input Control Point Number", -1 ) != 0 ) return false;
			root.AddComponent<SourceParticleVisibilityProxy>().Radius = op.Number( "Visibility Proxy Radius", 1 );
			return drawsWhileVisible = true;
		}

		/// <summary>
		/// Gives sprites the alpha of their first sequence and the color of their second. With only the first, smoke takes on the pictures
		/// of fire that share its sheet.
		/// </summary>
		void ColorShapes( string name, string material, VmtFile source, VmtParameters parameters, SourceTexture sourceTexture )
		{
			if ( !loader.Host.HasTwoPartSprites || name != "render_animated_sprites"
				|| !source.ShaderName.Equals( "SpriteCard", StringComparison.OrdinalIgnoreCase )
				|| !parameters.Boolean( "$dualsequence" ) || parameters.Integer( "$sequence_blend_mode", 0 ) != 1 ) return;
			var last = sourceTexture.Sheet.Sequences.Length - 1;
			var firstColor = Math.Clamp( secondSequences.First, 0, last );
			(coloredShapes, var pairs) = sourceTexture.GetColoredShapes( $"source1/{loader.Host.Ident}/{material}",
				(sequenceMin, sequenceMax),
				(firstColor, Math.Clamp( secondSequences.Last, firstColor, last )) );
			effect.SequenceId = new ParticleFloat( 0, pairs - 0.001f );
		}

		/// <summary>
		/// Adds a renderer that draws only the scene behind the sprite, bent by the normal map, as Source's Refract does. The sprite's own
		/// picture is made invisible in <see cref="FinishSprite"/>. $refractamount is a share of the screen and the engine's strength is a
		/// number of pixels, so this takes a screen 1080 pixels high. The amount's sign is dropped, because it only turns the bend around.
		/// </summary>
		ParticleSpriteRenderer AddRefractRenderer( VmtParameters parameters )
		{
			const float ReferenceHeight = 1080;
			var renderer = root.AddComponent<ParticleSpriteRenderer>();
			renderer.Sprite = Sprite.FromTexture( bend );
			renderer.Sprite.EmbeddedResource = new Sandbox.Resources.EmbeddedResource { ResourceCompiler = "embed" };
			renderer.Additive = false;
			renderer.NormalTexture = bend;
			renderer.Refraction = true;
			renderer.RefractionStrength = MathF.Abs( parameters.Float( "$refractamount", 2 ) ) * ReferenceHeight;
			renderer.DepthFeather = parameters.DepthFeather( "refract" );
			renderer.FogStrength = parameters.Boolean( "$nofog" ) ? 0 : 1;
			return renderer;
		}

		/// <summary>
		/// Finishes a sprite's renderer: hides the picture of a refracting sprite, sorts glowing sprites among smoke, and keeps sprites to
		/// their material's limits on the screen.
		/// </summary>
		void FinishSprite( ParticleSpriteRenderer renderer, VmtParameters parameters, bool trail )
		{
			if ( bend is not null ) effect.Tint = effect.Tint.WithAlpha( 0 );

			if ( renderer.Additive && !drawsWhileVisible && loader.Host.SortsGlowingSprites )
			{
				renderer.Additive = false;
				root.AddComponent<SourceParticleSortedGlow>();
			}

			// Only the SpriteCard shader has these limits. By default a sprite fades only when the eye is inside it.
			if ( spriteCard && !trail && loader.Host.LimitsSpriteSize )
			{
				renderer.ApparentSizeFade = new( parameters.Float( "$startfadesize", 10 ), parameters.Float( "$endfadesize", 20 ) );
				var smallest = parameters.Float( "$minsize" );
				var largest = MathF.Max( smallest, parameters.Float( "$maxsize", 20 ) );
				if ( smallest > 0 || largest < 20 ) root.AddComponent<SourceParticleApparentSize>().Limits = new( smallest, largest );
			}
		}
	}
}
