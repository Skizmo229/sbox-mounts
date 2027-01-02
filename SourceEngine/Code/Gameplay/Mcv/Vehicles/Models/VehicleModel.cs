using System;
using Sandbox.ModelEditor.Nodes;
using Source1.Mcv;

namespace Source1;

/// <summary>
/// Builds the body of a vehicle as one model, with its wheels, its collision and its wreck. All of these files work on the same
/// <see cref="VehicleMesh"/>es: the pieces are read, each vertex gets the bone of the part that it belongs to, and the result is put into a
/// <see cref="ModelBuilder"/>.
/// </summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// Builds the body of a vehicle. Tracks, turret, guns and other parts that move by themselves have models of their own.
	/// </summary>
	internal static Model BuildVehicle( SourceGameMount mount, VehicleShape shape, string name )
	{
		if ( shape.Bike is not null ) return BuildBike( mount, shape, name );
		var builder = Model.Builder.WithName( name );
		var bones = shape.Bones;
		var discs = shape.Discs.Select( disc => (Round: disc, Bone: IndexOfBone( bones, disc.Bone )) ).ToArray();

		var meshes = new List<VehicleMesh>();
		// The body with all parts that have models of their own. A click on any of them in the editor should pick this model.
		var whole = new List<VehicleMesh>();
		var collision = new VehicleCollision();
		foreach ( var piece in shape.Pieces )
		{
			var (source, place, read) = ReadPiece( mount, shape, piece );
			whole.AddRange( read );
			var isBody = piece == shape.Pieces[0];
			if ( isBody ) read = RemoveMovingParts( shape, read );
			meshes.AddRange( SkinRunningGear( shape, read, discs, isBody, name ) );
			if ( piece.IsSolid ) collision.Add( source, place );
		}
		ReadMounts( mount, shape, whole, collision );
		collision.Hulls.RemoveAll( hull => shape.IsExcludedOrMoving( BBox.FromPoints( hull ) ) );
		if ( meshes.Count == 0 )
			throw new InvalidDataException( $"{name}: none of the vehicle's pieces has anything to show." );

		var bounds = ComputeBounds( meshes );
		// Room for wheels that hang down while the vehicle is off the ground.
		bounds.Mins.z -= shape.WheelRadius;
		// The wheels of a trailer hardly do, and the spades of a towed gun are in the ground.
		if ( shape.Trailer is not null ) bounds.Mins.z = -3;
		ReadTracksAndTurret( mount, shape, whole );
		if ( shape.Paint is { Panels.Length: > 0 } paint ) meshes = SeparatePanels( mount, meshes, paint );
		AddBones( builder, bones, meshes, VehicleShape.BodyBone );
		AddTraceMeshes( builder, whole );
		AddDrawnMeshes( builder, meshes, bounds );
		AddCollision( builder, mount, shape, collision, name );
		builder.WithMass( shape.Mass );
		AddWreck( builder, mount, shape, blastDamage: 120, blastRadius: 256 );
		return builder.Create();
	}

	/// <summary>Takes everything out of the body that has a model of its own, except for the tracks.</summary>
	private static List<VehicleMesh> RemoveMovingParts( VehicleShape shape, List<VehicleMesh> meshes )
	{
		foreach ( var gun in shape.Mounts.Where( gun => gun.Piece is null ) )
		{
			SkinGun( meshes, gun );
			meshes = KeepBody( meshes );
		}
		if ( shape.Spade is { } spade ) Remove( spade.FindBoneIndex );
		if ( shape.Cyclo is { } cycle ) Remove( cycle.FindBoneIndex );
		if ( shape.Trailer is { DrawbarPath: not null } trailer ) Remove( trailer.FindDrawbarBoneIndex );
		if ( shape.Trailer is { LegsPath: not null } legs ) Remove( legs.FindLegBoneIndex );
		if ( shape.Lift is { } lift ) Remove( lift.FindBoneIndex );
		return meshes;

		void Remove( Func<BBox, byte> boneOf )
		{
			SkinIslands( meshes, boneOf );
			meshes = KeepBody( meshes );
		}
	}

	/// <summary>Takes tracks out of the body, or gives wheels and the steering wheel their bones.</summary>
	/// <param name="discs">The wheels and the steering wheel, with the indices of their bones.</param>
	/// <param name="isBody">Whether the meshes are of the vehicle's first piece.</param>
	/// <param name="name">Name of the model for errors.</param>
	/// <returns>What is left of the meshes.</returns>
	private static List<VehicleMesh> SkinRunningGear(
		VehicleShape shape, List<VehicleMesh> meshes, (VehicleShape.Disc Round, byte Bone)[] discs, bool isBody, string name )
	{
		if ( isBody && shape.Tracks is { Piece: null } )
		{
			SkinTracks( shape.Tracks, meshes, name );
			meshes = KeepBody( meshes );
			if ( discs.Length > 0 ) SkinDiscs( meshes, new( meshes ), discs );
			return meshes;
		}
		if ( isBody && shape.Tracks is { WheelsInBody: true } )
		{
			SkinWheels( shape.Tracks, meshes );
			return KeepBody( meshes );
		}
		SkinDiscs( meshes, new( meshes ), discs );
		return meshes;
	}

	/// <summary>Adds the guns out in the open to the whole vehicle, and what is solid of their mountings to the collision.</summary>
	private static void ReadMounts( SourceGameMount mount, VehicleShape shape, List<VehicleMesh> whole, VehicleCollision collision )
	{
		foreach ( var piece in shape.Mounts.Select( gun => gun.Piece ).OfType<VehicleShape.Piece>() )
		{
			var (source, place, read) = ReadPiece( mount, shape, piece );
			whole.AddRange( read );
			collision.Add( source, place, piece.IncludedBoxes );
		}
		var added = shape.Mounts
			.SelectMany( gun => gun.ElevatingPieces.Concat( gun.TraversingPieces ) )
			.Concat( shape.Turret?.RoofGun?.ElevatingPieces ?? [] );
		foreach ( var addedPiece in added ) whole.AddRange( ReadPiece( mount, shape, addedPiece ).Meshes );
	}

	/// <summary>Adds tracks and a turret that are in models of their own to the whole vehicle.</summary>
	private static void ReadTracksAndTurret( SourceGameMount mount, VehicleShape shape, List<VehicleMesh> whole )
	{
		foreach ( var belts in new[] { shape.Tracks?.Piece, shape.Tracks?.RightBeltPiece }.OfType<VehicleShape.Piece>() )
			whole.AddRange( ReadPiece( mount, shape, belts ).Meshes );
		foreach ( var piece in shape.Turret?.Pieces ?? [] ) whole.AddRange( ReadPiece( mount, shape, piece ).Meshes );
	}

	/// <summary>
	/// Adds how a vehicle takes damage, and what is left of it. The factors for bullets and explosions are those of all the cars of the
	/// game that can be blown up. Those are scenery that nobody drives.
	/// </summary>
	/// <param name="blastDamage">Damage of the vehicle's own explosion. The game's cars have 120.</param>
	/// <param name="blastRadius">Radius of that explosion in inches. The game's cars have 256.</param>
	private static void AddWreck( ModelBuilder builder, SourceGameMount mount, VehicleShape shape, float blastDamage, float blastRadius )
	{
		builder.WithData( new ModelPropData
		{
			Health = shape.Health,
			// An explosive prop would go off at the first bump.
			Explosive = false,
			ExplosionDamage = blastDamage,
			ExplosionRadius = blastRadius
		} );
		builder.WithData( new PropDamageModifiers { Bullet = shape.BulletDamageScale, Club = 1, Explosive = 5 } );
		var pieces = shape.Wreck.Select( ( fragment, i ) => new ModelBreakPiece
		{
			PieceName = $"piece_{i}",
			Model = mount.GetBreakModelPath( fragment.Path ),
			Offset = fragment.Position + shape.Offset,
			FadeTime = i == 0 ? 120 : 30,
			CollisionTags = ""
		} ).Where( piece => piece.Model is not null ).ToArray();
		if ( pieces.Length > 0 ) builder.WithData( pieces );
	}
}
