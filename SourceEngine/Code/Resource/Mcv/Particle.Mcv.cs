using System;

namespace Source1;

/// <summary>The parts of particle systems that only Military Conflict: Vietnam's mount reads, by the switches of <see cref="SourceGameMount"/>.</summary>
internal sealed partial class SourceParticlePrefabLoader
{
	/// <summary>Tags a system whose color is control point 1's, which the game sets as the effect's tint (Military Conflict: Vietnam's smoke and gas).</summary>
	internal const string ControlPointColorTag = "source1_cp1_color";

	/// <summary>The shortest life s&box ends by itself, in seconds: below about 0.0001 a particle stays for good.</summary>
	const float ShortestLife = 0.001f;

	string SourcePath => sourcePath;

	/// <summary>A costly system names a cheaper one to play instead while enough of it are playing.</summary>
	void AddLimit( GameObject root, PcfFile.Element system )
	{
		if ( !Host.HasFadedContent || system.Text( "fallback replacement definition" ) is not { Length: > 0 } cheaper || system.Number( "fallback max count", -1 ) is not (> 0 and var most) ) return;
		var limit = root.AddComponent<SourceParticleLimit>();
		limit.System = system.Name;
		limit.Count = (int)most;
		limit.Replacement = cheaper;
	}

	/// <summary>A Refract material, whose normal map bends the scene behind the particle; it has no artwork of its own.</summary>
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
	/// Source's Refract scales the bend by the normal map's alpha when the map has one: a rain drop's map bends only where the drop is. The engine's
	/// refraction reads only red and green, so the alpha is multiplied into them here. Maps cut into sequences are left as they are.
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
		return Texture.Create( vtf.Header.Width, vtf.Header.Height ).WithName( $"source1/{Host.Ident}/{VmtFile.NormalizePath( path, ".vtf" )}.refract" )
			.WithData( rgba ).WithMips().Finish();
	}

	sealed partial class SystemImport
	{
		const int ColorField = 6;

		/// <summary>Steps that need each particle's velocity, run after it is given.</summary>
		readonly List<SourceParticleInitializer> lateInitializers = new();
		/// <summary>Impact points this system's particles find, for children placed at them.</summary>
		SourceParticleImpactLifetime impactLifetime;
		SourceParticleLifetimes lifetimes;
		SourceParticleLifetimes Lifetimes => lifetimes ??= root.AddComponent<SourceParticleLifetimes>();
		/// <summary>The color is control point 1's, set every frame: the game hands it over as the effect's tint.</summary>
		bool colorFromControlPoint;
		(int First, int Last) secondSequences;
		bool startsAtParent;
		/// <summary>For the renderer being read: the normal map of a refracting sprite, a picture of two sequences in one, and a glow drawn over the world.</summary>
		Texture bend, coloredShapes;
		bool drawsWhileVisible;

		/// <summary>The steps of CS:GO's particle precipitation, which only that uses.</summary>
		bool Weather => loader.Host?.HasParticlePrecipitation == true;

		/// <summary>Source ends a particle the frame after its life runs out, however short.</summary>
		float Lasting( float life ) => loader.Host.HasFadedContent ? Math.Max( life, ShortestLife ) : life;

		/// <summary>Whether an initializer after this one sets the particle's lifetime again.</summary>
		bool LifetimeSetLater( PcfFile.Element op ) => Ops( "initializers" ).SkipWhile( x => x != op ).Skip( 1 )
			.Any( x => Name( x ).ToLowerInvariant() is "lifetime random" or "lifetime from sequence" );

		T AddLateInitializer<T>() where T : SourceParticleInitializer, new()
		{
			var step = root.AddComponent<T>();
			lateInitializers.Add( step );
			return step;
		}

		/// <returns>Whether it was one of these, and is done.</returns>
		bool ExtraInitializer( string name, PcfFile.Element op )
		{
			switch ( name )
			{
				// s&box keeps a particle that starts with less than about 0.0001 s for good, so a random life from 0 left glows on Military Conflict:
				// Vietnam's debris for ever.
				case "lifetime random" when loader.Host.HasFadedContent && op.Number( "lifetime_min", 0 ) < ShortestLife:
					timedFields.Remove( LifetimeField );
					effect.Lifetime = RandomRange( ShortestLife, Math.Max( op.Number( "lifetime_max", 0 ), ShortestLife ), op.Number( "lifetime_random_exponent", 1 ) );
					return true;
				case "color lit per particle" when loader.Host.HasFadedContent:
					// A random color blended toward the light where the particle starts, between two limits. Drawn as in full light.
					var litAlpha = ColorValue( system, "color", Color.White ).a;
					var fullLight = ColorValue( op, "tint clamp max", Color.White ) * op.Number( "light amplification amount", 1 );
					Color Lit( string key ) => Color.Lerp( ColorValue( op, key, Color.White ), fullLight, op.Number( "light bias" ) ).WithAlpha( litAlpha );
					effect.Gradient = new ParticleGradient
					{
						Type = ParticleGradient.ValueType.Range,
						Evaluation = ParticleGradient.EvaluationType.Particle,
						ConstantA = Lit( "color1" ),
						ConstantB = Lit( "color2" )
					};
					return true;
				case "sequence two random" when loader.Host.HasTwoPartSprites:
					secondSequences = ((int)op.Number( "sequence_min" ), (int)op.Number( "sequence_max" ));
					return true;
				// Precipitation's systems are created at control point 1, where the mount places them, so an offset from that point is
				// an offset from the effect.
				case "position modify offset random" when Weather && sphere is not null
					&& op.Number( "control_point_number" ) == sphere.Number( "control_point_number" ):
					PositionOffset( op );
					return true;
				case "lifetime from time to impact" when Weather:
					impactLifetime = AddLateInitializer<SourceParticleImpactLifetime>();
					impactLifetime.Length = op.Number( "maximum trace length", 1024 );
					impactLifetime.Offset = op.Number( "trace offset" );
					impactLifetime.Bias = Vector( op, "bias distance", Vector3.One );
					impactLifetime.Tolerance = op.Number( "trace recycle tolerance", 64 );
					impactLifetime.Cached = (int)op.Number( "maximum points to cache", 16 );
					impactLifetime.SetsLifetime = !LifetimeSetLater( op );
					impactLifetime.Lifetimes = Lifetimes;
					return true;
				case "cull relative to ray trace environment" when Weather:
					var adjusts = op.Boolean( "velocity test adjust lifespan" );
					if ( adjusts && LifetimeSetLater( op ) ) return true;
					var environment = op.Text( "ray trace environment name", "PRECIPITATION" );
					if ( !environment.StartsWith( "PRECIPITATION", StringComparison.OrdinalIgnoreCase ) )
					{
						Skip( op, $"ray trace environment {environment}" );
						return true;
					}
					var cull = AddLateInitializer<SourceParticleEnvironmentCull>();
					cull.Blockers = environment.Equals( "PRECIPITATIONBLOCKER", StringComparison.OrdinalIgnoreCase );
					cull.Direction = Vector( op, "test direction", Vector3.Up );
					cull.Normal = Vector( op, "cull normal" );
					cull.UseVelocity = op.Boolean( "use velocity for test direction" );
					cull.CullOnMiss = op.Boolean( "cull on miss" );
					cull.AdjustLifespan = adjusts;
					cull.Lifetimes = Lifetimes;
					return true;
				case "position from parent cache" when Weather:
					var cached = AddInitializer<SourceParticleImpactPosition>();
					cached.Source = parentImport?.impactLifetime;
					cached.Offset = VectorRange( Vector( op, "Local Offset Min" ), Vector( op, "Local Offset Max" ) );
					cached.Lifetimes = Lifetimes;
					return true;
				default:
					return false;
			}
		}

		void StartAtParent( SourceParticleParentPosition parent )
		{
			if ( loader.Host?.EndsParentlessParticles == true ) parent.Lifetimes = Lifetimes;
			startsAtParent = true;
		}

		/// <summary>At a parent's particle one starts further from the control point than it lets go at, so the point never holds it.</summary>
		bool StartsPastFade( PcfFile.Element op ) => startsAtParent && loader.Host?.EndsParentlessParticles == true && op.Number( "distance fade range" ) > 0;

		/// <summary>
		/// Steps that read the particle's flight run in one list with the velocity, after the others; the engine's controllers don't
		/// keep the order they were added in.
		/// </summary>
		bool AddLateVelocity()
		{
			if ( lateInitializers.Count == 0 ) return false;
			var step = root.AddComponent<SourceParticleLocalVelocity>();
			step.Velocity = VectorRange( velocity.LocalMin, velocity.LocalMax );
			lateInitializers.Insert( 0, step );
			return true;
		}

		void FinishInitializers()
		{
			if ( colorFromControlPoint )
			{
				// Written each frame, it wins over the birth color and any fade; the tint carries the color itself.
				effect.Gradient = Color.White.WithAlpha( ColorValue( system, "color", Color.White ).a );
				colorFades.Clear();
				root.Tags.Add( ControlPointColorTag );
			}
			if ( lateInitializers.Count > 0 ) root.GetComponent<SourceParticleInitialization>( true ).Steps = [.. initializers, .. lateInitializers];
		}

		/// <returns>Whether it was one of these, and is done.</returns>
		bool ExtraOperator( string name, PcfFile.Element op )
		{
			switch ( name )
			{
				// CS:GO's branch: a SimpleSpline fade over a share of the life, from the initial alpha.
				case "alpha fade in simple" when loader.Host.HasFadedContent:
				case "alpha fade out simple" when loader.Host.HasFadedContent:
					var outward = name == "alpha fade out simple";
					var share = op.Number( outward ? "proportional fade out time" : "proportional fade in time", 0.25f );
					var simple = AlphaOperator<SourceParticleAlphaFade>();
					(simple.FadeOut, simple.Offset, simple.Duration, simple.Edge, simple.Proportional, simple.Ease) = (outward, 0, new( share, share ), 0, true, true);
					return true;
				case "movement max velocity" when loader.Host.HasFadedContent:
					root.AddComponent<SourceParticleMaxVelocity>().Maximum = op.Number( "Maximum Velocity" );
					return true;
				// Military Conflict: Vietnam's smoke and gas grenades (CS:GO's branch) copy control point 1 into the color, 0 to 255 in and out, so the point's
				// value is the color as it is. The game sets it from the grenade's own color, which reaches the effect as its tint.
				case "remap control point to vector" when loader.Host.HasFadedContent && (int)op.Number( "output field" ) == ColorField
					&& (int)op.Number( "input control point number" ) == 1 && op.Number( "input maximum" ) == op.Number( "output maximum" )
					&& op.Number( "input minimum" ) == op.Number( "output minimum" ) && op.Number( "input minimum" ) == 0:
					colorFromControlPoint = true;
					return true;
				default:
					return false;
			}
		}

		void ScaleEmission( PcfFile.Element op, ParticleEmitter emitter )
		{
			var point = (int)op.Number( "emission count scale control point", -1 );
			var scaled = Weather && point >= 0;
			// A map can turn its weather down that far: Depot's embers are one a second, at half of the game's own amount.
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

		/// <returns>Whether it was one of these, and is done.</returns>
		bool ExtraRenderer( string name, PcfFile.Element op )
		{
			(bend, coloredShapes, drawsWhileVisible) = (null, null, false);
			if ( name != "Render lights" || !loader.Host.HasFadedContent ) return false;
			// CS:GO's branch: an explosion's flash, a dynamic light at each particle.
			var lights = root.AddComponent<SourceParticleLights>();
			lights.Primary = ColorValue( op, "Primary Color", Color.White );
			lights.Secondary = ColorValue( op, "Secondary Color", Color.White );
			lights.Exponent = (int)op.Number( "Exponent" );
			lights.Radius = new( op.Number( "Radius Min", 100 ), op.Number( "Radius Max", 100 ) );
			lights.Lifetime = op.Number( "Lifetime" );
			return true;
		}

		/// <summary>A Refract material's sprite is its normal map. Screen-space systems (drops on the lens) stay undrawn.</summary>
		bool TryRefractMaterial( string name, string material, out VmtFile source, out VmtParameters parameters, out SourceTexture normal )
		{
			if ( name != "render_rope" && !system.Boolean( "screen space effect" ) && loader.Host.RefractsParticles( loader.SourcePath ) )
				return loader.TryRefractMaterial( material, out source, out parameters, out normal, out bend );
			(source, parameters, normal) = (null, default, null);
			return false;
		}

		/// <summary>Military Conflict: Vietnam's flares, fires and fuses glow this way: drawn over the world while their point can be seen (the overlay layer).</summary>
		bool DrawsWhileVisible( PcfFile.Element op )
		{
			if ( !loader.Host.HasFadedContent || op.Number( "Visibility Proxy Input Control Point Number", -1 ) != 0 ) return false;
			root.AddComponent<SourceParticleVisibilityProxy>().Radius = op.Number( "Visibility Proxy Radius", 1 );
			return drawsWhileVisible = true;
		}

		/// <summary>Alpha from the first sequence, color from the second. Read from one, smoke takes on the fire pictures that share its sheet.</summary>
		void ColorShapes( string name, string material, VmtFile source, VmtParameters parameters, SourceTexture sourceTexture )
		{
			if ( !loader.Host.HasTwoPartSprites || name != "render_animated_sprites" || !source.ShaderName.Equals( "SpriteCard", StringComparison.OrdinalIgnoreCase )
				|| !parameters.Boolean( "$dualsequence" ) || parameters.Integer( "$sequence_blend_mode", 0 ) != 1 ) return;
			var last = sourceTexture.Sheet.Sequences.Length - 1;
			var firstColor = Math.Clamp( secondSequences.First, 0, last );
			(coloredShapes, var pairs) = sourceTexture.GetColoredShapes( $"source1/{loader.Host.Ident}/{material}", (sequenceMin, sequenceMax),
				(firstColor, Math.Clamp( secondSequences.Last, firstColor, last )) );
			effect.SequenceId = new ParticleFloat( 0, pairs - 0.001f );
		}

		/// <summary>
		/// Source's Refract draws only the scene behind the sprite, bent by its normal map; the sprite's own artwork is kept invisible. Its
		/// $refractamount is a share of the screen, the engine's strength a number of pixels: this takes a screen 1080 pixels high. Its sign,
		/// which only turns the bend around, is dropped.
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

		void FinishSprite( ParticleSpriteRenderer renderer, VmtParameters parameters, bool trail )
		{
			if ( bend is not null ) effect.Tint = effect.Tint.WithAlpha( 0 );

			if ( renderer.Additive && !drawsWhileVisible && loader.Host.SortsGlowingSprites )
			{
				renderer.Additive = false;
				root.AddComponent<SourceParticleSortedGlow>();
			}

			// Of the materials, only SpriteCard has these. Its defaults for the fade are past anything but a sprite the eye is inside of.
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
