using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Builds the models of a vehicle's guns out in the open, and of the missiles on a launcher.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>Builds the model of a gun out in the open, with what it stands on if that is in the same model of the game.</summary>
	internal static Model BuildMount( SourceGameMount mount, VehicleShape shape, MountShape gun, string name )
	{
		var meshes = ReadPiece( mount, shape, gun.Piece ?? shape.Pieces[0] ).Meshes;
		SkinGun( meshes, gun );
		if ( gun.Piece is null ) meshes = RemoveBody( meshes );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is no gun where it should be." );
		meshes =
		[
			.. meshes.Select( mesh => mesh.Filter( vertex => vertex.blendIndices.r != MountShape.MissileMarker ) )
				.Where( mesh => mesh.Indices.Length > 0 )
		];
		LevelGun( meshes, gun );
		BlendStrut( meshes, gun.Strut );
		meshes.AddRange( ReadAddedPieces( mount, shape, gun.ElevatingPieces, MountShape.ElevationBoneIndex, gun.Bones ) );
		meshes.AddRange( ReadAddedPieces( mount, shape, gun.TraversingPieces, MountShape.TraverseBoneIndex ) );
		// In the finished model, the gun points ahead.
		if ( gun.ModelYaw != 0 ) RotateParts( meshes, gun.Pivot, Rotation.FromYaw( -gun.ModelYaw ), bone => bone != 0 );

		var builder = Model.Builder.WithName( name );
		AddBones( builder, gun.Bones, meshes,
			MountShape.TraverseBone, MountShape.ElevationBone, MountShape.BarrelBone, MountShape.RodBone );
		// Room for the gun wherever it points.
		var rest = ComputeBounds( meshes );
		var reach = rest.Corners.Max( corner => (corner - gun.Pivot).WithZ( 0 ).Length );
		var bottom = GetLowestBound( rest.Mins.z, reach / 2 );
		AddDrawnMeshes( builder, meshes, ComputeTurningBounds( gun.Pivot, reach, bottom, rest.Maxs.z + reach ) );
		return builder.Create();
	}

	/// <summary>Builds the model of the first missile on a launcher, with the tip of its nose at the origin.</summary>
	internal static Model BuildMissile( SourceGameMount mount, VehicleShape shape, MountShape launcher, string name )
	{
		var meshes = ReadPiece( mount, shape, launcher.Piece ?? shape.Pieces[0] ).Meshes;
		SkinGun( meshes, launcher );
		LevelGun( meshes, launcher );
		var (missiles, tip) = (launcher.Missiles, launcher.Missiles.NoseTips[0]);
		meshes =
		[
			.. meshes.Select( mesh => mesh.Filter( vertex => vertex.blendIndices.r == MountShape.MissileMarker
				&& MathF.Abs( vertex.position.y - tip.y ) <= missiles.Box.Maxs.y ) )
				.Where( mesh => mesh.Indices.Length > 0 )
		];
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is no missile where it should be." );
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				vertices[v].position -= tip;
				vertices[v].blendIndices = default;
			}
		var builder = Model.Builder.WithName( name );
		AddBones( builder, [new( VehicleShape.BodyBone, null, Transform.Zero )], meshes, VehicleShape.BodyBone );
		AddDrawnMeshes( builder, meshes, ComputeBounds( meshes ) );
		return builder.Create();
	}

	/// <summary>
	/// Gives every part of a gun its bone, by the box around it in the game's model, and for a raised gun also by the box once it is level.
	/// </summary>
	private static void SkinGun( List<VehicleMesh> meshes, MountShape gun )
	{
		if ( gun.ModelPitch == 0 )
		{
			SkinIslands( meshes, gun.FindBoneIndex );
			return;
		}
		var islands = new MeshIslands( meshes );
		var raised = islands.ComputeBounds( meshes, _ => true );
		var level = new Dictionary<int, BBox>();
		for ( var i = 0; i < meshes.Count; i++ )
			foreach ( var v in meshes[i].Indices )
			{
				var (island, point) = (islands.GetIsland( i, v ), gun.GetLevelPosition( meshes[i].Vertices[v].position ));
				level[island] = level.TryGetValue( island, out var box ) ? box.AddPoint( point ) : new( point, point );
			}
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
			{
				var island = islands.GetIsland( i, v );
				var bone = raised.TryGetValue( island, out var box ) ? gun.FindBoneIndex( box, level[island] ) : (byte)0;
				meshes[i].Vertices[v].blendIndices = new Color32( bone, 0, 0, 0 );
			}
	}

	/// <summary>Brings a raised gun down level, with all that goes up and down with it. A rod under it stays as it is.</summary>
	private static void LevelGun( List<VehicleMesh> meshes, MountShape gun )
	{
		if ( gun.ModelPitch == 0 ) return;
		var rod = Array.FindIndex( gun.Bones, bone => bone.Name == MountShape.RodBone );
		RotateParts( meshes, gun.Trunnion, Rotation.FromPitch( gun.ModelPitch ),
			bone => bone >= MountShape.ElevationBoneIndex && bone != rod );
	}

	/// <summary>
	/// Has a strut stretch between the gun and what turns under it: the higher a part of it is, the more it goes along with the gun.
	/// </summary>
	private static void BlendStrut( List<VehicleMesh> meshes, BBox strut )
	{
		if ( strut.Size.z <= 0 ) return;
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				if ( !strut.Contains( vertices[v].position ) ) continue;
				vertices[v].blendIndices = new Color32( MountShape.ElevationBoneIndex, MountShape.TraverseBoneIndex, 0, 0 );
				vertices[v].blendWeights = CreateBlendWeights( (vertices[v].position.z - strut.Mins.z) / strut.Size.z );
			}
	}
}
