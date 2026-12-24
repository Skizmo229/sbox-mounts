using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Builds a vehicle's guns out in the open, and the missiles on a launcher.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>Builds the model of a gun out in the open, with what it stands on if that is in the same model of the game.</summary>
	internal static Model BuildMount( SourceGameMount mount, VehicleShape shape, MountShape gun, string name )
	{
		var meshes = ReadPiece( mount, shape, gun.Piece ?? shape.Pieces[0] ).Meshes;
		SkinGun( meshes, gun );
		if ( gun.Piece is null ) meshes = WithoutBody( meshes );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is no gun where it should be." );
		meshes =
		[
			.. meshes.Select( mesh => mesh.Only( vertex => vertex.blendIndices.r != MountShape.Missile ) )
				.Where( mesh => mesh.Indices.Length > 0 )
		];
		Level( meshes, gun );
		BlendStrut( meshes, gun.Strut );
		meshes.AddRange( ReadAdded( mount, shape, gun.Added, MountShape.TiltNumber, gun.Bones ) );
		meshes.AddRange( ReadAdded( mount, shape, gun.AddedTurning, MountShape.TurnNumber ) );
		// Whatever turns points ahead in the finished model.
		if ( gun.Facing != 0 ) TurnParts( meshes, gun.Axis, Rotation.FromYaw( -gun.Facing ), bone => bone != 0 );

		var builder = Model.Builder.WithName( name );
		AddBones( builder, gun.Bones, meshes, MountShape.Turn, MountShape.Tilt, MountShape.Barrel, MountShape.Rod );
		// The bounds have room for the gun wherever it points.
		var rest = BoundsOf( meshes );
		var reach = rest.Corners.Max( corner => (corner - gun.Axis).WithZ( 0 ).Length );
		Draw( builder, meshes, Around( gun.Axis, reach, Low( rest.Mins.z, reach / 2 ), rest.Maxs.z + reach ) );
		return builder.Create();
	}

	/// <summary>Builds the model of the first missile on a launcher, with the tip of its nose at the origin.</summary>
	internal static Model BuildMissile( SourceGameMount mount, VehicleShape shape, MountShape launcher, string name )
	{
		var meshes = ReadPiece( mount, shape, launcher.Piece ?? shape.Pieces[0] ).Meshes;
		SkinGun( meshes, launcher );
		Level( meshes, launcher );
		var (missiles, tip) = (launcher.Missiles, launcher.Missiles.Tips[0]);
		meshes =
		[
			.. meshes.Select( mesh => mesh.Only( vertex => vertex.blendIndices.r == MountShape.Missile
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
		AddBones( builder, [new( VehicleShape.Body, null, Transform.Zero )], meshes, VehicleShape.Body );
		Draw( builder, meshes, BoundsOf( meshes ) );
		return builder.Create();
	}

	/// <summary>
	/// Gives every part of a gun its bone, by where it is in the game's model, and by where it is once the gun is level if that model has
	/// it raised.
	/// </summary>
	private static void SkinGun( List<VehicleMesh> meshes, MountShape gun )
	{
		if ( gun.Raised == 0 )
		{
			SkinPatches( meshes, gun.BoneOf );
			return;
		}
		var patches = new Patches( meshes );
		var raised = patches.Bounds( meshes, _ => true );
		var level = new Dictionary<int, BBox>();
		for ( var i = 0; i < meshes.Count; i++ )
			foreach ( var v in meshes[i].Indices )
			{
				var (patch, point) = (patches.Of( i, v ), gun.Levelled( meshes[i].Vertices[v].position ));
				level[patch] = level.TryGetValue( patch, out var box ) ? box.AddPoint( point ) : new( point, point );
			}
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
			{
				var patch = patches.Of( i, v );
				var bone = raised.TryGetValue( patch, out var box ) ? gun.BoneOf( box, level[patch] ) : (byte)0;
				meshes[i].Vertices[v].blendIndices = new Color32( bone, 0, 0, 0 );
			}
	}

	/// <summary>
	/// Brings a gun that the game's model has raised down level, with all that goes up and down with it. A rod under it stays as it is.
	/// </summary>
	private static void Level( List<VehicleMesh> meshes, MountShape gun )
	{
		if ( gun.Raised == 0 ) return;
		var rod = Array.FindIndex( gun.Bones, bone => bone.Name == MountShape.Rod );
		TurnParts( meshes, gun.Trunnion, Rotation.FromPitch( gun.Raised ), bone => bone >= MountShape.TiltNumber && bone != rod );
	}

	/// <summary>
	/// Has a strut stretch between the gun and what turns under it. The higher up a part of it is, the more it goes along with the gun.
	/// </summary>
	private static void BlendStrut( List<VehicleMesh> meshes, BBox strut )
	{
		if ( strut.Size.z <= 0 ) return;
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				if ( !strut.Contains( vertices[v].position ) ) continue;
				vertices[v].blendIndices = new Color32( MountShape.TiltNumber, MountShape.TurnNumber, 0, 0 );
				vertices[v].blendWeights = Blend( (vertices[v].position.z - strut.Mins.z) / strut.Size.z );
			}
	}
}
