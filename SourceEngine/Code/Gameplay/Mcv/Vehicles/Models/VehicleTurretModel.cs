using System;
using Source1.Mcv;

namespace Source1;

/// <summary>
/// Builds the model of a vehicle's turret, with bones for the gun, its barrels, the roof gun, the hatch and the loading tray.
/// </summary>
internal sealed partial class SourceModelBuilder
{
	internal static Model BuildTurret( SourceGameMount mount, VehicleShape shape, string name )
	{
		var turret = shape.Turret;
		var meshes = turret.Pieces.SelectMany( piece => ReadPiece( mount, shape, piece ).Meshes ).ToList();
		var bones = turret.Bones;
		SkinTurret( turret, bones, meshes );
		if ( turret.RoofGun is not null )
		{
			// The game's lids are always shut, so they have no inside.
			meshes = [.. meshes.Select( mesh => AddBackFaces( mesh, IndexOfBone( bones, TurretShape.LidBone ) ) )];
			var roofGunBone = IndexOfBone( bones, TurretShape.RoofGunElevationBone );
			meshes.AddRange( ReadAddedPieces( mount, shape, turret.RoofGun.ElevatingPieces, roofGunBone, bones ) );
		}
		if ( turret.ModelPitch != 0 )
		{
			// Bring the raised gun down level.
			var gun = IndexOfBone( bones, TurretShape.ElevationBone );
			var barrel = IndexOfBone( bones, TurretShape.BarrelBone );
			var otherBarrel = IndexOfBone( bones, TurretShape.SecondBarrelBone );
			RotateParts( meshes, turret.Trunnion, Rotation.FromPitch( turret.ModelPitch ),
				bone => bone == gun || bone == barrel || bone == otherBarrel );
		}

		var builder = Model.Builder.WithName( name );
		AddBones( builder, bones, meshes,
			TurretShape.TraverseBone,
			TurretShape.ElevationBone,
			TurretShape.BarrelBone,
			TurretShape.SecondBarrelBone,
			TurretShape.RoofGunElevationBone );
		// Room for the turret and its guns wherever they point.
		var rest = ComputeBounds( meshes );
		var reach = turret.Muzzle.x - turret.RingCenter.x + 10;
		var bottom = GetLowestBound( rest.Mins.z, reach / 4 );
		AddDrawnMeshes( builder, meshes, ComputeTurningBounds( turret.RingCenter, reach, bottom, rest.Maxs.z + reach / 2 ) );
		return builder.Create();
	}

	/// <summary>
	/// Gives every part of a turret its bone. What stretches between the turret and the gun is blended between the two: the nearer it is to
	/// the gun or its barrel, the more it goes along with that.
	/// </summary>
	private static void SkinTurret( TurretShape turret, VehicleShape.Bone[] bones, List<VehicleMesh> meshes )
	{
		var (turn, gun) = (IndexOfBone( bones, TurretShape.TraverseBone ), IndexOfBone( bones, TurretShape.ElevationBone ));
		var islands = new MeshIslands( meshes );
		var outsideCoaxialParts = turret.CoaxialParts.Select( islands.FindIslandsOutside ).ToArray();
		bool IsCoaxialPart( int island ) => outsideCoaxialParts.Any( outside => !outside.Contains( island ) );
		var boxes = islands.ComputeBounds( meshes, _ => true );
		var boneOfIsland = boxes.ToDictionary(
			part => part.Key,
			part => IndexOfBone( bones, turret.FindBoneName( part.Value, IsCoaxialPart( part.Key ) ) ) );

		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
			{
				ref var vertex = ref meshes[i].Vertices[v];
				var island = islands.GetIsland( i, v );
				// Vertices that are in no triangle have no bone in there.
				var bone = boneOfIsland.GetValueOrDefault( island, turn );
				vertex.blendIndices = new Color32( bone, turn, 0, 0 );
				if ( bone != gun ) continue;
				if ( turret.Strut is { } strut && strut.Contains( vertex.position )
					&& boxes.TryGetValue( island, out var islandBounds ) && strut.Contains( islandBounds ) )
					vertex.blendWeights = CreateBlendWeights( (vertex.position.z - islandBounds.Mins.z) / islandBounds.Size.z );
				else if ( !turret.HasPartBoxes && !IsCoaxialPart( island ) )
					vertex.blendWeights = CreateBlendWeights(
						(vertex.position.x - turret.Trunnion.x) / (turret.BarrelStartX - turret.Trunnion.x) );
			}
	}
}
