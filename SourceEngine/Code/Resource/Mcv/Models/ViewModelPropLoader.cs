namespace Source1;

/// <summary>
/// Makes a prop of a weapon's view model. The original is placed around the player's eye, has bounds as large as its animations reach, and
/// no collision. The prop is the same mesh at rest, centered, with bounds and collision that fit.
/// </summary>
internal sealed class ViewModelPropLoader( string fullPath ) : ResourceLoader<SourceGameMount>
{
	internal string ViewModelPath => fullPath;

	protected override object Load() =>
		new SourceModelBuilder( Host, fullPath ).BuildViewModelProp( Host.ReadSourceModel( fullPath ), FindWorldModelSolid(), Path );

	/// <summary>For its mass and its surface. Null if the weapon has no world model.</summary>
	PhyFile.Solid FindWorldModelSolid()
	{
		var world = Host.GetWeaponData( fullPath )?.Select( data => data.WorldModel )
			.FirstOrDefault( path => path is not null && Host.GetContentPath( path ) is not null );
		return world is null ? null : Host.ReadSourceModel( world ).Source.Physics?.Solids.FirstOrDefault();
	}
}
