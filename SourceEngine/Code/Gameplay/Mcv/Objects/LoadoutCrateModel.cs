using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>Makes one model of a crate and the weapon that lies on it.</summary>
	internal sealed class LoadoutCrateLoader( LoadoutCrate.Kind kind ) : ResourceLoader<SourceGameMount>
	{
		/// <summary>The game's model of the crate.</summary>
		internal const string Crate = "models/props_military/crate_a.mdl";

		protected override object Load() => SourceModelBuilder.BuildLoadoutCrate( Host, kind, Path );
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>Puts a crate and its weapon together in one model that doesn't move.</summary>
		internal static Model BuildLoadoutCrate( SourceGameMount mount, LoadoutCrate.Kind kind, string name )
		{
			const string path = LoadoutCrateLoader.Crate;
			var crate = mount.ReadSourceModel( path );
			// The model's origin is in the middle of the crate, and its stencils face backward. So the crate is
			// raised onto the ground and turned around.
			var points = new List<Vector3>();
			var meshes = Read( path, crate, new( Vector3.Up * 7, Rotation.FromYaw( 180 ) ), kind.Skin, null, points );
			var box = BBox.FromPoints( points );

			var script = mount.FindWeaponScript( null, null, null, kind.Weapon ) as ScriptWeapon;
			if ( script?.WorldModel is { } held && mount.GetContentPath( held ) is not null )
			{
				var weapon = mount.ReadSourceModel( held );
				// The weapon lies on its side with the magazine to the front, a little out of line with the crate.
				// It is read twice: first to find out how far it reaches in this position, and then in its place on the lid.
				var lying = Rotation.FromYaw( 186 ) * Rotation.FromAxis( Vector3.Left, 90 );
				var gun = new List<Vector3>();
				Read( held, weapon, new( Vector3.Zero, lying ), script.Skin, script.Parts, gun );
				var space = BBox.FromPoints( gun );
				var onLid = box.Center.WithZ( box.Maxs.z ) - space.Center.WithZ( space.Mins.z );
				meshes.AddRange( Read( held, weapon, new( onLid, lying ), script.Skin, script.Parts, points ) );
			}

			var builder = Model.Builder.WithName( name );
			var solid = crate.Source.Physics?.Solids.FirstOrDefault();
			var surface = mount.GetSurface( solid?.SurfaceProperty ?? crate.Source.Mdl.SurfaceProperty, path );
			builder.AddBody( solid?.Mass ?? 50, surface ).AddHull( [.. box.Corners] );
			return Create( builder, meshes, BBox.FromPoints( points ) );

			// Reads the meshes of a model at a place, and adds the places of its vertices to a list.
			List<Mesh> Read( string file, SourceModel source, Transform place, int skin, IReadOnlyDictionary<string, int> parts,
				List<Vector3> to )
			{
				var bones = GetBoneTransforms( source.Source.Mdl, null ).Select( bone => place.ToWorld( bone ) );
				var builder = new SourceModelBuilder( mount, file );
				return builder.ReadPosed( source, [.. bones], skin, part => parts?.GetValueOrDefault( part ) ?? 0, to );
			}
		}
	}
}
