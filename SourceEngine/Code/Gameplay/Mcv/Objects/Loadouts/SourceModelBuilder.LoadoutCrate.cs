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
			// The weapon lies on its side with the magazine to the front, a little out of line with the crate. The first reading shows
			// how far it reaches in this position, and the second is in its place on the lid.
			var weaponRotation = Rotation.FromYaw( 186 ) * Rotation.FromAxis( Vector3.Left, 90 );
			var weaponPoints = new List<Vector3>();
			Read( weaponPath, weapon, new( Vector3.Zero, weaponRotation ), script.Skin, script.Parts, weaponPoints );
			var weaponBounds = BBox.FromPoints( weaponPoints );
			var onLid = crateBounds.Center.WithZ( crateBounds.Maxs.z ) - weaponBounds.Center.WithZ( weaponBounds.Mins.z );
			meshes.AddRange( Read( weaponPath, weapon, new( onLid, weaponRotation ), script.Skin, script.Parts, points ) );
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
