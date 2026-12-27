using System;
// The shapes of a mesh by name: how far each moves the mesh's vertices, by their index in the file
using MeshShapes = System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<int, Vector3>>;

namespace Source1;

// Face shapes (flexes, or morphs) that a model without any borrows from another model's face.
internal sealed partial class SourceModelBuilder
{
	/// <summary>Null for a model that borrows nothing.</summary>
	private Dictionary<(int Part, int Model, int Mesh), MeshShapes> _borrowedShapes;

	private readonly record struct EyePair( Vector3 Midpoint, float Spacing, int Part, int Model );

	/// <summary>The vertices that a donor's shapes move, laid over this model's face, and the shapes that move each of them.</summary>
	private sealed record DonorFace( string[] ShapeNames, List<Vector3> Positions, List<List<(int Shape, Vector3 Delta)>> Deltas );

	/// <summary>
	/// Gives a face with two eyeballs and no more than one shape of its own the shapes of its donor. The donor's face is laid over this one
	/// by the eyes, and each vertex near the eyes moves as the donor's nearest vertices do. The shapes keep the donor's names, so a pose
	/// made on one of the two faces fits the other.
	/// </summary>
	private void BorrowFaceShapes( MdlFile mdl, VtxFile vtx )
	{
		if ( vtx is null || mdl.FlexRules is not null || mdl.FlexNames.Count() > 1
			|| Host.GetFaceShapeDonor( FullPath ) is not { } donorPath ) return;
		// In the bind pose of the files
		if ( FindEyes( mdl, GetBoneTransforms( mdl, null ) ) is not { Spacing: > 0 } eyes ) return;
		if ( ReadFaceDonor( donorPath ) is not var (donorMdl, donorVtx) ) return;
		if ( FindEyes( donorMdl, GetBoneTransforms( donorMdl, null ) ) is not { Spacing: > 0 } donorEyes ) return;
		var donor = AlignDonorFace( donorMdl, donorVtx, donorEyes, eyes );
		if ( donor.Positions.Count == 0 ) return;

		_borrowedShapes = [];
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
			for ( var model = 0; model < mdl.GetBodyPart( part ).NumModels; model++ )
				if ( mdl.GetModel( part, model ).NumEyeBalls > 0 ) BorrowMeshShapes( mdl, vtx, part, model, eyes.Midpoint, donor );
	}

	/// <summary>Null for a model without exactly two eyeballs.</summary>
	private static EyePair? FindEyes( MdlFile mdl, Transform[] boneTransforms )
	{
		var eyes = ListEyeballs( mdl );
		if ( eyes.Count != 2 ) return null;
		var (first, second) = (eyes[0].GetCenter( boneTransforms ), eyes[1].GetCenter( boneTransforms ));
		return new( (first + second) * 0.5f, first.Distance( second ), eyes[1].Part, eyes[1].Choice );
	}

	/// <summary>Null if the game doesn't have the donor's files or they can't be read.</summary>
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
			// As in SourceModel.Read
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

	/// <summary>Moves and scales the donor's vertices so that its eyes are at this model's.</summary>
	private static DonorFace AlignDonorFace( MdlFile mdl, VtxFile vtx, EyePair donorEyes, EyePair ownEyes )
	{
		var scale = ownEyes.Spacing / donorEyes.Spacing;
		var (part, model) = (donorEyes.Part, donorEyes.Model);
		var face = new DonorFace( mdl.FlexNames.ToArray(), [], [] );
		for ( var meshIndex = 0; meshIndex < mdl.GetModel( part, model ).NumMeshes; meshIndex++ )
		{
			var mesh = mdl.GetMesh( part, model, meshIndex );
			if ( IsEyeball( mesh ) || mesh.NumFlexes == 0 ) continue;
			var vertices = vtx.GetVertices( part, model, 0, meshIndex );
			// By index in the mesh, the index in the face
			var faceIndices = new Dictionary<int, int>();
			for ( var flexIndex = 0; flexIndex < mesh.NumFlexes; flexIndex++ )
			{
				var flex = mdl.GetMeshFlex( mesh, flexIndex );
				if ( !IsSimpleFlex( flex ) || (uint)flex.FlexDesc >= (uint)face.ShapeNames.Length ) continue;
				foreach ( var anim in mdl.GetFlexVertAnims( flex ) )
				{
					if ( anim.Index >= vertices.Length ) continue;
					if ( !faceIndices.TryGetValue( anim.Index, out var faceIndex ) )
					{
						faceIndices[anim.Index] = faceIndex = face.Positions.Count;
						face.Positions.Add( (vertices[anim.Index].Position - donorEyes.Midpoint) * scale + ownEyes.Midpoint );
						face.Deltas.Add( [] );
					}
					face.Deltas[faceIndex].Add( (flex.FlexDesc, ReadVertexDelta( mdl, anim ) * scale) );
				}
			}
		}
		return face;
	}

