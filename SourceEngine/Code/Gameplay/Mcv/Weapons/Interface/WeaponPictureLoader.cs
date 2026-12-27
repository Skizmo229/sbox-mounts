using System;
using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>
	/// Builds the model that the spawn menu shows for a weapon, in its thumbnail and while the weapon is being placed. Hidden parts are
	/// left out, because they would count for the size of the thumbnail. A pair is shown as two guns, a rifle grenade on its rifle, and
	/// binoculars for one kind of strike with an icon of it.
	/// </summary>
	internal sealed class WeaponPictureLoader( string name ) : ResourceLoader<SourceGameMount>
	{
		/// <param name="name">The weapon's name without "weapon_".</param>
		internal static string PathOf( string name ) => $"models/weapons/{name}_picture";

		protected override object Load() => SourceModelBuilder.BuildWeaponPicture( (MilitaryConflictVietnam)Host, name, Path );
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>See <see cref="WeaponPictureLoader"/>.</summary>
		/// <param name="weaponName">The weapon's name without "weapon_".</param>
		internal static Model BuildWeaponPicture( MilitaryConflictVietnam mount, string weaponName, string resourceName )
		{
			const string pair = "dual_";
			var isPair = weaponName.StartsWith( pair, StringComparison.Ordinal );
			// In the game's model of a pair, both guns are in the same place until a soldier holds them.
			var script = Script( isPair ? weaponName[pair.Length..] : weaponName ) ?? Script( weaponName );
			var (points, meshes) = (new List<Vector3>(), new List<Mesh>());
			Add( script.WorldModel, Transform.Zero, script.Skin, script.Parts );
			var gun = BBox.FromPoints( points );
			if ( !gun.Contains( Vector3.Zero ) )
			{
				// A gas mask is modeled at the height of a soldier's head. The engine counts the empty space down to the origin as part of
				// the model, which would make the mask tiny in its thumbnail.
				points.Clear();
				meshes.Clear();
				Add( script.WorldModel, new( -gun.Center ), script.Skin, script.Parts );
				gun = BBox.FromPoints( points );
			}
			if ( isPair )
			{
				// The second gun is behind the first one, higher and a little farther back.
				var other = new Vector3( gun.Size.x * -0.12f, gun.Size.y * -1.5f, gun.Size.z * 0.75f );
				Add( script.WorldModel, new( other ), script.Skin, script.Parts );
			}
			if ( mount.MuzzleGrenadeModel( weaponName ) is { } grenade )
			{
				// The muzzle is the frontmost part of the model.
				var tip = BBox.FromPoints( points.Where( point => point.x > gun.Maxs.x - 0.5f ) ).Center;
				var tail = BBox.FromPoints( PointsOf( grenade ) ).Mins.x;
				const float OverBarrel = 2.5f;
				Add( grenade, new( tip.WithX( gun.Maxs.x - tail - OverBarrel ) ), 0, null );
			}
			if ( mount.StrikeIconPath( weaponName ) is { } sign ) meshes.Add( Sign( sign ) );
			return CreateStillModel( Model.Builder.WithName( resourceName ), meshes, BBox.FromPoints( points ) );

			WeaponScriptData Script( string of ) => mount.FindWeaponScript( null, null, null, $"weapon_{of}" ) as WeaponScriptData;

			void Add( string path, Transform place, int skin, IReadOnlyDictionary<string, int> parts )
			{
				var source = mount.ReadSourceModel( path );
				meshes.AddRange( new SourceModelBuilder( mount, path )
					.ReadPosedMeshes( source, GetRestPose( source, place ), skin, part => parts?.GetValueOrDefault( part ) ?? 0, points ) );
			}

			List<Vector3> PointsOf( string path )
			{
				var found = new List<Vector3>();
				var source = mount.ReadSourceModel( path );
				new SourceModelBuilder( mount, path ).ReadPosedMeshes( source, GetRestPose( source, Transform.Zero ), 0, _ => 0, found );
				return found;
			}

			// A flat card with one of the game's icons, above the item and facing the thumbnail's camera.
			Mesh Sign( string file )
			{
				var view = Rotation.From( ThumbnailView.Item.Pitch, ThumbnailView.Item.Yaw, 0 );
				var half = gun.Size.Length * 0.27f;
				var middle = gun.Center.WithZ( gun.Maxs.z + half * 1.05f );
				Vector3[] corners = [.. new[] { (-1, 1), (-1, -1), (1, -1), (1, 1) }
					.Select( corner => middle + (view.Right * corner.Item1 + view.Up * corner.Item2) * half )];
				points.AddRange( corners );
				return CreateCard( mount, file, resourceName, corners, view );
			}
		}
	}
}
