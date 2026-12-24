using System;

namespace Source1;

internal sealed partial class SourceModelBuilder
{
	/// <summary>Face shapes borrowed from another model, by mesh of this one: for each shape, how far each of the mesh's own vertices moves.</summary>
	private Dictionary<(int Part, int Model, int Mesh), Dictionary<string, Dictionary<int, Vector3>>> _borrowedShapes;

	/// <summary>
	/// For <see cref="SourceGameMount.FaceShapeDonor"/>: a face with two eyeballs and no shapes of its own takes the donor's. The donor's
	/// face is laid over this one by the eyes (their midpoint and spacing), and each vertex near the eyes moves as the donor's nearest
	/// vertices do. The shapes keep the donor's names, so a pose made on one of the two faces fits the other.
	/// </summary>
	private void BorrowFaceShapes( MdlFile mdl, VtxFile vtx )
	{
		const float reach = 9, nearest = 0.35f, farthest = 0.9f;
		if ( vtx is null || mdl.FlexRules is not null || mdl.FlexNames.Count() > 1 || Host.FaceShapeDonor( FullPath ) is not { } donorPath ) return;
		// Both faces are compared as their files have them, in the bind pose.
		if ( Eyes( mdl, GetBoneTransforms( mdl, null ) ) is not { Spacing: > 0 } own ) return;
		var (mid, spacing, _) = own;

		MdlFile donor;
		VtxFile donorVtx;
		try
		{
			if ( !Host.TryOpenContentFile( donorPath, out var mdlStream ) ) return;
			using ( mdlStream ) donor = new MdlFile( mdlStream );
			if ( !Host.TryOpenContentFile( System.IO.Path.ChangeExtension( donorPath, ".vvd" ), out var vvdStream ) ) return;
			VvdFile vvd;
			using ( vvdStream ) vvd = new VvdFile( vvdStream );
			if ( !Host.TryOpenContentFile( System.IO.Path.ChangeExtension( donorPath, ".dx90.vtx" ), out var vtxStream )
				&& !Host.TryOpenContentFile( System.IO.Path.ChangeExtension( donorPath, ".vtx" ), out vtxStream ) ) return;
			// Read as the model itself would be (SourceModel.Read).
			using ( vtxStream ) donorVtx = Host.HasMixedVtxLayouts
				? VtxFile.ReadMixedLayout( vtxStream, donor, vvd, false )
				: new VtxFile( vtxStream, donor, vvd, topologyHeaders: Host.HasVtxTopology && donor.Version >= 49 );
		}
		catch ( Exception e ) when ( MdlFile.IsDataError( e ) || e is IOException )
		{
			Log.Trace( $"{FullPath}: face shapes of {donorPath} were not read: {e.Message}" );
			return;
		}
		if ( Eyes( donor, GetBoneTransforms( donor, null ) ) is not { Spacing: > 0 } theirs ) return;
		var (donorMid, donorSpacing, donorFace) = theirs;

		// The donor's moving vertices, placed over this face.
		var scale = spacing / donorSpacing;
		var names = donor.FlexNames.ToArray();
		bool fixedPoint = (donor.Flags & STUDIOHDR_FLAGS_VERT_ANIM_FIXED_POINT_SCALE) != 0;
		var points = new List<Vector3>();
		var moves = new List<List<(int Shape, Vector3 Delta)>>();
		var (part, model) = donorFace;
		for ( var meshIndex = 0; meshIndex < donor.GetModel( part, model ).NumMeshes; meshIndex++ )
		{
			var mesh = donor.GetMesh( part, model, meshIndex );
			if ( mesh.MaterialType == 1 || mesh.NumFlexes == 0 ) continue;
			var vertices = donorVtx.GetVertices( part, model, 0, meshIndex );
			var byVertex = new Dictionary<int, int>();
			for ( var flexIndex = 0; flexIndex < mesh.NumFlexes; flexIndex++ )
			{
				var flex = donor.GetMeshFlex( mesh, flexIndex );
				// Plain shapes only: eyelids that the game's rules drive between positions are a pair of plain shapes as well.
				if ( flex.FlexPair != 0 || (uint)flex.FlexDesc >= (uint)names.Length || new Vector4( flex.Target0, flex.Target1, flex.Target2, flex.Target3 ) != new Vector4( 0, 1, 10, 11 ) ) continue;
				foreach ( var anim in donor.GetFlexVertAnims( flex ) )
				{
					if ( anim.Index >= vertices.Length ) continue;
					if ( !byVertex.TryGetValue( anim.Index, out var point ) )
					{
						byVertex[anim.Index] = point = points.Count;
						points.Add( (vertices[anim.Index].Position - donorMid) * scale + mid );
						moves.Add( [] );
					}
					var delta = fixedPoint
						? new Vector3( anim.DeltaX, anim.DeltaY, anim.DeltaZ ) * donor.VertAnimFixedPointScale
						: new Vector3( HalfToFloat( anim.DeltaX ), HalfToFloat( anim.DeltaY ), HalfToFloat( anim.DeltaZ ) );
					moves[point].Add( (flex.FlexDesc, delta * scale) );
				}
			}
		}
		if ( points.Count == 0 ) return;

		// Each vertex of this face near the eyes takes the weighted movement of the donor's nearest four.
		_borrowedShapes = [];
		Span<(float Distance, int Point)> found = stackalloc (float, int)[4];
		var faces = new List<(int Part, int Model)>();
		for ( var p = 0; p < mdl.BodyPartCount; p++ )
			for ( var m = 0; m < mdl.GetBodyPart( p ).NumModels; m++ )
				if ( mdl.GetModel( p, m ).NumEyeBalls > 0 ) faces.Add( (p, m) );
		foreach ( var (p, m) in faces )
			for ( var meshIndex = 0; meshIndex < mdl.GetModel( p, m ).NumMeshes; meshIndex++ )
			{
				if ( mdl.GetMesh( p, m, meshIndex ).MaterialType == 1 ) continue;
				var vertices = vtx.GetVertices( p, m, 0, meshIndex );
				var shapes = new Dictionary<string, Dictionary<int, Vector3>>( StringComparer.OrdinalIgnoreCase );
				for ( var i = 0; i < vertices.Length; i++ )
				{
					var position = vertices[i].Position;
					if ( position.Distance( mid ) > reach ) continue;
					found.Fill( (float.MaxValue, -1) );
					for ( var point = 0; point < points.Count; point++ )
					{
						var distance = position.Distance( points[point] );
						if ( distance >= found[^1].Distance ) continue;
						var at = found.Length - 1;
						while ( at > 0 && found[at - 1].Distance > distance ) { found[at] = found[at - 1]; at--; }
						found[at] = (distance, point);
					}
					if ( found[0].Point < 0 || found[0].Distance > farthest ) continue;
					var strength = Math.Clamp( 1 - (found[0].Distance - nearest) / (farthest - nearest), 0, 1 );
					var sums = new Dictionary<int, Vector3>();
					float total = 0;
					foreach ( var (distance, point) in found )
					{
						if ( point < 0 ) continue;
						var weight = 1 / ((distance + 0.05f) * (distance + 0.05f));
						total += weight;
						foreach ( var (shape, delta) in moves[point] )
							sums[shape] = sums.GetValueOrDefault( shape ) + delta * weight;
					}
					foreach ( var (shape, sum) in sums )
					{
						var delta = sum * (strength / total);
						if ( delta.LengthSquared < 1e-8f ) continue;
						if ( !shapes.TryGetValue( names[shape], out var deltas ) ) shapes[names[shape]] = deltas = [];
						deltas[i] = delta;
					}
				}
				if ( shapes.Count > 0 ) _borrowedShapes[(p, m, meshIndex)] = shapes;
			}
	}

