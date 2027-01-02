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
			var (ring, roofGun) =
				(IndexOfBone( bones, TurretShape.RoofGunTraverseBone ), IndexOfBone( bones, TurretShape.RoofGunElevationBone ));
			meshes.AddRange( ReadAddedPieces( mount, shape, turret.RoofGun.ElevatingPieces, roofGun, bones ) );
			meshes.AddRange( ReadAddedPieces( mount, shape, turret.RoofGun.TraversingPieces, ring ) );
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

		if ( turret.RoofGun?.Cover is not { } cover ) return;
		var coverIslands = boxes.Where( part => cover.Contains( part.Value ) ).Select( part => part.Key ).ToHashSet();
		StretchCover( meshes, ( mesh, v ) => coverIslands.Contains( islands.GetIsland( mesh, v ) ),
			IndexOfBone( bones, TurretShape.RoofGunTraverseBone ), IndexOfBone( bones, TurretShape.RoofGunElevationBone ) );
	}

	/// <summary>
	/// Has a canvas cover stretch between the ring of a roof gun and the gun: the nearer a point of it is to the gun, the more it goes up and
	/// down with that. Where the cover touches the gun, it stays there, and so does all that is near the ring.
	/// </summary>
	/// <param name="isCover">Whether a vertex is of the cover, by the numbers of its mesh and its own.</param>
	private static void StretchCover( List<VehicleMesh> meshes, Func<int, int, bool> isCover, byte ring, byte gun )
	{
		// How far from the ring the canvas is still tied to it, in inches.
		const float SeamWidth = 2.5f;
		// The triangles of everything that goes with a bone, without the cover itself.
		Triangle[] FindTriangles( byte bone ) =>
		[
			.. meshes.SelectMany( ( mesh, i ) => mesh.Indices.Chunk( 3 )
				.Where( corners => mesh.Vertices[corners[0]].blendIndices.r == bone && !isCover( i, corners[0] ) )
				.Select( corners => new Triangle( mesh.Vertices[corners[0]].position, mesh.Vertices[corners[1]].position,
					mesh.Vertices[corners[2]].position ) ) )
		];
		static float GetDistance( Vector3 point, Triangle[] triangles ) =>
			triangles.Min( triangle => triangle.ClosestPoint( point ).Distance( point ) );

		var (ringTriangles, gunTriangles) = (FindTriangles( ring ), FindTriangles( gun ));
		if ( ringTriangles.Length == 0 || gunTriangles.Length == 0 ) return;
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
			{
				if ( !isCover( i, v ) ) continue;
				ref var vertex = ref meshes[i].Vertices[v];
				var toRing = MathF.Max( GetDistance( vertex.position, ringTriangles ) - SeamWidth, 0 );
				var toGun = GetDistance( vertex.position, gunTriangles );
				vertex.blendIndices = new Color32( gun, ring, 0, 0 );
				vertex.blendWeights = CreateBlendWeights( toRing / MathF.Max( toRing + toGun, 0.001f ) );
			}
	}
}
