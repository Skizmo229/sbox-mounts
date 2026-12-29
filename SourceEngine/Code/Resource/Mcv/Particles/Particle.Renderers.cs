using System;

namespace Source1;

// Renderers and sprite materials.
internal sealed partial class SourceParticlePrefabLoader
{
	sealed partial class SystemImport
	{
		// Of the renderer that is being read
		/// <summary>If its sprites take shape and color from two pictures.</summary>
		Texture coloredShapes;
		/// <summary>Whether it is a glow drawn over the world.</summary>
		bool hasVisibilityProxy;

		/// <summary>"Render lights" is the flash of an explosion. False for a renderer that isn't handled here.</summary>
		bool TryExtraRenderer( string name, PcfFile.Element op )
		{
			(coloredShapes, hasVisibilityProxy) = (null, false);
			if ( !loader.Host.SupportsCsgoParticles ) return false;
			// Drops on the lens (screen-space systems) would hang in the world
			if ( loader.IsRefractMaterial( system.Text( "material" ) )
				&& (system.Boolean( "screen space effect" ) || !loader.Host.DrawsRefractParticles( loader.SourcePath )) )
			{
				Skip( op, "refraction" );
				return true;
			}
			if ( name != "Render lights" ) return false;
			var lights = root.AddComponent<SourceParticleLights>();
			lights.PrimaryColor = ColorValue( op, "Primary Color", Color.White );
			lights.SecondaryColor = ColorValue( op, "Secondary Color", Color.White );
			lights.Exponent = (int)op.Number( "Exponent" );
			lights.Radius = new( op.Number( "Radius Min", 100 ), op.Number( "Radius Max", 100 ) );
			lights.FadeOutDuration = op.Number( "Lifetime" );
			return true;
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

		/// <summary>Sorts glows among smoke, fades sprites that fill the screen, and makes raindrops bend the scene.</summary>
		void FinishSprite( ParticleSpriteRenderer renderer, VmtParameters parameters, bool trail )
		{
			// The engine draws nothing for a negative amount, which only turns the bend around
			if ( renderer.Refraction && loader.Host.SupportsCsgoParticles )
				root.GetComponent<SourceParticleRefraction>( true ).Amount = MathF.Abs( parameters.Float( "$refractamount", 2 ) );

			if ( renderer.Additive && !hasVisibilityProxy && loader.Host.SortsAdditiveSprites )
			{
				renderer.Additive = false;
				// A refracting sprite only bends the scene behind it and has no light of its own to add
				if ( !renderer.Refraction ) root.AddComponent<SourceParticleSortedGlow>();
			}

			// Only the SpriteCard shader has this fade. By default a sprite fades when the eye is inside it
			if ( spriteCard && !trail && loader.Host.FadesScreenFillingSprites )
				renderer.ApparentSizeFade = new( parameters.Float( "$startfadesize", 10 ), parameters.Float( "$endfadesize", 20 ) );
		}
	}
}
