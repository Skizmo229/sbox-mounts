namespace Source1.Mcv;

/// <summary>Makes the model of a crate with a weapon on it.</summary>
internal sealed class LoadoutCrateLoader( LoadoutCrate.Kind kind ) : ResourceLoader<SourceGameMount>
{
	internal const string CrateModelPath = "models/props_military/crate_a.mdl";

	protected override object Load() => SourceModelBuilder.BuildLoadoutCrate( Host, kind, Path );
}
