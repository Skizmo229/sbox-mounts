using System;

namespace Source1.Mcv;

/// <summary>Shows a soldier in place of another body, alive or as a ragdoll, and moves the soldier like that body.</summary>
/// <param name="original">The body that is hidden and gives the pose.</param>
internal sealed class BodyReplacement( SkinnedModelRenderer original, SkinnedModelRenderer soldier )
{
	internal SkinnedModelRenderer Original => original;
	internal SkinnedModelRenderer Soldier => soldier;
	/// <summary>What the soldier wears, for a ragdoll. A living player's clothes can change, so they are given to Update instead.</summary>
	internal SkinnedModelRenderer[] WornItems { get; init; }
	/// <summary>What the hidden body wears, for a ragdoll.</summary>
	internal SkinnedModelRenderer[] HiddenClothes { get; init; }

	/// <summary>With the kind of shadow that each had.</summary>
	readonly Dictionary<SkinnedModelRenderer, ModelRenderer.ShadowRenderType> _hidden = [];
	// World transforms, kept from frame to frame so that they aren't allocated anew.
	Transform[] _originalBones = [], _soldierBones = [], _itemBones = [];

	internal static bool HasGameSkeleton( Model model ) =>
		model?.Bones.AllBones.Any( bone => bone.Name.StartsWith( "ValveBiped.", StringComparison.OrdinalIgnoreCase ) ) == true;

	/// <summary>For a ragdoll. Runs every frame.</summary>
	internal void Update() => Update( WornItems );

	/// <summary>Hides the other body, and moves the soldier and what they wear to its pose. Runs every frame.</summary>
	internal void Update( IReadOnlyList<SkinnedModelRenderer> worn )
	{
		if ( original.SceneModel is not { } body || !body.IsValid() || soldier.SceneModel is not { } shown || !shown.IsValid()
			|| SoldierRetargeter.Get( original.Model, soldier.Model ) is not { } retargeter ) return;
		HideOriginal();
		EnsureLength( ref _originalBones, original.Model.Bones.AllBones.Count );
		EnsureLength( ref _soldierBones, soldier.Model.Bones.AllBones.Count );
		for ( var i = 0; i < _originalBones.Length; i++ ) _originalBones[i] = body.GetBoneWorldTransform( i );
		retargeter.Solve( _originalBones, original.WorldScale.x, _soldierBones );
		for ( var i = 0; i < _soldierBones.Length; i++ ) shown.SetBoneWorldTransform( i, _soldierBones[i] );
		// The engine takes the bounds from the bones that it posed itself, which are somewhere else, and would stop drawing the soldier.
		var bounds = body.Bounds.Grow( 12 );
		shown.Bounds = bounds;
		shown.RenderingEnabled = true;
		foreach ( var item in worn )
			if ( item.IsValid() && item.SceneModel is { } model && model.IsValid() ) PoseItem( item, model, bounds );
	}

	/// <summary>Moves something that the soldier wears. Bones that the soldier has too go where the soldier's are.</summary>
	void PoseItem( SkinnedModelRenderer item, SceneModel model, BBox bounds )
	{
		var bones = item.Model.Bones.AllBones;
		EnsureLength( ref _itemBones, bones.Count );
		foreach ( var bone in bones )
		{
			// A strap or a brim has bones of its own, which hang from the head's.
			var parentTransform = bone.Parent is { } parent ? _itemBones[parent.Index] : _soldierBones[0];
			_itemBones[bone.Index] = soldier.Model.Bones.GetBone( bone.Name ) is { } same ? _soldierBones[same.Index]
				: parentTransform.ToWorld(
					bone.Parent is { } from ? from.LocalTransform.ToLocal( bone.LocalTransform ) : bone.LocalTransform );
		}
		for ( var i = 0; i < _itemBones.Length; i++ ) model.SetBoneWorldTransform( i, _itemBones[i] );
		model.Bounds = bounds;
		model.RenderingEnabled = true;
	}

	static void EnsureLength( ref Transform[] transforms, int count )
	{
		if ( transforms.Length != count ) transforms = new Transform[count];
	}

	/// <summary>Hides the other body and what it wears, but not what it holds. They go on working.</summary>
	void HideOriginal()
	{
		HideRenderer( original );
		foreach ( var part in HiddenClothes ?? [] )
			if ( part.IsValid() ) HideRenderer( part );
		if ( HiddenClothes is not null ) return;
		foreach ( var child in original.GameObject.Children )
		{
			if ( child == soldier.GameObject || !child.Tags.Has( "clothing" ) ) continue;
			if ( child.GetComponent<SkinnedModelRenderer>() is { } clothing ) HideRenderer( clothing );
		}
	}

	void HideRenderer( SkinnedModelRenderer renderer )
	{
		// Hiding the model isn't enough: the player's own view keeps a copy that would still cast a shadow.
		if ( _hidden.TryAdd( renderer, renderer.RenderType ) || renderer.RenderType != ModelRenderer.ShadowRenderType.Off )
			renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		if ( renderer.SceneModel is { RenderingEnabled: true } model ) model.RenderingEnabled = false;
	}

	internal void Restore()
	{
		foreach ( var (renderer, shadows) in _hidden )
		{
			if ( !renderer.IsValid() ) continue;
			renderer.RenderType = shadows;
			if ( renderer.SceneModel is { } model ) model.RenderingEnabled = true;
		}
		_hidden.Clear();
	}
}
