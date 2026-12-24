using System;
using Sandbox.Rendering;

namespace Source1.Mcv;

/// <summary>
/// Puts the world past the gun out of focus while the player looks through a scope. s&amp;box's own depth of field does the same with any
/// lens and at any distance. But it costs several times as much, and a sniper would pay that on every frame.
/// </summary>
[Title( "Source Scope Blur" ), Category( "Source Engine" )]
public sealed class ScopeBlur : BasePostProcess<ScopeBlur>
{
	/// <summary>How far a point spreads at the most, in pixels of a picture that is 1080 high.</summary>
	[Property] public float Radius { get; set; }
	/// <summary>The distance at which things start to get blurred, in units.</summary>
	[Property] public float FocalDistance { get; set; } = 60;
	/// <summary>How much farther away things are blurred the most, in units.</summary>
	[Property] public float FocusRange { get; set; } = 60;

	/// <summary>
	/// How far the picture for things that are only partly out of focus is blurred, as a share of the radius. It is mixed with a sharper
	/// and a softer one.
	/// </summary>
	const float Middle = 0.4f;
	static Material material;

	public override void Render()
	{
		if ( Radius <= 0 ) return;
		if ( material is not { IsValid: true, IsError: false } )
			material = Material.FromShader( "shaders/source1/mcv/scope_blur.shader" );
		if ( material is not { IsValid: true, IsError: false } ) return;

		var commands = new CommandList( "Source scope blur" );
		var attributes = commands.Attributes;
		attributes.GrabFrameTexture( "ScopeBlurScene" );
		attributes.Set( "ScopeBlurRadius", Radius );
		attributes.Set( "ScopeBlurFocus", new Vector2( FocalDistance, FocusRange ) );
		attributes.Set( "ScopeBlurMiddle", Middle );

		RenderTargetHandle Quarter( string name ) => commands.GetRenderTarget( name, 4,
			ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 1 );
		var gathered = Quarter( "Source scope blur gathered" );
		var across = Quarter( "Source scope blur across" );
		var middling = Quarter( "Source scope blur middling" );
		var blurred = Quarter( "Source scope blur" );
		void Draw( int pass, RenderTargetHandle to )
		{
			commands.SetRenderTarget( to );
			attributes.Set( "ScopeBlurPass", pass );
			commands.Blit( material );
		}

		// Blurs across and then down. A disc spreads its light by half its radius along each axis, so half the radius is the deviation.
		void Blur( RenderTargetHandle from, RenderTargetHandle across, RenderTargetHandle to, float deviation )
		{
			attributes.Set( "ScopeBlurDeviation", deviation );
			attributes.Set( "ScopeBlurInput", from.ColorTexture );
			Draw( 1, across );
			attributes.Set( "ScopeBlurInput", across.ColorTexture );
			Draw( 2, to );
		}

		Draw( 0, gathered );
		Blur( gathered, across, middling, Radius / 2 * Middle );
		Blur( middling, across, blurred, Radius / 2 * MathF.Sqrt( 1 - Middle * Middle ) );
		commands.ClearRenderTarget();
		attributes.Set( "ScopeBlurSlight", gathered.ColorTexture );
		attributes.Set( "ScopeBlurMiddling", middling.ColorTexture );
		attributes.Set( "ScopeBlurInput", blurred.ColorTexture );
		attributes.Set( "ScopeBlurPass", 3 );
		commands.Blit( material );
		commands.ReleaseRenderTarget( gathered );
		commands.ReleaseRenderTarget( across );
		commands.ReleaseRenderTarget( middling );
		commands.ReleaseRenderTarget( blurred );
		InsertCommandList( commands, Stage.AfterTransparent, 100, "Source scope blur" );
	}
}
