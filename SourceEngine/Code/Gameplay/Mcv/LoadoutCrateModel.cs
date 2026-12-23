using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>Puts a crate and the weapon that lies on it together in one model.</summary>
	internal sealed class LoadoutCrateLoader( LoadoutCrate.Kind kind ) : ResourceLoader<SourceGameMount>
	{
		internal const string Crate = "models/props_military/crate_a.mdl";

		protected override object Load() => SourceModelBuilder.BuildLoadoutCrate( Host, kind, Path );
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		internal static Model BuildLoadoutCrate( SourceGameMount mount, LoadoutCrate.Kind kind, string name )
		{
			const string path = LoadoutCrateLoader.Crate;
			var crate = mount.ReadSourceModel( path );
			// Its file has it around its middle, with stencils that are to be read from behind.
			var points = new List<Vector3>();
			var meshes = Read( path, crate, new( Vector3.Up * 7, Rotation.FromYaw( 180 ) ), kind.Skin, null, points );
			var box = BBox.FromPoints( points );

			var script = mount.FindWeaponScript( null, null, null, kind.Weapon ) as ScriptWeapon;
			if ( script?.WorldModel is { } held && mount.GetContentPath( held ) is not null )
			{
				var weapon = mount.ReadSourceModel( held );
				// On its side with its magazine to the front, and not quite in line with the crate. Where that leaves it is only known once it has been read.
				var lying = Rotation.FromYaw( 186 ) * Rotation.FromAxis( Vector3.Left, 90 );
				var gun = new List<Vector3>();
				Read( held, weapon, new( Vector3.Zero, lying ), script.Skin, script.Parts, gun );
				var space = BBox.FromPoints( gun );
				meshes.AddRange( Read( held, weapon, new( box.Center.WithZ( box.Maxs.z ) - space.Center.WithZ( space.Mins.z ), lying ), script.Skin, script.Parts, points ) );
			}

			var builder = Model.Builder.WithName( name );
			var solid = crate.Source.Physics?.Solids.FirstOrDefault();
			builder.AddBody( solid?.Mass ?? 50, mount.GetSurface( solid?.SurfaceProperty ?? crate.Source.Mdl.SurfaceProperty, path ) ).AddHull( [.. box.Corners] );
			return Create( builder, meshes, BBox.FromPoints( points ) );

			List<Mesh> Read( string file, SourceModel source, Transform place, int skin, IReadOnlyDictionary<string, int> parts, List<Vector3> to ) =>
				new SourceModelBuilder( mount, file ).ReadPosed( source, [.. GetBoneTransforms( source.Source.Mdl, null ).Select( bone => place.ToWorld( bone ) )], skin, part => parts?.GetValueOrDefault( part ) ?? 0, to );
		}
	}
}
