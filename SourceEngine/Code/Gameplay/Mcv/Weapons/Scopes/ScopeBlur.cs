using System;
using Sandbox.Rendering;

namespace Source1.Mcv;

/// <summary>
/// Puts the world past the gun out of focus while the player looks through a scope. The depth of field in s&amp;box could do it too, but it
/// works for any lens and distance and costs several times as much, on every frame of a sniper's.
/// </summary>
[Title( "Source Scope Blur" ), Category( "Source Engine" )]
public sealed class ScopeBlur : BasePostProcess<ScopeBlur>
{
	/// <summary>Largest radius of a blurred point, in pixels of a picture that is 1080 high.</summary>
	[Property] public float Radius { get; set; }
	/// <summary>Distance at which the blur starts, in inches.</summary>
	[Property] public float FocalDistance { get; set; } = 60;
	/// <summary>Inches from there to where the blur is strongest.</summary>
	[Property] public float FocusRange { get; set; } = 60;

	/// <summary>Blur of things that are partly out of focus, as a share of the radius. The shader mixes the pictures.</summary>
	const float MiddleBlurScale = 0.4f;
	static Material _material;

	public override void Render()
	{
		if ( Radius <= 0 ) return;
		if ( _material is not { IsValid: true, IsError: false } )
			_material = Material.FromShader( "shaders/source1/mcv/scope_blur.shader" );
		if ( _material is not { IsValid: true, IsError: false } ) return;

		var commands = new CommandList( "Source scope blur" );
		var attributes = commands.Attributes;
		attributes.GrabFrameTexture( "ScopeBlurScene" );
		attributes.Set( "ScopeBlurRadius", Radius );
		attributes.Set( "ScopeBlurFocus", new Vector2( FocalDistance, FocusRange ) );
		attributes.Set( "ScopeBlurMiddle", MiddleBlurScale );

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
			commands.Blit( _material );
		}

		// First horizontally, then vertically. The variance of a disc along one axis is a quarter of its radius squared, so the deviation
		// is half the radius.
		void Blur( RenderTargetHandle from, RenderTargetHandle across, RenderTargetHandle to, float deviation )
		{
			attributes.Set( "ScopeBlurDeviation", deviation );
			attributes.Set( "ScopeBlurInput", from.ColorTexture );
			Draw( 1, across );
			attributes.Set( "ScopeBlurInput", across.ColorTexture );
			Draw( 2, to );
		}

		Draw( 0, gathered );
		Blur( gathered, across, middling, Radius / 2 * MiddleBlurScale );
		Blur( middling, across, blurred, Radius / 2 * MathF.Sqrt( 1 - MiddleBlurScale * MiddleBlurScale ) );
		commands.ClearRenderTarget();
		attributes.Set( "ScopeBlurSlight", gathered.ColorTexture );
		attributes.Set( "ScopeBlurMiddling", middling.ColorTexture );
		attributes.Set( "ScopeBlurInput", blurred.ColorTexture );
		attributes.Set( "ScopeBlurPass", 3 );
		commands.Blit( _material );
		commands.ReleaseRenderTarget( gathered );
		commands.ReleaseRenderTarget( across );
		commands.ReleaseRenderTarget( middling );
		commands.ReleaseRenderTarget( blurred );
		InsertCommandList( commands, Stage.AfterTransparent, 100, "Source scope blur" );
	}
}
