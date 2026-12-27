using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Builds the model of a bike that can be ridden from one of the game's, which are only scenery.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// Marks parts that have to be folded up for riding, until that is done: the number of the fold is added to this. It is past the index
	/// of every bone.
	/// </summary>
	private const byte FoldMarker = 200;

	/// <summary>
	/// Builds the model of a bike. The wheels turn, the handlebars and the fork turn about the steering head, and the cranks and pedals go
	/// around. A stand that is down is folded up, and a tire that the game's model only has the lower part of is completed.
	/// </summary>
	internal static Model BuildBike( SourceGameMount mount, VehicleShape shape, string name )
	{
		var bike = shape.Bike;
		var builder = Model.Builder.WithName( name );
		var bones = bike.BuildBones( shape );
		var (source, place, meshes) = ReadPiece( mount, shape, shape.Pieces[0] );
		SkinBike( bike, bones, meshes );
		ApplyFolds( meshes, bike.FoldedParts );
		meshes = CompleteTires( meshes, shape );
		SkinDiscs( meshes, new( meshes ),
		[
			(bike.WheelSpace( shape, true ), IndexOfBone( bones, BikeShape.FrontWheelBone )),
			(bike.WheelSpace( shape, false ), IndexOfBone( bones, BikeShape.RearWheelBone ))
		] );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: the bike has nothing to show." );

		var bounds = ComputeBounds( meshes );
		// Room for wheels that hang down while the bike is off the ground.
		bounds.Mins.z -= shape.WheelRadius;
		AddBones( builder, bones, meshes,
			VehicleShape.BodyBone, VehicleShape.SteeringWheelBone, BikeShape.FrontWheelBone, BikeShape.RearWheelBone );
		AddTraceMeshes( builder, meshes );
		AddDrawnMeshes( builder, meshes, bounds );
		var collision = new VehicleCollision();
		collision.Add( source, place );
		AddBikeCollision( builder, mount, shape, collision, meshes, name );
		builder.WithMass( shape.Mass );
		AddWreck( builder, mount, shape, bike.BlastDamage, bike.BlastRadius );
		return builder.Create();
	}

	/// <summary>Gives the pedals, the cranks, the handlebars and the fork their bones, and marks what has to be folded.</summary>
	private static void SkinBike( BikeShape bike, VehicleShape.Bone[] bones, List<VehicleMesh> meshes )
	{
		var pedals = bike.Pedals.Select( ( box, side ) => (Box: box, Bone: IndexOfBone( bones, BikeShape.PedalBone( side ) )) ).ToArray();
		SkinIslands( meshes, part =>
		{
			for ( var i = 0; i < bike.FoldedParts.Length; i++ )
				if ( bike.FoldedParts[i].Box.Contains( part ) ) return (byte)(FoldMarker + i);
			foreach ( var (box, bone) in pedals )
				if ( box.Contains( part ) ) return bone;
			if ( bike.Cranks.Any( box => box.Contains( part ) ) ) return IndexOfBone( bones, BikeShape.CrankBone );
			return bike.Fork.Any( box => box.Contains( part ) ) ? IndexOfBone( bones, VehicleShape.SteeringWheelBone ) : (byte)0;
		} );
	}

	/// <summary>
	/// Makes a bike solid. Its wheels hold it up by themselves, so they aren't solid, and nothing else reaches as low as they do.
	/// </summary>
	private static void AddBikeCollision(
		ModelBuilder builder, SourceGameMount mount, VehicleShape shape, VehicleCollision collision, List<VehicleMesh> meshes, string name )
	{
		var bike = shape.Bike;
		var wheels = new[] { true, false }
			.Select( isFront => bike.WheelSpace( shape, isFront ) with { HalfWidth = bike.WheelHalfWidth + 2 } )
			.ToArray();
		var body = builder.AddBody( shape.Mass, mount.GetSurface( collision.Surface, name ) );
		var isSolid = false;
		foreach ( var hull in collision.Hulls )
		{
			if ( wheels.Any( wheel => wheel.Contains( BBox.FromPoints( hull ).Center ) ) ) continue;
			var raised = hull.Select( point => point.WithZ( MathF.Max( point.z, shape.GroundClearance ) ) ).ToArray();
			if ( BBox.FromPoints( raised ).Size.z < 1 ) continue;
			AddConvexHull( body, raised );
			isSolid = true;
		}
		if ( isSolid ) return;

		// The game's model has no collision, so the box around the frame is solid.
		var frame = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices )
			.Where( vertex => vertex.blendIndices.r == 0 )
			.Select( vertex => vertex.position ) );
		AddConvexHull( body, [.. frame.Corners.Select( corner => corner.WithZ( MathF.Max( corner.z, shape.GroundClearance ) ) )] );
	}

	/// <summary>Turns what is marked to where it is while riding, and gives it to the body.</summary>
	private static void ApplyFolds( List<VehicleMesh> meshes, BikeShape.FoldedPart[] folds )
	{
		foreach ( var mesh in meshes )
			for ( var v = 0; v < mesh.Vertices.Length; v++ )
			{
				ref var vertex = ref mesh.Vertices[v];
				var i = vertex.blendIndices.r - FoldMarker;
				if ( i < 0 || i >= folds.Length ) continue;
				RotateVertex( ref vertex, folds[i].Pivot, Rotation.FromAxis( folds[i].Axis, folds[i].Degrees ) );
				vertex.blendIndices = new Color32( 0, 0, 0, 0 );
			}
	}

	/// <summary>
	/// Completes a tire of which the game's model only has the part below the body, as no more can be seen of a parked bike. The upper part
	/// is the lower one turned halfway around the axle, without what would overlap the part that is there already.
	/// </summary>
	private static List<VehicleMesh> CompleteTires( List<VehicleMesh> meshes, VehicleShape shape )
	{
		var halves = shape.Bike.HalfTires;
		if ( halves.Length == 0 ) return meshes;
		var islands = new MeshIslands( meshes );
		var tires = islands.ComputeBounds( meshes, _ => true )
			.Where( part => halves.Any( box => box.Contains( part.Value ) ) )
			.ToDictionary();
		var completed = new List<VehicleMesh>();
		for ( var i = 0; i < meshes.Count; i++ )
		{
			var mesh = meshes[i];
			var (vertices, indices) = (mesh.Vertices.ToList(), mesh.Indices.ToList());
			for ( var corner = 0; corner < mesh.Indices.Length; corner += 3 )
			{
				if ( !tires.TryGetValue( islands.GetIsland( i, mesh.Indices[corner] ), out var tire ) ) continue;
				var triangle = mesh.Indices.Skip( corner ).Take( 3 ).Select( index => mesh.Vertices[index] ).ToArray();
				// The tire belongs to the nearer axle, which is as high above the ground as the tire's radius.
				var isFront = MathF.Abs( tire.Center.x - shape.FrontWheel.x ) < MathF.Abs( tire.Center.x - shape.RearWheel.x );
				var hub = (isFront ? shape.FrontWheel : shape.RearWheel).WithY( 0 );
				var middle = triangle.Aggregate( Vector3.Zero, ( sum, vertex ) => sum + vertex.position ) / 3;
				if ( middle.z >= 2 * hub.z - tire.Maxs.z ) continue;
				foreach ( var vertex in triangle )
				{
					indices.Add( vertices.Count );
					vertices.Add( RotateHalfTurn( vertex, hub ) );
				}
			}
			completed.Add( mesh with { Vertices = [.. vertices], Indices = [.. indices] } );
		}
		return completed;
	}

	/// <summary>A vertex turned halfway around the axle through a wheel's center.</summary>
	private static SkinnedVertex RotateHalfTurn( SkinnedVertex vertex, Vector3 hub ) => vertex with
	{
		position = new Vector3( 2 * hub.x - vertex.position.x, vertex.position.y, 2 * hub.z - vertex.position.z ),
		normal = new Vector3( -vertex.normal.x, vertex.normal.y, -vertex.normal.z ),
		tangent = new Vector4( -vertex.tangent.x, vertex.tangent.y, -vertex.tangent.z, vertex.tangent.w )
	};
}
