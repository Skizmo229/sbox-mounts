using System;
using Source1.Mcv;

namespace Source1.Mcv
{
	internal sealed class SoldierPictureLoader( SoldierPicture picture ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => SourceModelBuilder.BuildSoldierPicture( (MilitaryConflictVietnam)Host, picture, Path );
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>
		/// Builds one still model of a soldier, their hat and their weapon, in the first frame of the clip for holding that weapon.
		/// </summary>
		/// <param name="position">Where the soldier stands.</param>
		/// <param name="beside">Another model to put in the picture, or null.</param>
		internal static Model BuildSoldierPicture( MilitaryConflictVietnam mount, SoldierPicture picture, string name,
			Vector3 position = default, (string Path, Transform Place)? beside = null )
		{
			var section = picture.Army.LoadoutSection;
			var loadouts = mount.GetDefaultLoadouts( picture.Army );
			var body = mount.ReadSourceModel( picture.Face, animated: true );
			var weapon = mount.FindWeaponScript( null, null, null, $"weapon_{picture.Weapon}" ) as WeaponScriptData;
			Transform[] Pose( string hold ) => ReadFirstFrame( body, $"{hold}_aim_idle" );
			var pose = Pose( weapon?.PlayerAnimationExtension ) ?? Pose( "rifle" );

			var builder = Model.Builder.WithName( name );
			// Positions of all vertices, for the bounds.
			var points = new List<Vector3>();
			var meshes = new List<Mesh>();
			Transform[] bones =
				[.. GetBoneTransforms( body.Source.Mdl, pose ).Select( bone => bone.WithPosition( bone.Position + position ) )];
			var boneTransforms = new Dictionary<string, Transform>( StringComparer.OrdinalIgnoreCase );
			for ( var i = 0; i < bones.Length; i++ ) boneTransforms.TryAdd( body.Source.Mdl.GetBoneName( i ), bones[i] );

			var equipment = loadouts?.GetEquipmentChoice( section, picture.Role,
				[$"weapon_{picture.Weapon}", $"weapon_{picture.Equipment}"], false ) ?? 0;
			Add( picture.Face, body, bones, picture.Uniform is null ? 0 : loadouts?.GetUniformSkin( section, picture.Uniform ) ?? 0,
				part => part.Equals( "equipment", StringComparison.OrdinalIgnoreCase ) ? equipment : 0 );
			if ( picture.Hat is not null && loadouts?.GetHatModel( section, picture.Hat ) is { } hat
				&& loadouts.GetHatSkin( section, picture.Hat, picture.Uniform ) is >= 0 and var skin ) Wear( hat, skin, _ => 0 );
			var person = BBox.FromPoints( points );
			if ( weapon?.WorldModel is { } held )
				Wear( held, weapon.Skin, part => weapon.Parts.GetValueOrDefault( part ) );

			if ( beside is { } extra && mount.GetContentPath( extra.Path ) is not null )
			{
				var source = mount.ReadSourceModel( extra.Path );
				Add( extra.Path, source, GetRestPose( source, extra.Place ), 0, _ => 0 );
			}

			// The bounds leave out the weapon, so that all soldiers are the same size in their pictures.
			var space = BBox.FromPoints( points );
			return CreateStillModel( builder, meshes, beside is null
				? GetStandingBounds( person, FindOutlineCenter( points, ThumbnailView.Character.Yaw ) )
				: GetStandingBounds( space, space.Center ) );

			// Adds a model that follows the soldier's bones, if the game has it.
			void Wear( string path, int skin, Func<string, int> choice )
			{
				if ( mount.GetContentPath( path ) is null ) return;
				var source = mount.ReadSourceModel( path );
				Add( path, source, MergeBones( source.Source.Mdl, boneTransforms ), skin, choice );
			}

			void Add( string path, SourceModel source, Transform[] position, int skin, Func<string, int> choice ) =>
				meshes.AddRange( new SourceModelBuilder( mount, path ).ReadPosedMeshes( source, position, skin, choice, points ) );
		}

		/// <summary>
		/// Where the bones of a worn model go: to the wearer's bone of the same name, or else to their rest pose relative to their parent.
		/// </summary>
		private static Transform[] MergeBones( MdlFile mdl, IReadOnlyDictionary<string, Transform> wearer )
		{
			var rest = GetBoneTransforms( mdl, null );
			var merged = new Transform[rest.Length];
			for ( var i = 0; i < rest.Length; i++ )
			{
				var parent = mdl.Bones[i].Parent;
				merged[i] = wearer.TryGetValue( mdl.GetBoneName( i ), out var place ) ? place
					: parent < 0 || parent >= i ? rest[i]
					: merged[parent].ToWorld( rest[parent].ToLocal( rest[i] ) );
			}
			return merged;
		}
	}
}
