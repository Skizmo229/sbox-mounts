using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Reads the game's models that a vehicle is made of, and puts meshes and bones into a finished one.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>The triangles of a vehicle that have the same material.</summary>
	private sealed record VehicleMesh( Material Material, SkinnedVertex[] Vertices, int[] Indices )
	{
		/// <summary>
		/// The triangles whose first corner is wanted. As a whole patch goes with one bone, that is all of a patch or nothing of it.
		/// </summary>
		public VehicleMesh Only( Func<SkinnedVertex, bool> wanted )
		{
			var place = new Dictionary<int, int>();
			var kept = new List<int>();
			for ( var corner = 0; corner < Indices.Length; corner += 3 )
			{
				if ( !wanted( Vertices[Indices[corner]] ) ) continue;
				for ( var i = corner; i < corner + 3; i++ )
				{
					if ( !place.TryGetValue( Indices[i], out var at ) ) place.Add( Indices[i], at = place.Count );
					kept.Add( at );
				}
			}
			var vertices = new SkinnedVertex[place.Count];
			foreach ( var (from, to) in place ) vertices[to] = Vertices[from];
			return this with { Vertices = vertices, Indices = kept.ToArray() };
		}
	}

	/// <summary>Reads one of the vehicle's pieces, and leaves out what the piece says isn't used.</summary>
	/// <returns>The game's model, its place on the vehicle, and its meshes at that place.</returns>
	private static (SourceModel Source, Transform Place, List<VehicleMesh> Meshes) ReadPiece(
		SourceGameMount mount, VehicleShape shape, VehicleShape.Piece piece )
	{
		var source = mount.ReadSourceModel( piece.Path );
		var place = PlaceOf( source, shape, piece );
		var meshes = new SourceModelBuilder( mount, piece.Path ).ReadVehicleMeshes( source, place, piece );
		var omitted = piece == shape.Pieces[0] ? [.. shape.Omitted, .. piece.Omitted ?? []] : piece.Omitted ?? [];
		if ( omitted.Length > 0 || piece.Only is not null )
		{
			bool IsLeftOut( BBox part ) =>
				omitted.Any( box => box.Contains( part ) ) || piece.Only?.Any( box => box.Contains( part ) ) == false;
			SkinPatches( meshes, part => IsLeftOut( part ) ? (byte)1 : (byte)0 );
			meshes = BodyOf( meshes );
		}
		return (source, place, meshes);
	}

	/// <summary>Where a piece goes on the vehicle, from the space of its file.</summary>
	private static Transform PlaceOf( SourceModel source, VehicleShape shape, VehicleShape.Piece piece )
	{
		// A place of its own was measured in the piece's file, before the loader turns the model ahead for whoever uses it as it is.
		if ( piece.At is { } at )
			return new Transform( at, piece.Turn?.ToRotation() ?? Rotation.FromYaw( piece.Yaw ), piece.Scale ?? Vector3.One );
		return new Transform( shape.Offset, Rotation.FromYaw( shape.Yaw + piece.Yaw ) ).ToWorld( GetPose( source ) );
	}

	/// <summary>
	/// How the model's own bone places it. Glass needs this: it is a physics prop, with a bone that can turn and move all of it.
	/// </summary>
	private static Transform GetPose( SourceModel source )
	{
		if ( source.ReferencePose is not [var bone, ..] ) return new( Vector3.Zero, source.BindHeading ?? Rotation.Identity );
		var bindPose = source.Source.Mdl.Bones[0].PoseToBone;
		return bone.ToWorld( new Transform(
			new Vector3( bindPose.M14, bindPose.M24, bindPose.M34 ),
			Rotation.LookAt(
				new Vector3( bindPose.M11, bindPose.M21, bindPose.M31 ),
				new Vector3( bindPose.M13, bindPose.M23, bindPose.M33 ) ) ) );
	}

	/// <summary>
	/// Reads the closest level of detail of a model, with every bodygroup at its first choice, and only what the piece has of the model.
	/// The second bone index of a vertex is the number of the belt's round that it is part of, counted from 1, or 0 for none.
	/// </summary>
	private List<VehicleMesh> ReadVehicleMeshes( SourceModel source, Transform place, VehicleShape.Piece piece )
	{
		var (mdl, vtx, _) = source.Source;
		var only = piece.Bones?.Select( bone => FindBone( mdl, bone, piece.Path ) ).ToHashSet();
		var belt = piece.Belt?.Select( bone => FindBone( mdl, bone, piece.Path ) ).ToList();
		Color32 MarksOf( int bone ) => new(
			(byte)(only is null || only.Contains( bone ) ? 0 : 1),
			(byte)((belt?.IndexOf( bone ) ?? -1) + 1),
			0,
			0 );
		bool IsLeftOut( int material ) => piece.Without is not null
			&& System.IO.Path.GetFileNameWithoutExtension( mdl.GetMaterialName( mdl.GetSkinMaterial( material, 0 ) ) )
				.Equals( piece.Without, StringComparison.OrdinalIgnoreCase );

		var materials = new MaterialSlots( this, mdl, vtx );
		var meshes = new List<VehicleMesh>();
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
		{
			if ( mdl.GetBodyPart( part ).NumModels == 0 ) continue;
			for ( var i = 0; i < mdl.GetModel( part, 0 ).NumMeshes; i++ )
			{
				var mesh = mdl.GetMesh( part, 0, i );
				if ( mesh.NumVertices == 0 || IsLeftOut( mesh.Material ) ) continue;
				if ( ReadIndices( vtx, part, i ) is not { } indices ) continue;
				var vertices = ReadVertices( vtx, part, i, place, MarksOf );
				var read = new VehicleMesh( materials.Get( mesh.Material, 0 ), vertices, indices );
				if ( only is not null ) read = read.Only( vertex => vertex.blendIndices.r == 0 );
				if ( read.Indices.Length > 0 ) meshes.Add( read );
			}
		}
		return meshes;
	}

	/// <summary>Number of a model's bone with that name.</summary>
	private static int FindBone( MdlFile mdl, string bone, string path )
	{
		for ( var i = 0; i < mdl.BoneCount; i++ )
			if ( string.Equals( mdl.GetBoneName( i ), bone, StringComparison.OrdinalIgnoreCase ) ) return i;
		throw new InvalidDataException( $"{path} has no bone {bone}." );
	}

	/// <summary>The corners of a mesh's triangles, in the opposite order to the game's, or null if it has none.</summary>
	private static int[] ReadIndices( VtxFile vtx, int bodyPart, int mesh )
	{
		var indices = new int[vtx.GetIndexCount( bodyPart, 0, 0, mesh )];
		if ( indices.Length < 3 ) return null;
		vtx.GetIndices( bodyPart, 0, 0, mesh, indices );
		for ( var corner = 0; corner < indices.Length; corner += 3 )
			(indices[corner + 1], indices[corner + 2]) = (indices[corner + 2], indices[corner + 1]);
		return indices;
	}

	/// <summary>The vertices of a mesh at their place on the vehicle.</summary>
	/// <param name="vtx">The file that has the mesh.</param>
	/// <param name="bodyPart">Number of the bodygroup that the mesh is in.</param>
	/// <param name="mesh">Number of the mesh in there.</param>
	/// <param name="place">Where the model goes on the vehicle.</param>
	/// <param name="marksOf">Says which bone indices a vertex gets, by the bone that it moves with in the game's model.</param>
	private static SkinnedVertex[] ReadVertices( VtxFile vtx, int bodyPart, int mesh, Transform place, Func<int, Color32> marksOf )
	{
		var from = vtx.GetVertices( bodyPart, 0, 0, mesh );
		var tangents = vtx.GetTangents( bodyPart, 0, 0, mesh );
		var vertices = new SkinnedVertex[from.Length];
		for ( var v = 0; v < vertices.Length; v++ )
		{
			var tangent = tangents.IsEmpty ? default : tangents[v];
			vertices[v] = new SkinnedVertex(
				place.PointToWorld( from[v].Position ),
				place.Rotation * from[v].Normal,
				TurnTangent( place.Rotation, tangent ),
				new Vector2( from[v].TexCoordX, from[v].TexCoordY ),
				marksOf( from[v].BoneWeights.Bone0 ),
				new Color32( 255, 0, 0, 0 ) );
		}
		return vertices;
	}

	/// <summary>Reads models that go with one bone. Only the rounds on their belts have bones of their own.</summary>
	/// <param name="mount">The game's mount.</param>
	/// <param name="shape">The vehicle that the models are on.</param>
	/// <param name="pieces">The models.</param>
	/// <param name="bone">Number of the bone that they go with.</param>
	/// <param name="bones">All bones, to look for those of the belts in. Without them, the rounds go with the rest.</param>
	private static IEnumerable<VehicleMesh> ReadAdded(
		SourceGameMount mount, VehicleShape shape, VehicleShape.Piece[] pieces, byte bone, VehicleShape.Bone[] bones = null )
	{
		for ( var i = 0; i < pieces.Length; i++ )
		{
			var firstRound = pieces[i].Belt is null || bones is null ? 0
				: Array.FindIndex( bones, other => other.Name == VehicleShape.BeltBone( i, 0 ) );
			// The clip that moves the belt is read ahead of time.
			if ( firstRound > 0 ) GunClip.Of( mount, pieces[i].Path, pieces[i].Belt );
			SkinnedVertex Skinned( SkinnedVertex vertex )
			{
				var isRound = firstRound > 0 && vertex.blendIndices.g > 0;
				vertex.blendIndices = new Color32( isRound ? (byte)(firstRound + vertex.blendIndices.g - 1) : bone, 0, 0, 0 );
				return vertex;
			}
			foreach ( var mesh in ReadPiece( mount, shape, pieces[i] ).Meshes )
				yield return mesh with { Vertices = [.. mesh.Vertices.Select( Skinned )] };
		}
	}

	/// <summary>Adds a second side to what goes with a bone, so that it can be seen from behind too.</summary>
	private static VehicleMesh WithBack( VehicleMesh mesh, byte bone )
	{
		var back = mesh.Only( vertex => vertex.blendIndices.r == bone );
		if ( back.Indices.Length == 0 ) return mesh;
		var vertices = back.Vertices.Select( vertex => vertex with
		{
			normal = -vertex.normal,
			tangent = new Vector4( vertex.tangent.x, vertex.tangent.y, vertex.tangent.z, -vertex.tangent.w )
		} );
		// The triangles go the other way around, and start after the vertices that the mesh has.
		var indices = back.Indices.Reverse().Select( index => index + mesh.Vertices.Length );
		return mesh with { Vertices = [.. mesh.Vertices, .. vertices], Indices = [.. mesh.Indices, .. indices] };
	}

	/// <summary>The box around all vertices of some meshes.</summary>
	private static BBox BoundsOf( List<VehicleMesh> meshes ) =>
		BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );

	/// <summary>A tangent after its vertex is turned. Its last number says which way the texture is mirrored, and stays.</summary>
	private static Vector4 TurnTangent( Rotation turn, Vector4 tangent ) =>
		new( turn * new Vector3( tangent.x, tangent.y, tangent.z ), tangent.w );

	/// <summary>Turns a vertex about a point.</summary>
	private static void TurnAbout( ref SkinnedVertex vertex, Vector3 center, Rotation turn )
	{
		vertex.position = center + turn * (vertex.position - center);
		vertex.normal = turn * vertex.normal;
		vertex.tangent = TurnTangent( turn, vertex.tangent );
	}

	/// <summary>Turns what goes with some bones about a point.</summary>
	/// <param name="meshes">The meshes to change.</param>
	/// <param name="center">Point to turn about.</param>
	/// <param name="turn">How far to turn.</param>
	/// <param name="isTurned">Says whether what goes with the bone of that number is turned.</param>
	private static void TurnParts( List<VehicleMesh> meshes, Vector3 center, Rotation turn, Func<byte, bool> isTurned )
	{
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
				if ( isTurned( vertices[v].blendIndices.r ) ) TurnAbout( ref vertices[v], center, turn );
	}

	/// <summary>Weights of a vertex between two bones, of which the first one has the given share, and the second one the rest.</summary>
	private static Color32 Blend( float share )
	{
		var first = (byte)(share.Clamp( 0, 1 ) * 255);
		return new( first, (byte)(255 - first), 0, 0 );
	}

	/// <summary>Number of the bone with that name.</summary>
	private static byte NumberOf( VehicleShape.Bone[] bones, string name ) => (byte)Array.FindIndex( bones, bone => bone.Name == name );

	/// <summary>
	/// Adds the bones to a model. The engine takes a model to be no bigger than the space between its bones, and leaves all of it out when
	/// that space isn't in view. So the large parts get one more bone at each corner of the box around what goes with them.
	/// </summary>
	private static void AddBones( ModelBuilder builder, VehicleShape.Bone[] bones, List<VehicleMesh> meshes, params string[] large )
	{
		var all = bones
			.Select( bone => new ModelBuilder.Bone( bone.Name, bone.Parent, bone.Rest.Position, bone.Rest.Rotation ) )
			.ToList();
		foreach ( var part in large )
		{
			var index = Array.FindIndex( bones, bone => bone.Name == part );
			var points = meshes.SelectMany( mesh => mesh.Vertices )
				.Where( vertex => vertex.blendIndices.r == index )
				.Select( vertex => vertex.position )
				.ToArray();
			if ( points.Length == 0 ) continue;
			all.AddRange( BBox.FromPoints( points ).Corners.Select( ( corner, i ) =>
				new ModelBuilder.Bone( $"{part}_corner_{i + 1}", part, corner, Rotation.Identity ) ) );
		}
		builder.AddBones( all.ToArray() );
	}

	/// <summary>
	/// Bottom of the box of something that dips, in inches. It doesn't go into the ground, because whatever puts the thing down holds it up
	/// by as much as its box reaches below that.
	/// </summary>
	/// <param name="lowest">The lowest point of the thing at rest.</param>
	/// <param name="dip">How far the thing can dip from there.</param>
	private static float Low( float lowest, float dip ) => MathF.Max( lowest - dip, MathF.Min( lowest, 0 ) );

	/// <summary>The box that something reaches as it turns about an upright axis.</summary>
	private static BBox Around( Vector3 axis, float reach, float bottom, float top ) =>
		new( new Vector3( axis.x - reach, axis.y - reach, bottom ), new Vector3( axis.x + reach, axis.y + reach, top ) );

	/// <summary>Adds the meshes to a model, which the engine draws while any of the bounds is in view.</summary>
	private static void Draw( ModelBuilder builder, List<VehicleMesh> meshes, BBox bounds )
	{
		foreach ( var (material, vertices, indices) in meshes )
		{
			var mesh = new Mesh( material ) { Bounds = bounds };
			mesh.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
			mesh.CreateIndexBuffer( indices.Length, indices );
			builder.AddMesh( mesh );
		}
		builder.WithViewBounds( bounds );
	}

	/// <summary>Adds the triangles that a click in the editor hits.</summary>
	private static void AddTraceMeshes( ModelBuilder builder, List<VehicleMesh> meshes )
	{
		foreach ( var (_, vertices, indices) in meshes )
			builder.AddTraceMesh( vertices.Select( vertex => vertex.position ).ToArray(), indices );
	}
}
