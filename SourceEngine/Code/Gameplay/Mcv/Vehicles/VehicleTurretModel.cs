using System;
using Source1.Mcv;

namespace Source1;

/// <summary>
/// Builds the turret of a vehicle, a model by itself. The gun, the barrel and the gun on the roof are patches of triangles of their own in
/// it, and each gets a bone at the point that it turns about.
/// </summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>Builds the model of a vehicle's turret.</summary>
	internal static Model BuildTurret( SourceGameMount mount, VehicleShape shape, string name )
	{
		var turret = shape.Turret;
		var meshes = turret.Pieces.SelectMany( piece => ReadPiece( mount, shape, piece ).Meshes ).ToList();
		var bones = turret.Bones;
		SkinTurret( turret, bones, meshes );
		if ( turret.Top is not null )
		{
			// The game's lids are always shut, so they have no inside.
			meshes = [.. meshes.Select( mesh => WithBack( mesh, NumberOf( bones, TurretShape.Lid ) ) )];
			meshes.AddRange( ReadAdded( mount, shape, turret.Top.Added, NumberOf( bones, TurretShape.TopGun ), bones ) );
		}
		if ( turret.Raised != 0 )
		{
			// A gun that the game's model has raised comes down level, with all that goes up and down with it.
			var gun = NumberOf( bones, TurretShape.Gun );
			var barrel = NumberOf( bones, TurretShape.Barrel );
			var otherBarrel = NumberOf( bones, TurretShape.OtherBarrel );
			TurnParts( meshes, turret.Trunnion, Rotation.FromPitch( turret.Raised ),
				bone => bone == gun || bone == barrel || bone == otherBarrel );
		}

		var builder = Model.Builder.WithName( name );
		AddBones( builder, bones, meshes,
			TurretShape.Turn, TurretShape.Gun, TurretShape.Barrel, TurretShape.OtherBarrel, TurretShape.TopGun );
		// The bounds have room for the turret and its guns wherever they point.
		var rest = BoundsOf( meshes );
		var reach = turret.Muzzle.x - turret.Ring.x + 10;
		Draw( builder, meshes, Around( turret.Ring, reach, Low( rest.Mins.z, reach / 4 ), rest.Maxs.z + reach / 2 ) );
		return builder.Create();
	}

	/// <summary>
	/// Gives every part of a turret its bone. What stretches between the turret and the gun is shared by the two: the nearer it is to the
	/// gun or its barrel, the more it goes along with that.
	/// </summary>
	private static void SkinTurret( TurretShape turret, VehicleShape.Bone[] bones, List<VehicleMesh> meshes )
	{
		var (turn, gun) = (NumberOf( bones, TurretShape.Turn ), NumberOf( bones, TurretShape.Gun ));
		var patches = new Patches( meshes );
		var outsides = turret.Beside.Select( patches.Outside ).ToArray();
		bool IsBeside( int patch ) => outsides.Any( outside => !outside.Contains( patch ) );
		var boxes = patches.Bounds( meshes, _ => true );
		var parts = boxes.ToDictionary(
			part => part.Key,
			part => NumberOf( bones, turret.BoneOf( part.Value, IsBeside( part.Key ) ) ) );

		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
			{
				ref var vertex = ref meshes[i].Vertices[v];
				var patch = patches.Of( i, v );
				// Some vertices are in no triangle at all.
				var bone = parts.GetValueOrDefault( patch, turn );
				vertex.blendIndices = new Color32( bone, turn, 0, 0 );
				if ( bone != gun ) continue;
				if ( turret.Strut is { } strut && strut.Contains( vertex.position )
					&& boxes.TryGetValue( patch, out var whole ) && strut.Contains( whole ) )
					vertex.blendWeights = Blend( (vertex.position.z - whole.Mins.z) / whole.Size.z );
				else if ( !turret.IsInBoxes && !IsBeside( patch ) )
					vertex.blendWeights = Blend( (vertex.position.x - turret.Trunnion.x) / (turret.Collar - turret.Trunnion.x) );
			}
	}
}
