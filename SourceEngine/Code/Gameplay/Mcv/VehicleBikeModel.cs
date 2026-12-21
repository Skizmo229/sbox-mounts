using System;
using Sandbox.ModelEditor.Nodes;
using Source1.Mcv;

namespace Source1;

internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// A bike that can be ridden, from one model of the game that only ever stands there. What lies wholly in the space of a wheel turns with it, the
	/// handlebars and the fork turn about the steering head, and the cranks and pedals go round. A stand that is down is folded up, and a tyre that is
	/// only there below the body is made whole.
	/// </summary>
	internal static Model BuildBike( SourceGameMount mount, VehicleShape shape, string name )
	{
		var bike = shape.Bike;
		var builder = Model.Builder.WithName( name );
		var bones = bike.Bones( shape );
		byte Index( string bone ) => (byte)Array.FindIndex( bones, b => b.Name == bone );

		var (source, place, meshes) = ReadPiece( mount, shape, shape.Pieces[0] );
		// What is folded is marked by a number past every bone until it has been put where it goes.
		const byte Folded = 200;
		var pedals = bike.Pedals.Select( ( box, side ) => (Box: box, Bone: Index( BikeShape.PedalBone( side ) )) ).ToArray();
		SkinPatches( meshes, part =>
		{
			for ( var i = 0; i < bike.Folded.Length; i++ )
				if ( bike.Folded[i].Box.Contains( part ) ) return (byte)(Folded + i);
			foreach ( var (box, bone) in pedals )
				if ( box.Contains( part ) ) return bone;
			if ( bike.Cranks.Any( box => box.Contains( part ) ) ) return Index( BikeShape.CrankBone );
			return bike.Fork.Any( box => box.Contains( part ) ) ? Index( VehicleShape.Steering ) : (byte)0;
		} );
		Unfold( meshes, bike.Folded, Folded );
		meshes = CompleteTyres( meshes, shape );
		SkinRounds( meshes, new( meshes ), [(bike.Wheel( shape, true ), Index( BikeShape.FrontWheel )), (bike.Wheel( shape, false ), Index( BikeShape.RearWheel ))] );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: the bike has nothing to show." );

		var bounds = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
		// The wheels hang lower than this when it is off the ground.
		bounds.Mins.z -= shape.WheelRadius;
		AddBones( builder, bones, meshes, VehicleShape.Body, VehicleShape.Steering, BikeShape.FrontWheel, BikeShape.RearWheel );
		foreach ( var (_, vertices, indices) in meshes ) builder.AddTraceMesh( vertices.Select( vertex => vertex.position ).ToArray(), indices );
		Draw( builder, meshes, bounds );

		// The wheels hold it up by themselves, so nothing of them is solid, and nothing else reaches as low as they do.
		var wheels = new[] { true, false }.Select( isFront => bike.Wheel( shape, isFront ) with { HalfWidth = bike.HalfWidth + 2 } ).ToArray();
		var solid = source.Source.Physics?.Solids.FirstOrDefault();
		var hulls = solid?.Convexes.Select( convex => convex.Select( point => place.PointToWorld( point ) ).ToArray() ).ToList() ?? [];
		var body = builder.AddBody( shape.Mass, mount.GetSurface( solid?.SurfaceProperty, name ) );
		var added = 0;
		foreach ( var hull in hulls.Where( hull => !wheels.Any( round => round.Contains( BBox.FromPoints( hull ).Center ) ) ) )
		{
			var raised = hull.Select( point => point.WithZ( MathF.Max( point.z, shape.Clearance ) ) ).ToArray();
			if ( BBox.FromPoints( raised ).Size.z < 1 ) continue;
			AddConvex( body, raised );
			added++;
		}
		// Its frame, if the model has nothing solid of its own.
		if ( added == 0 )
		{
			var frame = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Where( vertex => vertex.blendIndices.r == 0 ).Select( vertex => vertex.position ) );
			AddConvex( body, [.. frame.Corners.Select( corner => corner.WithZ( MathF.Max( corner.z, shape.Clearance ) ) )] );
		}
		builder.WithMass( shape.Mass );

		builder.WithData( new ModelPropData { Health = shape.Health, Explosive = false, ExplosionDamage = bike.Blast, ExplosionRadius = bike.BlastRadius } );
		builder.WithData( new PropDamageModifiers { Bullet = shape.BulletDamage, Club = 1, Explosive = 5 } );
		var pieces = shape.Wreck.Select( ( fragment, i ) => new ModelBreakPiece
		{
			PieceName = $"piece_{i}",
			Model = mount.GetBreakModelPath( fragment.Path ),
			Offset = fragment.Position + shape.Offset,
			FadeTime = i == 0 ? 120 : 30,
			CollisionTags = ""
		} ).Where( piece => piece.Model is not null ).ToArray();
		if ( pieces.Length > 0 ) builder.WithData( pieces );
		return builder.Create();
	}

	/// <summary>Turns what is folded to where it goes for riding, and gives it to the body.</summary>
	private static void Unfold( List<VehicleMesh> meshes, BikeShape.Fold[] folds, byte first )
	{
		foreach ( var mesh in meshes )
			for ( var v = 0; v < mesh.Vertices.Length; v++ )
			{
				ref var vertex = ref mesh.Vertices[v];
				var i = vertex.blendIndices.r - first;
				if ( i < 0 || i >= folds.Length ) continue;
				var turn = Rotation.FromAxis( folds[i].Axis, folds[i].Degrees );
				vertex.position = folds[i].Pivot + turn * (vertex.position - folds[i].Pivot);
				vertex.normal = turn * vertex.normal;
				var tangent = turn * new Vector3( vertex.tangent.x, vertex.tangent.y, vertex.tangent.z );
				vertex.tangent = new Vector4( tangent, vertex.tangent.w );
				vertex.blendIndices = new Color32( 0, 0, 0, 0 );
			}
	}

	/// <summary>
	/// Of a tyre that the model only has below its body, as that is all that can be seen of the one that stands there, the lower part is there a second
	/// time, turned half round about its axle. Only what doesn't come over what is there already, so that nothing is drawn twice.
	/// </summary>
	private static List<VehicleMesh> CompleteTyres( List<VehicleMesh> meshes, VehicleShape shape )
	{
		var halves = shape.Bike.Halves;
		if ( halves.Length == 0 ) return meshes;
		var patches = new Patches( meshes );
		var bounds = patches.Bounds( meshes, _ => true ).Where( part => halves.Any( box => box.Contains( part.Value ) ) ).ToDictionary();
		var done = new List<VehicleMesh>();
		for ( var i = 0; i < meshes.Count; i++ )
		{
			var (vertices, indices) = (meshes[i].Vertices.ToList(), meshes[i].Indices.ToList());
			for ( var corner = 0; corner < meshes[i].Indices.Length; corner += 3 )
			{
				if ( !bounds.TryGetValue( patches.Of( i, meshes[i].Indices[corner] ), out var part ) ) continue;
				var triangle = meshes[i].Indices.Skip( corner ).Take( 3 ).Select( index => meshes[i].Vertices[index] ).ToArray();
				// About the axle that is nearer, which is as high above the ground as the tyre's radius.
				var hub = (MathF.Abs( part.Center.x - shape.FrontWheel.x ) < MathF.Abs( part.Center.x - shape.RearWheel.x ) ? shape.FrontWheel : shape.RearWheel).WithY( 0 );
				var middle = triangle.Aggregate( Vector3.Zero, ( sum, vertex ) => sum + vertex.position ) / 3;
				if ( middle.z >= 2 * hub.z - part.Maxs.z ) continue;
				foreach ( var vertex in triangle )
				{
					var turned = vertex;
					turned.position = new Vector3( 2 * hub.x - vertex.position.x, vertex.position.y, 2 * hub.z - vertex.position.z );
					turned.normal = new Vector3( -vertex.normal.x, vertex.normal.y, -vertex.normal.z );
					turned.tangent = new Vector4( -vertex.tangent.x, vertex.tangent.y, -vertex.tangent.z, vertex.tangent.w );
					indices.Add( vertices.Count );
					vertices.Add( turned );
				}
			}
			done.Add( meshes[i] with { Vertices = [.. vertices], Indices = [.. indices] } );
		}
		return done;
	}
}
