using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Builds the model of a bike that can be ridden from one of the game's, which only ever stands there.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// Marks what has to be put somewhere else for riding, until that is done: the number of the fold is added to this one. It is past the
	/// number of every bone.
	/// </summary>
	private const byte FirstFold = 200;

	/// <summary>
	/// Builds the model of a bike. What lies wholly in the space of a wheel turns with it, the handlebars and the fork turn about the
	/// steering head, and the cranks and pedals go around. A stand that is down is folded up, and a tire of which the game's model only has
	/// the part below the body is made whole.
	/// </summary>
	internal static Model BuildBike( SourceGameMount mount, VehicleShape shape, string name )
	{
		var bike = shape.Bike;
		var builder = Model.Builder.WithName( name );
		var bones = bike.Bones( shape );
		var (source, place, meshes) = ReadPiece( mount, shape, shape.Pieces[0] );
		SkinBike( bike, bones, meshes );
		Unfold( meshes, bike.Folded );
		meshes = CompleteTires( meshes, shape );
		SkinRounds( meshes, new( meshes ),
		[
			(bike.Wheel( shape, true ), NumberOf( bones, BikeShape.FrontWheel )),
			(bike.Wheel( shape, false ), NumberOf( bones, BikeShape.RearWheel ))
		] );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: the bike has nothing to show." );

		var bounds = BoundsOf( meshes );
		// The wheels hang lower than this while the bike is off the ground.
		bounds.Mins.z -= shape.WheelRadius;
		AddBones( builder, bones, meshes, VehicleShape.Body, VehicleShape.Steering, BikeShape.FrontWheel, BikeShape.RearWheel );
		AddTraceMeshes( builder, meshes );
		Draw( builder, meshes, bounds );
		var collision = new VehicleCollision();
		collision.Add( source, place );
		AddBikeCollision( builder, mount, shape, collision, meshes, name );
		builder.WithMass( shape.Mass );
		AddWreck( builder, mount, shape, bike.Blast, bike.BlastRadius );
		return builder.Create();
	}

	/// <summary>Gives the pedals, the cranks, the handlebars and the fork their bones, and marks what has to be unfolded.</summary>
	private static void SkinBike( BikeShape bike, VehicleShape.Bone[] bones, List<VehicleMesh> meshes )
	{
		var pedals = bike.Pedals.Select( ( box, side ) => (Box: box, Bone: NumberOf( bones, BikeShape.PedalBone( side ) )) ).ToArray();
		SkinPatches( meshes, part =>
		{
			for ( var i = 0; i < bike.Folded.Length; i++ )
				if ( bike.Folded[i].Box.Contains( part ) ) return (byte)(FirstFold + i);
			foreach ( var (box, bone) in pedals )
				if ( box.Contains( part ) ) return bone;
			if ( bike.Cranks.Any( box => box.Contains( part ) ) ) return NumberOf( bones, BikeShape.CrankBone );
			return bike.Fork.Any( box => box.Contains( part ) ) ? NumberOf( bones, VehicleShape.Steering ) : (byte)0;
		} );
	}

	/// <summary>
	/// Makes a bike solid. Its wheels hold it up by themselves, so nothing of them is solid, and nothing else reaches as low as they do.
	/// </summary>
	private static void AddBikeCollision(
		ModelBuilder builder, SourceGameMount mount, VehicleShape shape, VehicleCollision collision, List<VehicleMesh> meshes, string name )
	{
		var bike = shape.Bike;
		var wheels = new[] { true, false }
			.Select( isFront => bike.Wheel( shape, isFront ) with { HalfWidth = bike.HalfWidth + 2 } )
			.ToArray();
		var body = builder.AddBody( shape.Mass, mount.GetSurface( collision.Surface, name ) );
		var isSolid = false;
		foreach ( var hull in collision.Hulls )
		{
			if ( wheels.Any( round => round.Contains( BBox.FromPoints( hull ).Center ) ) ) continue;
			var raised = hull.Select( point => point.WithZ( MathF.Max( point.z, shape.Clearance ) ) ).ToArray();
			if ( BBox.FromPoints( raised ).Size.z < 1 ) continue;
			AddConvex( body, raised );
			isSolid = true;
		}
		if ( isSolid ) return;

		// The game's model has nothing solid of its own, so the box around the frame is.
		var frame = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices )
			.Where( vertex => vertex.blendIndices.r == 0 )
			.Select( vertex => vertex.position ) );
		AddConvex( body, [.. frame.Corners.Select( corner => corner.WithZ( MathF.Max( corner.z, shape.Clearance ) ) )] );
	}

	/// <summary>Turns what is folded to where it goes for riding, and gives it to the body.</summary>
	private static void Unfold( List<VehicleMesh> meshes, BikeShape.Fold[] folds )
	{
		foreach ( var mesh in meshes )
			for ( var v = 0; v < mesh.Vertices.Length; v++ )
			{
				ref var vertex = ref mesh.Vertices[v];
				var i = vertex.blendIndices.r - FirstFold;
				if ( i < 0 || i >= folds.Length ) continue;
				TurnAbout( ref vertex, folds[i].Pivot, Rotation.FromAxis( folds[i].Axis, folds[i].Degrees ) );
				vertex.blendIndices = new Color32( 0, 0, 0, 0 );
			}
	}

	/// <summary>
	/// Adds the upper part of a tire of which the game's model only has the part below the body, as no more can be seen of one that stands
	/// there. It is the lower part turned halfway around the axle, without what would come over the part that is there already, so that
	/// nothing is drawn twice.
	/// </summary>
	private static List<VehicleMesh> CompleteTires( List<VehicleMesh> meshes, VehicleShape shape )
	{
		var halves = shape.Bike.Halves;
		if ( halves.Length == 0 ) return meshes;
		var patches = new Patches( meshes );
		var tires = patches.Bounds( meshes, _ => true )
			.Where( part => halves.Any( box => box.Contains( part.Value ) ) )
			.ToDictionary();
		var done = new List<VehicleMesh>();
		for ( var i = 0; i < meshes.Count; i++ )
		{
			var mesh = meshes[i];
			var (vertices, indices) = (mesh.Vertices.ToList(), mesh.Indices.ToList());
			for ( var corner = 0; corner < mesh.Indices.Length; corner += 3 )
			{
				if ( !tires.TryGetValue( patches.Of( i, mesh.Indices[corner] ), out var tire ) ) continue;
				var triangle = mesh.Indices.Skip( corner ).Take( 3 ).Select( index => mesh.Vertices[index] ).ToArray();
				// The tire belongs to the nearer axle, which is as high above the ground as the tire's radius.
				var isFront = MathF.Abs( tire.Center.x - shape.FrontWheel.x ) < MathF.Abs( tire.Center.x - shape.RearWheel.x );
				var hub = (isFront ? shape.FrontWheel : shape.RearWheel).WithY( 0 );
				var middle = triangle.Aggregate( Vector3.Zero, ( sum, vertex ) => sum + vertex.position ) / 3;
				if ( middle.z >= 2 * hub.z - tire.Maxs.z ) continue;
				foreach ( var vertex in triangle )
				{
					indices.Add( vertices.Count );
					vertices.Add( HalfwayAround( vertex, hub ) );
				}
			}
			done.Add( mesh with { Vertices = [.. vertices], Indices = [.. indices] } );
		}
		return done;
	}

	/// <summary>A vertex turned halfway around the axle through a wheel's center.</summary>
	private static SkinnedVertex HalfwayAround( SkinnedVertex vertex, Vector3 hub ) => vertex with
	{
		position = new Vector3( 2 * hub.x - vertex.position.x, vertex.position.y, 2 * hub.z - vertex.position.z ),
		normal = new Vector3( -vertex.normal.x, vertex.normal.y, -vertex.normal.z ),
		tangent = new Vector4( -vertex.tangent.x, vertex.tangent.y, -vertex.tangent.z, vertex.tangent.w )
	};
}
