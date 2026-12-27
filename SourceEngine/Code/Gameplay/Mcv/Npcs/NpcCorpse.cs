using System;

namespace Source1.Mcv;

/// <summary>What NPCs leave behind when they die: a ragdoll, or a stiff copy if their model has none.</summary>
static class NpcCorpse
{
	/// <summary>
	/// Gives an NPC's ragdoll component its model. The component was made before the model had loaded. Without a model it would leave a
	/// standing body on death.
	/// </summary>
	/// <param name="preparedFor">The model that this was last done for.</param>
	internal static void PrepareRagdoll( SkinnedModelRenderer renderer, Model model, ref Model preparedFor )
	{
		if ( preparedFor == model || renderer.GetComponent<ModelPhysics>( true ) is not { } ragdoll ) return;
		preparedFor = model;
		if ( ragdoll.Model != model ) ragdoll.Model = model;
	}

	/// <summary>Leaves a stiff copy of a creature whose model has no real ragdoll, lying on a random side.</summary>
	internal static GameObject SpawnStiffOnSide( SkinnedModelRenderer renderer, string name )
	{
		var bounds = MeasureBody( renderer, renderer.Model );
		var side = Game.Random.Int( 0, 1 ) == 0 ? 1 : -1;
		var standing = renderer.WorldRotation;
		var lying = standing * Rotation.FromRoll( 90 * side );
		// The box ends up an inch above where the feet were.
		var position = renderer.WorldPosition
			+ Vector3.Up * (LowestCornerHeight( bounds, standing ) - LowestCornerHeight( bounds, lying ) + 1);
		var corpse = CreateStiff( renderer, name, new Transform( position, lying, renderer.WorldScale ), bounds );
		corpse.Enabled = true;
		corpse.NetworkSpawn( true, null );
		return corpse;
	}

	/// <summary>
	/// Makes a body of one stiff box that looks as the creature does at this moment. The caller has to enable and network spawn it.
	/// </summary>
	internal static GameObject CreateStiff( SkinnedModelRenderer renderer, string name, Transform transform, BBox bounds )
	{
		var corpse = new GameObject( false, name );
		corpse.Tags.Add( "ragdoll" );
		corpse.Tags.Add( "removable" );
		corpse.WorldTransform = transform;
		var visual = corpse.AddComponent<SkinnedModelRenderer>();
		visual.CopyFrom( renderer );
		visual.UseAnimGraph = false;
		var box = corpse.AddComponent<BoxCollider>();
		box.Center = bounds.Center;
		box.Scale = bounds.Size;
		var body = corpse.AddComponent<Rigidbody>();
		body.AngularDamping = 4;
		return corpse;
	}

	/// <summary>
	/// Box around the creature's bones as it stands now, plus some room for the flesh. The model's own bounds reach to the tips of the
	/// buffalo's horns, which would hold a fallen body off the ground.
	/// </summary>
	static BBox MeasureBody( SkinnedModelRenderer renderer, Model model )
	{
		// An estimate.
		var fleshThickness = MathF.Min( model.Bounds.Size.y, model.Bounds.Size.z ) * 0.22f;
		BBox? boneBounds = null;
		foreach ( var bone in model.Bones.AllBones )
		{
			if ( !renderer.TryGetBoneTransform( bone.Name, out var at ) ) continue;
			var point = renderer.WorldTransform.PointToLocal( at.Position );
			boneBounds = boneBounds is { } known ? known.AddPoint( point ) : new BBox( point, point );
		}
		if ( boneBounds is not { } found ) return model.Bounds;
		// The box must not reach below the feet.
		var grown = found.Grow( fleshThickness );
		return new BBox( grown.Mins.WithZ( MathF.Max( grown.Mins.z, model.Bounds.Mins.z ) ), grown.Maxs );
	}

	/// <summary>Height of a turned box's lowest corner above the box's origin.</summary>
	static float LowestCornerHeight( BBox bounds, Rotation rotation ) => Enumerable.Range( 0, 8 ).Min( i => (rotation * new Vector3(
		(i & 1) == 0 ? bounds.Mins.x : bounds.Maxs.x,
		(i & 2) == 0 ? bounds.Mins.y : bounds.Maxs.y,
		(i & 4) == 0 ? bounds.Mins.z : bounds.Maxs.z )).z );
}
