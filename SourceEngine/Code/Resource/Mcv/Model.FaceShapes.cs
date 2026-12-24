using System;

namespace Source1;

// Face shapes (morphs) that a model without any borrows from another model's face.
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// The borrowed shapes of each mesh of this model: for each shape, how far it moves each of the mesh's vertices. The vertices have the
	/// numbers that they have in the mesh's file. Null for a model that borrows nothing.
	/// </summary>
	private Dictionary<(int Part, int Model, int Mesh), Dictionary<string, Dictionary<int, Vector3>>> _borrowedShapes;

	/// <summary>The vertices of a donor's face that its shapes move, laid over this model's face.</summary>
	/// <param name="Shapes">The names of the donor's shapes.</param>
	/// <param name="Points">Where each vertex is.</param>
	/// <param name="Moves">
	/// For each vertex, the shapes that move it, by their place in <paramref name="Shapes"/>, and how far they do.
	/// </param>
	private sealed record DonorFace( string[] Shapes, List<Vector3> Points, List<List<(int Shape, Vector3 Delta)>> Moves );

	/// <summary>
	/// Gives a face with two eyeballs and no shapes of its own the shapes of its donor (<see cref="SourceGameMount.FaceShapeDonor"/>). The
	/// donor's face is laid over this one by the eyes (their midpoint and spacing), and each vertex near the eyes moves as the donor's
	/// nearest vertices do. The shapes keep the donor's names, so a pose made on one of the two faces fits the other.
	/// </summary>
	private void BorrowFaceShapes( MdlFile mdl, VtxFile vtx )
	{
		if ( vtx is null || mdl.FlexRules is not null || mdl.FlexNames.Count() > 1
			|| Host.FaceShapeDonor( FullPath ) is not { } donorPath ) return;
		// Both faces are compared in the bind pose, as their files have them.
		if ( Eyes( mdl, GetBoneTransforms( mdl, null ) ) is not { Spacing: > 0 } eyes ) return;
		if ( ReadFaceDonor( donorPath ) is not var (donorMdl, donorVtx) ) return;
		if ( Eyes( donorMdl, GetBoneTransforms( donorMdl, null ) ) is not { Spacing: > 0 } donorEyes ) return;
		var donor = LayOver( donorMdl, donorVtx, donorEyes, eyes );
		if ( donor.Points.Count == 0 ) return;

		_borrowedShapes = [];
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
			for ( var model = 0; model < mdl.GetBodyPart( part ).NumModels; model++ )
				if ( mdl.GetModel( part, model ).NumEyeBalls > 0 ) BorrowShapes( mdl, vtx, part, model, eyes.Mid, donor );
	}

	/// <summary>Reads the donor's model and vertices, or null if the game doesn't have its files or they can't be read.</summary>
	private (MdlFile Mdl, VtxFile Vtx)? ReadFaceDonor( string path )
	{
		try
		{
			MdlFile mdl;
			if ( !Host.TryOpenContentFile( path, out var mdlStream ) ) return null;
			using ( mdlStream ) mdl = new MdlFile( mdlStream );
			if ( !Host.TryOpenContentFile( System.IO.Path.ChangeExtension( path, ".vvd" ), out var vvdStream ) ) return null;
			VvdFile vvd;
			using ( vvdStream ) vvd = new VvdFile( vvdStream );
			if ( !Host.TryOpenContentFile( System.IO.Path.ChangeExtension( path, ".dx90.vtx" ), out var vtxStream )
				&& !Host.TryOpenContentFile( System.IO.Path.ChangeExtension( path, ".vtx" ), out vtxStream ) ) return null;
			// In the same way as SourceModel.Read
			using ( vtxStream )
				return (mdl, Host.HasMixedVtxLayouts
					? VtxFile.ReadMixedLayout( vtxStream, mdl, vvd, false )
					: new VtxFile( vtxStream, mdl, vvd, topologyHeaders: Host.HasVtxTopology && mdl.Version >= 49 ));
		}
		catch ( Exception e ) when ( MdlFile.IsDataError( e ) || e is IOException )
		{
			Log.Trace( $"{FullPath}: face shapes of {path} were not read: {e.Message}" );
			return null;
		}
	}

	/// <summary>
	/// Gathers the vertices of a donor's face that its shapes move, moved and scaled so that the donor's eyes are at this model's.
	/// </summary>
	private static DonorFace LayOver( MdlFile mdl, VtxFile vtx, (Vector3 Mid, float Spacing, (int Part, int Model) Face) from,
		(Vector3 Mid, float Spacing, (int Part, int Model) Face) to )
	{
		var scale = to.Spacing / from.Spacing;
		var (part, model) = from.Face;
		var face = new DonorFace( mdl.FlexNames.ToArray(), [], [] );
		for ( var meshIndex = 0; meshIndex < mdl.GetModel( part, model ).NumMeshes; meshIndex++ )
		{
			var mesh = mdl.GetMesh( part, model, meshIndex );
			if ( IsEyeball( mesh ) || mesh.NumFlexes == 0 ) continue;
			var vertices = vtx.GetVertices( part, model, 0, meshIndex );
			// The mesh's vertices that are in the face already
			var places = new Dictionary<int, int>();
			for ( var flexIndex = 0; flexIndex < mesh.NumFlexes; flexIndex++ )
			{
				var flex = mdl.GetMeshFlex( mesh, flexIndex );
				if ( !IsPlainShape( flex ) || (uint)flex.FlexDesc >= (uint)face.Shapes.Length ) continue;
				foreach ( var anim in mdl.GetFlexVertAnims( flex ) )
				{
					if ( anim.Index >= vertices.Length ) continue;
					if ( !places.TryGetValue( anim.Index, out var place ) )
					{
						places[anim.Index] = place = face.Points.Count;
						face.Points.Add( (vertices[anim.Index].Position - from.Mid) * scale + to.Mid );
						face.Moves.Add( [] );
					}
					face.Moves[place].Add( (flex.FlexDesc, MoveOf( mdl, anim ) * scale) );
				}
			}
		}
		return face;
	}

	/// <summary>
	/// Whether a shape is a plain one. Eyelids that the game's rules drive between positions aren't, but the donors have a pair of plain
	/// shapes for them as well.
	/// </summary>
	private static bool IsPlainShape( MdlFile.StudioFlex flex ) => flex.FlexPair == 0
		&& new Vector4( flex.Target0, flex.Target1, flex.Target2, flex.Target3 ) == new Vector4( 0, 1, 10, 11 );

	/// <summary>How far a shape moves one vertex, which some models store in fixed point and others as half floats.</summary>
	private static Vector3 MoveOf( MdlFile mdl, MdlFile.StudioVertAnim anim ) =>
		(mdl.Flags & STUDIOHDR_FLAGS_VERT_ANIM_FIXED_POINT_SCALE) != 0
			? new Vector3( anim.DeltaX, anim.DeltaY, anim.DeltaZ ) * mdl.VertAnimFixedPointScale
			: new Vector3( HalfToFloat( anim.DeltaX ), HalfToFloat( anim.DeltaY ), HalfToFloat( anim.DeltaZ ) );

	/// <summary>Whether a mesh is an eyeball, whose vertices don't move with the face.</summary>
	private static bool IsEyeball( MdlFile.StudioMesh mesh ) => mesh.MaterialType == 1;

	/// <summary>Fills in <see cref="_borrowedShapes"/> for the meshes of one bodygroup choice.</summary>
	/// <param name="mdl">This model.</param>
	/// <param name="vtx">This model's vertices.</param>
	/// <param name="part">The bodygroup.</param>
	/// <param name="model">The choice in the bodygroup.</param>
	/// <param name="eyes">The midpoint of this model's eyes.</param>
	/// <param name="donor">The donor's face.</param>
	private void BorrowShapes( MdlFile mdl, VtxFile vtx, int part, int model, Vector3 eyes, DonorFace donor )
	{
		// The face is within this many inches of the eyes' midpoint
		const float reach = 9;
		for ( var meshIndex = 0; meshIndex < mdl.GetModel( part, model ).NumMeshes; meshIndex++ )
		{
			if ( IsEyeball( mdl.GetMesh( part, model, meshIndex ) ) ) continue;
			var vertices = vtx.GetVertices( part, model, 0, meshIndex );
			var shapes = new Dictionary<string, Dictionary<int, Vector3>>( StringComparer.OrdinalIgnoreCase );
			for ( var i = 0; i < vertices.Length; i++ )
			{
				var position = vertices[i].Position;
				if ( position.Distance( eyes ) > reach ) continue;
				BorrowMoves( i, position, donor, shapes );
			}
			if ( shapes.Count > 0 ) _borrowedShapes[(part, model, meshIndex)] = shapes;
		}
	}

	/// <summary>Moves one vertex as the donor's four nearest vertices move, the nearer ones counting more.</summary>
	private static void BorrowMoves( int vertex, Vector3 position, DonorFace donor, Dictionary<string, Dictionary<int, Vector3>> shapes )
	{
		// The vertex moves fully if a vertex of the donor's is this near, in inches, and not at all beyond the second distance
		const float nearest = 0.35f, farthest = 0.9f;
		Span<(float Distance, int Point)> found = stackalloc (float, int)[4];
		FindNearest( position, donor.Points, found );
		if ( found[0].Point < 0 || found[0].Distance > farthest ) return;
		var strength = Math.Clamp( 1 - (found[0].Distance - nearest) / (farthest - nearest), 0, 1 );
		var sums = new Dictionary<int, Vector3>();
		float total = 0;
		foreach ( var (distance, point) in found )
		{
			if ( point < 0 ) continue;
			var weight = 1 / ((distance + 0.05f) * (distance + 0.05f));
			total += weight;
			foreach ( var (shape, delta) in donor.Moves[point] )
				sums[shape] = sums.GetValueOrDefault( shape ) + delta * weight;
		}
		foreach ( var (shape, sum) in sums )
		{
			var delta = sum * (strength / total);
			if ( delta.LengthSquared < 1e-8f ) continue;
			var name = donor.Shapes[shape];
			if ( !shapes.TryGetValue( name, out var deltas ) ) shapes[name] = deltas = [];
			deltas[vertex] = delta;
		}
	}

	/// <summary>
	/// Finds as many of the points nearest to a position as there is room for, nearest first. A place that stays empty has point -1.
	/// </summary>
	private static void FindNearest( Vector3 position, List<Vector3> points, Span<(float Distance, int Point)> found )
	{
		found.Fill( (float.MaxValue, -1) );
		for ( var point = 0; point < points.Count; point++ )
		{
			var distance = position.Distance( points[point] );
			if ( distance >= found[^1].Distance ) continue;
			var at = found.Length - 1;
			while ( at > 0 && found[at - 1].Distance > distance )
			{
				found[at] = found[at - 1];
				at--;
			}
			found[at] = (distance, point);
		}
	}

	/// <summary>
	/// The midpoint of a model's two eyeballs, their spacing and the bodygroup choice that has them, or null for another number of
	/// eyeballs.
	/// </summary>
	private static (Vector3 Mid, float Spacing, (int Part, int Model) Face)? Eyes( MdlFile mdl, Transform[] boneTransforms )
	{
		var centers = new List<Vector3>();
		(int, int) face = default;
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
			for ( var choice = 0; choice < mdl.GetBodyPart( part ).NumModels; choice++ )
				for ( var i = 0; i < mdl.GetModel( part, choice ).NumEyeBalls; i++ )
				{
					var eye = mdl.GetEyeball( part, choice, i );
					centers.Add( boneTransforms[eye.Bone].PointToWorld( eye.Origin ) );
					face = (part, choice);
				}
		return centers.Count == 2 ? ((centers[0] + centers[1]) * 0.5f, centers[0].Distance( centers[1] ), face) : null;
	}

	/// <summary>Adds the borrowed shapes of one mesh to the mesh that is drawn.</summary>
	/// <param name="key">The mesh.</param>
	/// <param name="originalToOutput">
	/// The number that each vertex of the file has in the drawn mesh, or below 0 for one that isn't in it.
	/// </param>
	/// <param name="renderMesh">The mesh that is drawn.</param>
	/// <param name="vertexCount">How many vertices the drawn mesh has.</param>
	/// <param name="vertexTransforms">What turns each vertex of the drawn mesh into its pose, or null.</param>
	/// <param name="bounds">How far shapes move each vertex of the drawn mesh so far, or null.</param>
	/// <returns>The bounds with these shapes added.</returns>
	private BBox[] AddBorrowedMorphs( (int Part, int Model, int Mesh) key, ReadOnlySpan<int> originalToOutput, Mesh renderMesh,
		int vertexCount, VertexTransform[] vertexTransforms, BBox[] bounds )
	{
		if ( _borrowedShapes?.GetValueOrDefault( key ) is not { } shapes ) return bounds;
		bounds ??= new BBox[vertexCount];
		foreach ( var (name, deltas) in shapes )
		{
			var morph = new List<MorphDelta>();
			foreach ( var (original, delta) in deltas )
			{
				if ( (uint)original >= (uint)originalToOutput.Length || originalToOutput[original] is var mapped && mapped < 0 ) continue;
				ref var vertexBounds = ref bounds[mapped];
				vertexBounds.Mins += Vector3.Min( Vector3.Zero, delta );
				vertexBounds.Maxs += Vector3.Max( Vector3.Zero, delta );
				var turned = vertexTransforms is null ? delta : vertexTransforms[mapped].Direction( delta );
				morph.Add( new MorphDelta( mapped, turned, Vector3.Zero ) );
			}
			if ( morph.Count > 0 ) renderMesh.AddMorph( name, morph.ToArray().AsSpan() );
		}
		return bounds;
	}
}
