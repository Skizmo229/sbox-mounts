using Sandbox.Rendering;

namespace Source1.Mcv;

/// <summary>Draws the view through a gas mask over the finished picture. Its material refracts what is behind it.</summary>
[Hide]
public sealed class GasMaskOverlay : BasePostProcess<GasMaskOverlay>
{
	[Property] public Material Overlay { get; set; }

	public override void Render()
	{
		if ( !Overlay.IsValid() ) return;
		Blit( BlitMode.WithBackbuffer( Overlay, Stage.AfterPostProcess, 100 ), "MCV gas mask" );
	}
}
