using System;

namespace Source1;

// Renderers and sprite materials.
internal sealed partial class SourceParticlePrefabLoader
{
	sealed partial class SystemImport
	{
		// Of the renderer that is being read
		/// <summary>If it refracts.</summary>
		Texture refractNormal;
		/// <summary>If its sprites take shape and color from two pictures.</summary>
		Texture coloredShapes;
		/// <summary>Whether it is a glow drawn over the world.</summary>
		bool hasVisibilityProxy;

		/// <summary>"Render lights" is the flash of an explosion. False for any other renderer.</summary>
		bool TryExtraRenderer( string name, PcfFile.Element op )
		{
			(refractNormal, coloredShapes, hasVisibilityProxy) = (null, null, false);
			if ( name != "Render lights" || !loader.Host.SupportsCsgoParticles ) return false;
			var lights = root.AddComponent<SourceParticleLights>();
			lights.PrimaryColor = ColorValue( op, "Primary Color", Color.White );
			lights.SecondaryColor = ColorValue( op, "Secondary Color", Color.White );
			lights.Exponent = (int)op.Number( "Exponent" );
			lights.Radius = new( op.Number( "Radius Min", 100 ), op.Number( "Radius Max", 100 ) );
			lights.FadeOutDuration = op.Number( "Lifetime" );
			return true;
		}

		/// <summary>Screen-space systems, such as drops on the lens, aren't drawn.</summary>
		bool TryRefractMaterial( string name, string material, out VmtFile source, out VmtParameters parameters, out SourceTexture normal )
		{
			if ( name != "render_rope" && !system.Boolean( "screen space effect" )
				&& loader.Host.DrawsRefractParticles( loader.SourcePath ) )
				return loader.TryRefractMaterial( material, out source, out parameters, out normal, out refractNormal );
			(source, parameters, normal) = (null, default, null);
			return false;
		}

		/// <summary>
		/// Draws a glow over the world while its control point can be seen, as flares, fires and fuses of Military Conflict: Vietnam glow.
		/// False for any other renderer.
		/// </summary>
		bool TryAddVisibilityProxy( PcfFile.Element op )
		{
			if ( !loader.Host.SupportsCsgoParticles || op.Number( "Visibility Proxy Input Control Point Number", -1 ) != 0 ) return false;
			root.AddComponent<SourceParticleVisibilityProxy>().Radius = op.Number( "Visibility Proxy Radius", 1 );
			return hasVisibilityProxy = true;
		}

		/// <summary>
		/// Gives sprites the alpha of their first sequence and the color of their second. With only the first, smoke shows the fire that is
		/// on the same sheet.
		/// </summary>
		void ApplyColoredShapes( string name, string material, VmtFile source, VmtParameters parameters, SourceTexture sourceTexture )
		{
			if ( !loader.Host.SupportsDualSequenceSprites || name != "render_animated_sprites"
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
		/// Draws only the scene behind the sprite, bent by the normal map. $refractamount is a fraction of the screen and the engine's
		/// strength a number of pixels, so this takes a screen 1080 pixels high. A negative amount only turns the bend around.
		/// </summary>
		ParticleSpriteRenderer AddRefractRenderer( VmtParameters parameters )
		{
			const float ReferenceHeight = 1080;
			var renderer = root.AddComponent<ParticleSpriteRenderer>();
			renderer.Sprite = Sprite.FromTexture( refractNormal );
			renderer.Sprite.EmbeddedResource = new Sandbox.Resources.EmbeddedResource { ResourceCompiler = "embed" };
			renderer.Additive = false;
			renderer.NormalTexture = refractNormal;
			renderer.Refraction = true;
			renderer.RefractionStrength = MathF.Abs( parameters.Float( "$refractamount", 2 ) ) * ReferenceHeight;
			renderer.DepthFeather = parameters.DepthFeather( "refract" );
			renderer.FogStrength = parameters.Boolean( "$nofog" ) ? 0 : 1;
			return renderer;
		}

		/// <summary>Hides a refracting sprite itself, sorts glows among smoke, and limits the size on the screen.</summary>
		void FinishSprite( ParticleSpriteRenderer renderer, VmtParameters parameters, bool trail )
		{
			if ( refractNormal is not null ) effect.Tint = effect.Tint.WithAlpha( 0 );

			if ( renderer.Additive && !hasVisibilityProxy && loader.Host.SortsAdditiveSprites )
			{
				renderer.Additive = false;
				root.AddComponent<SourceParticleSortedGlow>();
			}

			// Only the SpriteCard shader has these limits. By default a sprite fades when the eye is inside it
			if ( spriteCard && !trail && loader.Host.LimitsSpriteScreenSize )
			{
				renderer.ApparentSizeFade = new( parameters.Float( "$startfadesize", 10 ), parameters.Float( "$endfadesize", 20 ) );
				var smallest = parameters.Float( "$minsize" );
				var largest = MathF.Max( smallest, parameters.Float( "$maxsize", 20 ) );
				if ( smallest > 0 || largest < 20 ) root.AddComponent<SourceParticleApparentSize>().Limits = new( smallest, largest );
			}
		}
	}
}
