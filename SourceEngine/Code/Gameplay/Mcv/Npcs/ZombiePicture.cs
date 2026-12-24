using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>
	/// The look of a zombie in the spawn menu's picture, where it isn't that of the game's model as the file has it. The flames of the
	/// burning ones are left out, because in a picture each would be on a black card.
	/// </summary>
	/// <param name="Name">The name of the zombie's prefab.</param>
	/// <param name="Skin">The number of the model's skin.</param>
	/// <param name="Flame">The choice of the model's part "flame" that has no flames.</param>
	internal sealed record ZombiePicture( string Name, string Model, int Skin, int Flame )
	{
		internal static readonly ZombiePicture[] All =
		[
			new( "zombie_napalm", "models/zombies/vc_zombie04.mdl", 0, 1 ),
			new( "zombie_hound_burning", "models/props_critters/zombie_dog.mdl", 2, 0 )
		];

		/// <summary>The path of the model that the mount makes for the picture.</summary>
		internal string Path => $"models/zombies/{Name}_picture";

		/// <summary>The model for the picture of a zombie, or the game's model for one without a special picture.</summary>
		internal static string ModelFor( string name, string model ) =>
			All.FirstOrDefault( picture => picture.Name == name )?.Path ?? model;

		/// <summary>Makes the model.</summary>
		internal sealed class Loader( ZombiePicture picture ) : ResourceLoader<SourceGameMount>
		{
			protected override object Load() => SourceModelBuilder.BuildZombiePicture( Host, picture, Path );
		}
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>Builds the model for the picture of a zombie.</summary>
		internal static Model BuildZombiePicture( SourceGameMount mount, ZombiePicture picture, string name )
		{
			var points = new List<Vector3>();
			var source = mount.ReadSourceModel( picture.Model );
			var meshes = new SourceModelBuilder( mount, picture.Model ).ReadPosed( source,
				RestPose( source, Transform.Zero ), picture.Skin, part => part == "flame" ? picture.Flame : 0, points );
			return Create( Model.Builder.WithName( name ), meshes, BBox.FromPoints( points ) );
		}
	}
}
