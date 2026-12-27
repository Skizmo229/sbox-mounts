using System;

namespace Source1;

// Building the prop of a view model for ViewModelPropLoader.
internal sealed partial class SourceModelBuilder
{
	/// <summary>A view model posed as a prop.</summary>
	private sealed record PropPose( Transform[] Bones, VertexTransform[] SkinTransforms, BBox Bounds, Vector3[] Hull );

	/// <param name="worldSolid">Collision of the weapon's world model, whose mass and surface the prop gets, or null.</param>
	internal Model BuildViewModelProp( SourceModel source, PhyFile.Solid worldSolid, string name )
	{
		var (mdl, vtx, _) = source.Source;
		var pose = ComputePropPose( mdl, vtx, source.ReferencePose );
		var builder = Model.Builder.WithName( name );
		var materials = new MaterialSlots( this, mdl, vtx );
		var boneBounds = AddGeometry( builder, mdl, vtx, materials, pose.Bounds,
			AddBodyGroups( builder, mdl ), mdl.FlexNames.ToArray(), pose.SkinTransforms );
		materials.AddGroups( builder );
		AddSkeleton( builder, mdl, boneBounds, pose.Bones, parentLocal: false );
		builder.WithHullBounds( pose.Bounds );
		builder.WithViewBounds( pose.Bounds );

		const float defaultMass = 4;
		var mass = worldSolid?.Mass ?? defaultMass;
		builder.AddBody( mass, Host.GetSurface( worldSolid?.SurfaceProperty ?? mdl.SurfaceProperty, FullPath ) ).AddHull( pose.Hull );
		builder.WithMass( mass );
		return builder.Create();
	}

	/// <summary>At rest, with the middle of what it shows at the origin.</summary>
	private static PropPose ComputePropPose( MdlFile mdl, VtxFile vtx, Transform[] referencePose )
	{
		var bones = GetBoneTransforms( mdl, referencePose );
		var pieces = FindPieces( mdl, vtx, ComputeSkinTransforms( mdl, bones ) );
		if ( pieces.Count == 0 )
			throw new InvalidDataException( "Viewmodel has nothing to show." );
		// A round, clip or lighter that an animation brings to the weapon waits in the air beside it, so small loose pieces are left out.
		// A second pistol stays, because it is as large as the first.
		var largest = pieces.Max( piece => piece.Area );
		var loose = pieces.Where( piece => piece.Area < largest / 4 ).ToArray();
		var points = pieces.Except( loose ).SelectMany( piece => piece.Vertices ).ToArray();

		var center = BBox.FromPoints( points ).Center;
		for ( var i = 0; i < bones.Length; i++ ) bones[i].Position -= center;
		for ( var i = 0; i < points.Length; i++ ) points[i] -= center;
		var skinTransforms = ComputeSkinTransforms( mdl, bones );
		// Shrinks a loose piece to a point, so that it draws nothing
		foreach ( var bone in loose.SelectMany( piece => piece.Bones ) ) skinTransforms[bone] = default;

		// The hull has the farthest point each way along the axes and their diagonals
		var hull = new HashSet<Vector3>();
		for ( var x = -1; x <= 1; x++ )
			for ( var y = -1; y <= 1; y++ )
				for ( var z = -1; z <= 1; z++ )
					if ( (x, y, z) != (0, 0, 0) ) hull.Add( points.MaxBy( point => point.x * x + point.y * y + point.z * z ) );
		return new PropPose( bones, skinTransforms, BBox.FromPoints( points ), hull.ToArray() );
	}

	/// <summary>From the bind pose to where each bone is.</summary>
	private static VertexTransform[] ComputeSkinTransforms( MdlFile mdl, Transform[] bones ) => bones.Select( ( bone, i ) =>
	{
		var skin = bone.ToWorld( GetAttachmentTransform( mdl.Bones[i].PoseToBone ) );
		return new VertexTransform( skin.Rotation.Forward, skin.Rotation.Left, skin.Rotation.Up, skin.Position );
	} ).ToArray();
}