	/// <summary>False for eyelids that the game's rules drive between positions. The donors have plain flexes for them too.</summary>
	private static bool IsSimpleFlex( MdlFile.StudioFlex flex ) => flex.FlexPair == 0
		&& new Vector4( flex.Target0, flex.Target1, flex.Target2, flex.Target3 ) == new Vector4( 0, 1, 10, 11 );

	/// <summary>Some models store it in fixed point, others as half floats.</summary>
	private static Vector3 ReadVertexDelta( MdlFile mdl, MdlFile.StudioVertAnim anim ) =>
		(mdl.Flags & STUDIOHDR_FLAGS_VERT_ANIM_FIXED_POINT_SCALE) != 0
			? new Vector3( anim.DeltaX, anim.DeltaY, anim.DeltaZ ) * mdl.VertAnimFixedPointScale
			: new Vector3( HalfToFloat( anim.DeltaX ), HalfToFloat( anim.DeltaY ), HalfToFloat( anim.DeltaZ ) );

	private static bool IsEyeball( MdlFile.StudioMesh mesh ) => mesh.MaterialType == 1;

	private void BorrowMeshShapes( MdlFile mdl, VtxFile vtx, int part, int model, Vector3 eyeMidpoint, DonorFace donor )
	{
		// Around the midpoint of the eyes, in inches
		const float faceRadius = 9;
		for ( var meshIndex = 0; meshIndex < mdl.GetModel( part, model ).NumMeshes; meshIndex++ )
		{
			if ( IsEyeball( mdl.GetMesh( part, model, meshIndex ) ) ) continue;
			var vertices = vtx.GetVertices( part, model, 0, meshIndex );
			var shapes = new MeshShapes( StringComparer.OrdinalIgnoreCase );
			for ( var i = 0; i < vertices.Length; i++ )
			{
				var position = vertices[i].Position;
				if ( position.Distance( eyeMidpoint ) > faceRadius ) continue;
				BorrowVertexDeltas( i, position, donor, shapes );
			}
			if ( shapes.Count > 0 ) _borrowedShapes[(part, model, meshIndex)] = shapes;
		}
	}

	/// <summary>Moves a vertex as the donor's four nearest vertices move, the nearer ones counting more.</summary>
	private static void BorrowVertexDeltas( int vertex, Vector3 position, DonorFace donor, MeshShapes shapes )
	{
		// Distances to the nearest of the donor's vertices, in inches, up to which this one moves fully, and from which it doesn't move
		const float fullStrengthDistance = 0.35f;
		const float maxDistance = 0.9f;
		Span<(float Distance, int Point)> nearest = stackalloc (float, int)[4];
		FindNearest( position, donor.Positions, nearest );
		if ( nearest[0].Point < 0 || nearest[0].Distance > maxDistance ) return;
		var strength = Math.Clamp( 1 - (nearest[0].Distance - fullStrengthDistance) / (maxDistance - fullStrengthDistance), 0, 1 );
		var sums = new Dictionary<int, Vector3>();
		float total = 0;
		foreach ( var (distance, point) in nearest )
		{
			if ( point < 0 ) continue;
			var weight = 1 / ((distance + 0.05f) * (distance + 0.05f));
			total += weight;
			foreach ( var (shape, delta) in donor.Deltas[point] )
				sums[shape] = sums.GetValueOrDefault( shape ) + delta * weight;
		}
		foreach ( var (shape, sum) in sums )
		{
			var delta = sum * (strength / total);
			if ( delta.LengthSquared < 1e-8f ) continue;
			var name = donor.ShapeNames[shape];
			if ( !shapes.TryGetValue( name, out var deltas ) ) shapes[name] = deltas = [];
			deltas[vertex] = delta;
		}
	}

	/// <summary>As many as there is room for, nearest first. An unused entry has point -1.</summary>
	private static void FindNearest( Vector3 position, List<Vector3> points, Span<(float Distance, int Point)> nearest )
	{
		nearest.Fill( (float.MaxValue, -1) );
		for ( var point = 0; point < points.Count; point++ )
		{
			var distance = position.Distance( points[point] );
			if ( distance >= nearest[^1].Distance ) continue;
			var at = nearest.Length - 1;
			while ( at > 0 && nearest[at - 1].Distance > distance )
			{
				nearest[at] = nearest[at - 1];
				at--;
			}
			nearest[at] = (distance, point);
		}
	}

	/// <param name="originalToOutput">Index in the render mesh for each vertex of the file's mesh, or below 0 if it isn't there.</param>
	/// <param name="vertexTransforms">Turns each vertex of the render mesh into its pose. Can be null.</param>
	/// <param name="bounds">How far shapes move each vertex so far, or null. Returned with these shapes added.</param>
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
