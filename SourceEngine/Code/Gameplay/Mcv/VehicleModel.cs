using System;
using Sandbox.ModelEditor.Nodes;
using Source1.Mcv;

namespace Source1;

/// <summary>Puts a vehicle's pieces together as one model that can be driven.</summary>
internal sealed class VehicleModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildVehicle( Host, shape, Path );
}

internal sealed partial class SourceModelBuilder
{
	private sealed record VehicleMesh( Material Material, SkinnedVertex[] Vertices, int[] Indices );

	/// <summary>
	/// The game's vehicles only ever stand there, so their models have no bones. But a wheel touches nothing else, so each is a patch
	/// of triangles by itself, and what lies wholly in the space of a wheel is what turns with it.
	/// </summary>
	internal static Model BuildVehicle( SourceGameMount mount, VehicleShape shape, string name )
	{
		var builder = Model.Builder.WithName( name );
		var bones = shape.Bones;
		builder.AddBones( bones.Select( bone => new ModelBuilder.Bone( bone.Name, bone.Parent, bone.Rest.Position, bone.Rest.Rotation ) ).ToArray() );
		var rounds = shape.Rounds.Select( round => (Round: round, Bone: (byte)Array.FindIndex( bones, bone => bone.Name == round.Bone )) ).ToArray();

		var meshes = new List<VehicleMesh>();
		var hulls = new List<Vector3[]>();
		string surface = null;
		foreach ( var piece in shape.Pieces )
		{
			var source = mount.ReadSourceModel( piece.Path );
			var place = new Transform( shape.Offset, Rotation.FromYaw( piece.Yaw ) );
			var read = new SourceModelBuilder( mount, piece.Path ).ReadVehicleMeshes( source, place );
			SkinRounds( read, rounds );
			meshes.AddRange( read );
			if ( !piece.Solid || source.Source.Physics?.Solids.FirstOrDefault() is not { } solid ) continue;
			surface ??= solid.SurfaceProperty;
			hulls.AddRange( solid.Convexes.Select( convex => convex.Select( point => place.PointToWorld( point ) ).ToArray() ) );
		}
		if ( meshes.Count == 0 )
			throw new InvalidDataException( $"{name}: none of the vehicle's pieces has anything to show." );

		var bounds = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
		// The wheels hang lower than this when it is off the ground.
		bounds.Mins.z -= shape.WheelRadius;
		foreach ( var (material, vertices, indices) in meshes )
		{
			builder.AddTraceMesh( vertices.Select( vertex => vertex.position ).ToArray(), indices );
			var mesh = new Mesh( material ) { Bounds = bounds };
			mesh.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
			mesh.CreateIndexBuffer( indices.Length, indices );
			builder.AddMesh( mesh );
		}
		builder.WithViewBounds( bounds );

		// The wheels hold it up by themselves. What else is near the ground would catch on every bump.
		var body = builder.AddBody( shape.Mass, mount.GetSurface( surface, name ) );
		foreach ( var hull in hulls.Where( hull => !shape.Rounds.Any( round => round.Contains( BBox.FromPoints( hull ).Center ) ) ) )
			body.AddHull( hull.Select( point => point.WithZ( MathF.Max( point.z, shape.Clearance ) ) ).ToArray() );
		builder.WithMass( shape.Mass );
		AddEnd( builder, mount, shape );
		return builder.Create();
	}

	/// <summary>
	/// How it takes damage and what is left of it. The blast, and how much bullets and explosions count, are the same as for all the cars of the
	/// game that can be blown up. Those are scenery that nobody drives.
	/// </summary>
	private static void AddEnd( ModelBuilder builder, SourceGameMount mount, VehicleShape shape )
	{
		// One that is marked as explosive would go off at the first bump.
		builder.WithData( new ModelPropData { Health = shape.Health, Explosive = false, ExplosionDamage = 120, ExplosionRadius = 256 } );
		builder.WithData( new PropDamageModifiers { Bullet = 0.5f, Club = 1, Explosive = 5 } );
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

	/// <summary>The closest level of detail, with every bodygroup at its first choice.</summary>
	private List<VehicleMesh> ReadVehicleMeshes( SourceModel source, Transform place )
	{
		var (mdl, vtx, _) = source.Source;
		var materials = new MaterialSlots( this, mdl, vtx );
		var meshes = new List<VehicleMesh>();
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
		{
			if ( mdl.GetBodyPart( part ).NumModels == 0 ) continue;
			for ( var i = 0; i < mdl.GetModel( part, 0 ).NumMeshes; i++ )
			{
				var mesh = mdl.GetMesh( part, 0, i );
				if ( mesh.NumVertices == 0 ) continue;
				var indices = new int[vtx.GetIndexCount( part, 0, 0, i )];
				if ( indices.Length < 3 ) continue;
				vtx.GetIndices( part, 0, 0, i, indices );
				for ( var corner = 0; corner < indices.Length; corner += 3 )
					(indices[corner + 1], indices[corner + 2]) = (indices[corner + 2], indices[corner + 1]);

				var from = vtx.GetVertices( part, 0, 0, i );
				var tangents = vtx.GetTangents( part, 0, 0, i );
				var vertices = new SkinnedVertex[from.Length];
				for ( var v = 0; v < vertices.Length; v++ )
				{
					var tangent = tangents.IsEmpty ? default : tangents[v];
					vertices[v] = new SkinnedVertex( place.PointToWorld( from[v].Position ), place.Rotation * from[v].Normal,
						new Vector4( place.Rotation * new Vector3( tangent.x, tangent.y, tangent.z ), tangent.w ),
						new Vector2( from[v].TexCoordX, from[v].TexCoordY ), default, new Color32( 255, 0, 0, 0 ) );
				}
				meshes.Add( new( materials.Get( mesh.Material, 0 ), vertices, indices ) );
			}
		}
		return meshes;
	}

	/// <summary>Gives each patch of touching triangles to the round part whose space it is wholly in, if any.</summary>
	private static void SkinRounds( List<VehicleMesh> meshes, (VehicleShape.Round Round, byte Bone)[] rounds )
	{
		var ids = new Dictionary<Vector3, int>();
		var points = new List<Vector3>();
		var patch = new List<int>();
		int PatchOf( int point )
		{
			while ( patch[point] != point ) point = patch[point] = patch[patch[point]];
			return point;
		}

		var pointOf = meshes.Select( mesh => mesh.Vertices.Select( vertex =>
		{
			if ( ids.TryGetValue( vertex.position, out var id ) ) return id;
			ids.Add( vertex.position, id = points.Count );
			points.Add( vertex.position );
			patch.Add( id );
			return id;
		} ).ToArray() ).ToArray();
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var corner = 0; corner < meshes[i].Indices.Length; corner += 3 )
			{
				var first = PatchOf( pointOf[i][meshes[i].Indices[corner]] );
				patch[PatchOf( pointOf[i][meshes[i].Indices[corner + 1]] )] = first;
				patch[PatchOf( pointOf[i][meshes[i].Indices[corner + 2]] )] = first;
			}

		foreach ( var (round, bone) in rounds )
		{
			var outside = new HashSet<int>();
			for ( var point = 0; point < points.Count; point++ )
				if ( !round.Contains( points[point] ) ) outside.Add( PatchOf( point ) );
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var v = 0; v < pointOf[i].Length; v++ )
					if ( !outside.Contains( PatchOf( pointOf[i][v] ) ) ) meshes[i].Vertices[v].blendIndices = new Color32( bone, 0, 0, 0 );
		}
	}
}
