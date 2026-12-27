namespace Source1;

// The tonemapping curves that a map picks.
internal sealed partial class SourcePostProcessing
{
	/// <summary>For a game with <see cref="SourceGameMount.ReadsTonemapCurves"/>.</summary>
	internal void ReadCurves()
	{
		foreach ( var (controller, settings) in Controllers )
			settings.ReadCurve( controller );
	}

	internal sealed partial class TonemapSettings
	{
		public Tonemapping.TonemappingMode Curve { get; private set; } = Tonemapping.TonemappingMode.Linear;
		/// <summary>Scales the exposed picture before the curve.</summary>
		public float CurveScale { get; private set; } = 1;

		internal void ReadCurve( MapEntity controller )
		{
			Curve = controller.Integer( "tonemapper", 1 ) switch
			{
				0 => Tonemapping.TonemappingMode.Linear,
				3 => Tonemapping.TonemappingMode.AgX,
				4 => Tonemapping.TonemappingMode.HableFilmic,
				_ => Tonemapping.TonemappingMode.ACES
			};
			var scale = controller.Number( "exposurescale", 1.8f );
			CurveScale = scale > 0 ? scale : 1;
		}
	}
}