	/// <summary>The midpoint of a model's two eyeballs, their spacing and the bodygroup choice that has them, or null for another number of eyes.</summary>
	private static (Vector3 Mid, float Spacing, (int Part, int Model) Face)? Eyes( MdlFile mdl, Transform[] boneTransforms )
	{
		var centres = new List<Vector3>();
		(int, int) face = default;
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
			for ( var choice = 0; choice < mdl.GetBodyPart( part ).NumModels; choice++ )
				for ( var i = 0; i < mdl.GetModel( part, choice ).NumEyeBalls; i++ )
				{
					var eye = mdl.GetEyeball( part, choice, i );
					centres.Add( boneTransforms[eye.Bone].PointToWorld( eye.Origin ) );
					face = (part, choice);
				}
		return centres.Count == 2 ? ((centres[0] + centres[1]) * 0.5f, centres[0].Distance( centres[1] ), face) : null;
	}

	/// <summary>Adds the borrowed shapes of one mesh, by its own vertex numbers.</summary>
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
				morph.Add( new MorphDelta( mapped, vertexTransforms is null ? delta : vertexTransforms[mapped].Direction( delta ), Vector3.Zero ) );
			}
			if ( morph.Count > 0 ) renderMesh.AddMorph( name, morph.ToArray().AsSpan() );
		}
		return bounds;
	}
}
