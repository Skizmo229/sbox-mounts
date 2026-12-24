using System;

namespace Source1.Mcv;

/// <summary>Shows a soldier in place of another body, alive or as a ragdoll, and moves the soldier like that body.</summary>
/// <param name="own">The body that is hidden and gives the pose.</param>
/// <param name="soldier">The soldier's body.</param>
internal sealed class SoldierBody( SkinnedModelRenderer own, SkinnedModelRenderer soldier )
{
	internal SkinnedModelRenderer Own => own;
	internal SkinnedModelRenderer Soldier => soldier;
	/// <summary>
	/// For a ragdoll: what the soldier wears. A living player's clothes can change, so they are given to
	/// <see cref="Update(IReadOnlyList{SkinnedModelRenderer})"/> instead.
	/// </summary>
	internal SkinnedModelRenderer[] Worn { get; init; }
	/// <summary>For a ragdoll: what the hidden body wears.</summary>
	internal SkinnedModelRenderer[] Under { get; init; }

	/// <summary>What this has hidden, with the kind of shadow that each had.</summary>
	readonly Dictionary<SkinnedModelRenderer, ModelRenderer.ShadowRenderType> _hidden = [];
	// Bone transforms, kept from frame to frame: of the hidden body, of the soldier, and of the thing worn that is being placed.
	Transform[] _from = [], _to = [], _part = [];

	/// <summary>Whether a model has the bones of the game's soldiers.</summary>
	internal static bool Fits( Model model ) =>
		model?.Bones.AllBones.Any( bone => bone.Name.StartsWith( "ValveBiped.", StringComparison.OrdinalIgnoreCase ) ) == true;

	/// <summary>Moves a ragdoll's soldier. Runs every frame.</summary>
	internal void Update() => Update( Worn );

	/// <summary>Hides the other body, and moves the soldier and what they wear to its pose. Runs every frame.</summary>
	internal void Update( IReadOnlyList<SkinnedModelRenderer> worn )
	{
		if ( own.SceneModel is not { } body || !body.IsValid() || soldier.SceneModel is not { } shown || !shown.IsValid()
			|| SoldierPose.Of( own.Model, soldier.Model ) is not { } pose ) return;
		Hide();
		Fit( ref _from, own.Model.Bones.AllBones.Count );
		Fit( ref _to, soldier.Model.Bones.AllBones.Count );
		for ( var i = 0; i < _from.Length; i++ ) _from[i] = body.GetBoneWorldTransform( i );
		pose.Solve( _from, own.WorldScale.x, _to );
		for ( var i = 0; i < _to.Length; i++ ) shown.SetBoneWorldTransform( i, _to[i] );
		// The engine would work out the bounds from the bones that it posed itself, which are somewhere else, and stop drawing the soldier.
		var bounds = body.Bounds.Grow( 12 );
		shown.Bounds = bounds;
		shown.RenderingEnabled = true;

		foreach ( var item in worn )
		{
			// Bones with a name that the soldier has too go where the soldier's are.
			if ( !item.IsValid() || item.SceneModel is not { } model || !model.IsValid() ) continue;
			var bones = item.Model.Bones.AllBones;
			Fit( ref _part, bones.Count );
			foreach ( var bone in bones )
			{
				// A strap or a brim has bones of its own, which hang from the head's.
				var hang = bone.Parent is { } parent ? _part[parent.Index] : _to[0];
				_part[bone.Index] = soldier.Model.Bones.GetBone( bone.Name ) is { } same ? _to[same.Index]
					: hang.ToWorld( bone.Parent is { } from ? from.LocalTransform.ToLocal( bone.LocalTransform ) : bone.LocalTransform );
			}
			for ( var i = 0; i < _part.Length; i++ ) model.SetBoneWorldTransform( i, _part[i] );
			model.Bounds = bounds;
			model.RenderingEnabled = true;
		}

		static void Fit( ref Transform[] poses, int count )
		{
			if ( poses.Length != count ) poses = new Transform[count];
		}
	}

	/// <summary>Hides the other body and what it wears. They go on working. What the body holds isn't hidden.</summary>
	void Hide()
	{
		Conceal( own );
		foreach ( var part in Under ?? [] )
			if ( part.IsValid() ) Conceal( part );
		if ( Under is not null ) return;
		foreach ( var child in own.GameObject.Children )
		{
			if ( child == soldier.GameObject || !child.Tags.Has( "clothing" ) ) continue;
			if ( child.GetComponent<SkinnedModelRenderer>() is { } clothing ) Conceal( clothing );
		}
	}

	/// <summary>Hides one model and its shadow.</summary>
	void Conceal( SkinnedModelRenderer renderer )
	{
		// Hiding the model isn't enough: the player's own view keeps a copy that would still cast a shadow.
		if ( _hidden.TryAdd( renderer, renderer.RenderType ) || renderer.RenderType != ModelRenderer.ShadowRenderType.Off )
			renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		if ( renderer.SceneModel is { RenderingEnabled: true } model ) model.RenderingEnabled = false;
	}

	/// <summary>Shows everything again that this has hidden.</summary>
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
