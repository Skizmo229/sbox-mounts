using System;
using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>
	/// Makes the model of a weapon that the spawn menu's picture shows, and that the menu shows while the weapon is being placed. It has
	/// only the parts of the game's model that can be seen, so that the picture isn't made small by hidden ones. A pair of guns is two
	/// guns, a rifle grenade is on its rifle, and binoculars that call one kind of strike have a sign of it.
	/// </summary>
	internal sealed class WeaponPictureLoader( string name ) : ResourceLoader<SourceGameMount>
	{
		/// <summary>The path of the model, by the weapon's name without "weapon_".</summary>
		internal static string PathOf( string name ) => $"models/weapons/{name}_picture";

		protected override object Load() => SourceModelBuilder.BuildWeaponPicture( (MilitaryConflictVietnam)Host, name, Path );
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>Builds the model for the picture of a weapon.</summary>
		/// <param name="weapon">The weapon's name without "weapon_".</param>
		internal static Model BuildWeaponPicture( MilitaryConflictVietnam mount, string weapon, string name )
		{
			const string pair = "dual_";
			var isPair = weapon.StartsWith( pair, StringComparison.Ordinal );
			// The game's model of a pair has both guns in the same place until a soldier holds them.
			var script = Script( isPair ? weapon[pair.Length..] : weapon ) ?? Script( weapon );
			var (points, meshes) = (new List<Vector3>(), new List<Mesh>());
			Add( script.WorldModel, Transform.Zero, script.Skin, script.Parts );
			var gun = BBox.FromPoints( points );
			if ( !gun.Contains( Vector3.Zero ) )
			{
				// A gas mask is where the head of a soldier would be. The engine counts the empty space down to the origin as a part of the
				// model, and the mask would be tiny in the picture.
				points.Clear();
				meshes.Clear();
				Add( script.WorldModel, new( -gun.Center ), script.Skin, script.Parts );
				gun = BBox.FromPoints( points );
			}
			if ( isPair )
			{
				// The other gun is on the far side of the first one, up and a little back.
				var other = new Vector3( gun.Size.x * -0.12f, gun.Size.y * -1.5f, gun.Size.z * 0.75f );
				Add( script.WorldModel, new( other ), script.Skin, script.Parts );
			}
			if ( mount.GrenadeOnMuzzle( weapon ) is { } grenade )
			{
				// The barrel ends where the model reaches farthest ahead.
				var tip = BBox.FromPoints( points.Where( point => point.x > gun.Maxs.x - 0.5f ) ).Center;
				var tail = BBox.FromPoints( PointsOf( grenade ) ).Mins.x;
				const float OverBarrel = 2.5f;
				Add( grenade, new( tip.WithX( gun.Maxs.x - tail - OverBarrel ) ), 0, null );
			}
			if ( mount.StrikeSign( weapon ) is { } sign ) meshes.Add( Sign( sign ) );
			return Create( Model.Builder.WithName( name ), meshes, BBox.FromPoints( points ) );

			ScriptWeapon Script( string of ) => mount.FindWeaponScript( null, null, null, $"weapon_{of}" ) as ScriptWeapon;

			void Add( string path, Transform place, int skin, IReadOnlyDictionary<string, int> parts )
			{
				var source = mount.ReadSourceModel( path );
				meshes.AddRange( new SourceModelBuilder( mount, path )
					.ReadPosed( source, RestPose( source, place ), skin, part => parts?.GetValueOrDefault( part ) ?? 0, points ) );
			}

			List<Vector3> PointsOf( string path )
			{
				var found = new List<Vector3>();
				var source = mount.ReadSourceModel( path );
				new SourceModelBuilder( mount, path ).ReadPosed( source, RestPose( source, Transform.Zero ), 0, _ => 0, found );
				return found;
			}

			// A flat sign with one of the game's icons, above the item and toward the picture's camera
			Mesh Sign( string file )
			{
				var view = Rotation.From( MenuPicture.Thing.Pitch, MenuPicture.Thing.Yaw, 0 );
				var half = gun.Size.Length * 0.27f;
				var middle = gun.Center.WithZ( gun.Maxs.z + half * 1.05f );
				Vector3[] corners = [.. new[] { (-1, 1), (-1, -1), (1, -1), (1, 1) }
					.Select( corner => middle + (view.Right * corner.Item1 + view.Up * corner.Item2) * half )];
				points.AddRange( corners );
				return CreateCard( mount, file, name, corners, view );
			}
		}
	}
}
