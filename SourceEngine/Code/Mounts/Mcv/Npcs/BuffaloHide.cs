namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	Material _buffaloHide;
	readonly object _buffaloHideLock = new();

	/// <summary>
	/// The water buffalo's material with duller eyes. In the texture the eyes are plain black patches, and the only part that reflects, at
	/// 80%. With s&amp;box's sharp reflections they would look like mirrors. A wet eye reflects a few hundredths of the light, and more at
	/// a flat angle.
	/// </summary>
	/// <param name="name">Name of the material that is asked for.</param>
	/// <param name="hide">Set if it is the buffalo's.</param>
	partial void FindBuffaloHide( string name, ref Material hide )
	{
		if ( name != "buffalo" ) return;
		lock ( _buffaloHideLock )
		{
			// After the game is mounted again, a hide from before is still valid, but its textures no longer get sharper up close.
			if ( _buffaloHide is { IsValid: true } && GetMaterialSource( _buffaloHide ) is not null )
			{
				hide = _buffaloHide;
				return;
			}
			const string path = "materials/models/props_critters/buffalo";
			var bindings = new SourceMaterialOverrides();
			bindings.Vectors["g_vSourceEnvTint"] = new( 0.07f, 0.07f, 0.07f );
			// The ranges of the hide's highlight, which grow stronger toward the edge, also serve the reflection.
			bindings.Scalars["g_flSourceEnvFresnel"] = 1;
			bindings.Scalars["g_flSourceEnvRoughness"] = 0.12f;
			hide = _buffaloHide =
				CreateMaterialVariant( LoadContentMaterial( $"{path}.vmt" ), $"source1/{Ident}/{path}_eyes.vmat", bindings );
		}
	}
}
