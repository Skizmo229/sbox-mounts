using Source1.Mcv;

namespace Source1;

// The model of a crate with a weapon on it.
internal sealed partial class SourceModelBuilder
{
	internal static Model BuildLoadoutCrate( SourceGameMount mount, LoadoutCrate.Kind kind, string name )
	{
		const string path = LoadoutCrateLoader.CrateModelPath;
		var crate = mount.ReadSourceModel( path );
		// The model's origin is in the center of the crate, and its stencils face backward. So it is raised onto the ground and turned
		// around.
		var points = new List<Vector3>();
		var meshes = Read( path, crate, new( Vector3.Up * 7, Rotation.FromYaw( 180 ) ), kind.Skin, null, points );
		var crateBounds = BBox.FromPoints( points );

		var script = mount.FindWeaponScript( null, null, null, kind.WeaponName ) as WeaponScriptData;
		if ( script?.WorldModel is { } weaponPath && mount.GetContentPath( weaponPath ) is not null )
		{
			var weapon = mount.ReadSourceModel( weaponPath );
			// The first reading shows the weapon's shape, and the second is in its place on the lid.
			var weaponPoints = new List<Vector3>();
			Read( weaponPath, weapon, Transform.Zero, script.Skin, script.Parts, weaponPoints );
			meshes.AddRange( Read( weaponPath, weapon, CrateLid.FindRest( weaponPoints ), script.Skin, script.Parts, points ) );
		}

		var builder = Model.Builder.WithName( name );
		var solid = crate.Source.Physics?.Solids.FirstOrDefault();
		var surface = mount.GetSurface( solid?.SurfaceProperty ?? crate.Source.Mdl.SurfaceProperty, path );
		builder.AddBody( solid?.Mass ?? 50, surface ).AddHull( [.. crateBounds.Corners] );
		return CreateStillModel( builder, meshes, BBox.FromPoints( points ) );

		// Adds the positions of the vertices to a list.
		List<Mesh> Read( string file, SourceModel source, Transform place, int skin, IReadOnlyDictionary<string, int> parts,
			List<Vector3> positions )
		{
			var bones = GetBoneTransforms( source.Source.Mdl, null ).Select( bone => place.ToWorld( bone ) );
			return new SourceModelBuilder( mount, file )
				.ReadPosedMeshes( source, [.. bones], skin, part => parts?.GetValueOrDefault( part ) ?? 0, positions );
		}
	}
}
