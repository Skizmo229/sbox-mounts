using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>
	/// The model of a zombie or animal that its spawn menu picture is taken of. Many of the game's models hold their arms out or face
	/// sideways until an animation plays, so this one is posed.
	/// </summary>
	/// <param name="Name">The name of the creature's prefab.</param>
	/// <param name="Model">The path of the game's model.</param>
	internal sealed record CreaturePicture( string Name, string Model, string IdleClip )
	{
		/// <param name="name">The name of the creature's prefab.</param>
		internal static string GetModelPath( string name ) => $"models/creatures/{name}_picture";

		/// <summary>
		/// The clip whose first frame is the pose. In Havoc's idle clip, the machine gun on his forearm points straight up, and he would be
		/// small in the picture.
		/// </summary>
		internal string PoseClip => Name == "zombie_havoc" ? "attack_gun_loop" : IdleClip;
		internal int Skin => Name == "zombie_hound_burning" ? 2 : 0;
		/// <summary>The choice of body group "flame" without flames. In a picture, each flame would be on a black card.</summary>
		internal int FlameChoice => Name == "zombie_napalm" ? 1 : 0;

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
		internal static Model BuildCreaturePicture( SourceGameMount mount, CreaturePicture picture, string name )
		{
			var points = new List<Vector3>();
			var source = mount.ReadSourceModel( picture.Model, animated: true );
			var bones = ReadFirstFrame( source, picture.PoseClip ) is { } pose
				? GetBoneTransforms( source.Source.Mdl, pose ) : GetRestPose( source, Transform.Zero );
			var meshes = new SourceModelBuilder( mount, picture.Model ).ReadPosedMeshes( source, bones, picture.Skin,
				part => part == "flame" ? picture.FlameChoice : 0, points );
			var middle = FindOutlineCenter( points, ThumbnailView.Character.Yaw );
			return CreateStillModel( Model.Builder.WithName( name ), meshes, GetStandingBounds( BBox.FromPoints( points ), middle ) );
		}
	}
}
