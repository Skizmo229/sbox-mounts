using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>
	/// The model of a zombie or an animal in the spawn menu's picture. Many of the game's models stand with their arms held out or face
	/// sideways until an animation plays, so this one has the pose that the creature waits in.
	/// </summary>
	/// <param name="Name">The name of the creature's prefab.</param>
	/// <param name="Model">The path of the game's model.</param>
	/// <param name="Idle">The animation that the creature waits with.</param>
	internal sealed record CreaturePicture( string Name, string Model, string Idle )
	{
		/// <summary>The path of the model, by the name of the creature's prefab.</summary>
		internal static string PathOf( string name ) => $"models/creatures/{name}_picture";

		/// <summary>
		/// The animation whose first frame is the pose. Havoc, whose right forearm is a machine gun, levels it. While he waits, it points
		/// straight up, and he would be small beside it.
		/// </summary>
		internal string Animation => Name == "zombie_havoc" ? "attack_gun_loop" : Idle;
		/// <summary>The number of the model's skin.</summary>
		internal int Skin => Name == "zombie_hound_burning" ? 2 : 0;
		/// <summary>
		/// The choice of the model's part "flame" that has no flames. In a picture, each flame would be on a black card.
		/// </summary>
		internal int Flame => Name == "zombie_napalm" ? 1 : 0;

		/// <summary>Makes the model.</summary>
		internal sealed class Loader( CreaturePicture picture ) : ResourceLoader<SourceGameMount>
		{
			protected override object Load() => SourceModelBuilder.BuildCreaturePicture( Host, picture, Path );
		}
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>Builds the model for the picture of a zombie or an animal.</summary>
		internal static Model BuildCreaturePicture( SourceGameMount mount, CreaturePicture picture, string name )
		{
			var points = new List<Vector3>();
			var source = mount.ReadSourceModel( picture.Model, animated: true );
			var bones = FirstFrame( source, picture.Animation ) is { } pose
				? GetBoneTransforms( source.Source.Mdl, pose ) : RestPose( source, Transform.Zero );
			var meshes = new SourceModelBuilder( mount, picture.Model ).ReadPosed( source, bones, picture.Skin,
				part => part == "flame" ? picture.Flame : 0, points );
			var middle = Middle( points, MenuPicture.Being.Yaw );
			return Create( Model.Builder.WithName( name ), meshes, StandingSpace( BBox.FromPoints( points ), middle ) );
		}
	}
}
