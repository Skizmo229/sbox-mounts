using System;
using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>Builds the model of a soldier for the spawn menu's picture.</summary>
	internal sealed class SoldierPictureLoader( SoldierPicture picture ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => SourceModelBuilder.BuildSoldier( (MilitaryConflictVietnam)Host, picture, Path );
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>
		/// Puts a soldier, what they wear and their weapon together in one model that needs no animation. The soldier
		/// stands as in the first frame of the pose that they hold the weapon in. Everything else goes where the bones that
		/// it has in common with the soldier are.
		/// </summary>
		/// <param name="at">Where the soldier stands.</param>
		/// <param name="beside">The path and the place of a model that is in the picture too, or null.</param>
		internal static Model BuildSoldier( MilitaryConflictVietnam mount, SoldierPicture who, string name, Vector3 at = default,
			(string Path, Transform Place)? beside = null )
		{
			var section = who.Army.Section;
			var loadouts = mount.UsualLoadoutsOf( who.Army );
			var body = mount.ReadSourceModel( who.Face, animated: true );
			var weapon = mount.FindWeaponScript( null, null, null, $"weapon_{who.Weapon}" ) as ScriptWeapon;
			MdlFile.ImportedAnimation Clip( string hold ) => hold is null ? null : body.Animations?.Clips
				.FirstOrDefault( clip => clip.Name.Equals( $"{hold}_aim_idle", StringComparison.OrdinalIgnoreCase ) );
			// A frame has the model's own bones first, and behind those some that the animation places the
			// feet with, which aren't needed here.
			var pose = (Clip( weapon?.PlayerAnimationExtension ) ?? Clip( "rifle" ))?.ReadFrames().Frames is [var frame, ..]
				? frame[..body.Source.Mdl.Bones.Length] : null;

			var builder = Model.Builder.WithName( name );
			// The places of all vertices, for the size of the model.
			var bounds = new List<Vector3>();
			var meshes = new List<Mesh>();
			Transform[] bones = [.. GetBoneTransforms( body.Source.Mdl, pose ).Select( bone => bone.WithPosition( bone.Position + at ) )];
			// Where each of the soldier's bones is, by its name.
			var places = new Dictionary<string, Transform>( StringComparer.OrdinalIgnoreCase );
			for ( var i = 0; i < bones.Length; i++ ) places.TryAdd( body.Source.Mdl.GetBoneName( i ), bones[i] );

			var equipment = loadouts?.Equipment( section, who.Role, [$"weapon_{who.Weapon}", $"weapon_{who.Equipment}"], false ) ?? 0;
			Add( who.Face, body, bones, who.Uniform is null ? 0 : loadouts?.UniformSkin( section, who.Uniform ) ?? 0,
				part => part.Equals( "equipment", StringComparison.OrdinalIgnoreCase ) ? equipment : 0 );
			if ( who.Hat is not null && loadouts?.Hat( section, who.Hat ) is { } hat
				&& loadouts.HatSkin( section, who.Hat, who.Uniform ) is >= 0 and var skin ) Wear( hat, skin, _ => 0 );
			if ( weapon?.WorldModel is { } held )
				Wear( held, weapon.Skin, part => weapon.Parts.GetValueOrDefault( part ) );

			if ( beside is { } thing && mount.GetContentPath( thing.Path ) is not null )
			{
				var source = mount.ReadSourceModel( thing.Path );
				Add( thing.Path, source, RestPose( source, thing.Place ), 0, _ => 0 );
			}

			var space = BBox.FromPoints( bounds );
			// The soldier stands on their own feet, even if the soles reach a little below them.
			space.Mins.z = 0;
			// The spawn menu turns a model that is longer than it is wide, and the soldier would face sideways. So the box is made wider.
			if ( (space.Size.x - space.Size.y) / 2 + 1 is > 0 and var room )
			{
				space.Mins.y -= room;
				space.Maxs.y += room;
			}
			return Create( builder, meshes, space );

			// Adds a model that hangs on the soldier's bones, if the game has it.
			void Wear( string path, int skin, Func<string, int> choice )
			{
				if ( mount.GetContentPath( path ) is null ) return;
				var source = mount.ReadSourceModel( path );
				Add( path, source, MergeBones( source.Source.Mdl, places ), skin, choice );
			}

			void Add( string path, SourceModel source, Transform[] at, int skin, Func<string, int> choice ) =>
				meshes.AddRange( new SourceModelBuilder( mount, path ).ReadPosed( source, at, skin, choice, bounds ) );
		}

		/// <summary>
		/// Finds where the bones of a worn model go: to the wearer's bone of the same name, or else where they are
		/// at rest relative to their parent bone.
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
