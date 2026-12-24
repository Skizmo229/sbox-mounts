namespace Source1.Mcv;

/// <summary>
/// Shows the arms of the player's own body on a first-person weapon, instead of the soldier's arms that the game has there. It draws a copy
/// of the player's whole body, whatever body that is, and of the sleeves and gloves on it. Everything but the arms is shrunk to nothing.
/// </summary>
/// <param name="view">The renderer of the weapon in the player's view.</param>
internal sealed class OwnArms( SkinnedModelRenderer view )
{
	/// <summary>A renderer of the body or of something it wears, its copy, and what the copy was made from.</summary>
	sealed record Part( SkinnedModelRenderer From, SkinnedModelRenderer Copy, Model Model, ulong Groups, string Skin );

	readonly List<Part> _parts = [];
	/// <summary>
	/// Where the bones are in the world: the soldier's on the weapon, the body's, and those of the part that is posed now.
	/// </summary>
	Transform[] _soldierPose = [], _bodyPose = [], _partPose = [];
	/// <summary>The body that the copies were made from.</summary>
	SkinnedModelRenderer _body;

	/// <summary>Whether there are arms to show. For that the body needs arms like a person's.</summary>
	internal bool IsReady { get; private set; }

	/// <summary>Makes the copies, and makes them again when the body or its clothes have changed. Runs each frame.</summary>
	/// <param name="body">The body whose arms are shown, or null for none.</param>
	internal void Update( SkinnedModelRenderer body )
	{
		if ( body?.Model is not { IsError: false } model || ArmsPose.Of( view.Model, model ) is null )
		{
			Clear();
			return;
		}
		if ( IsCurrent( body ) ) return;
		Clear();
		_body = body;
		foreach ( var part in Seen( body ) ) _parts.Add( new( part, Copy( part ), part.Model, part.BodyGroups, part.MaterialGroup ) );
	}

	/// <summary>The body, and those of its clothes that have arms.</summary>
	static IEnumerable<SkinnedModelRenderer> Seen( SkinnedModelRenderer body )
	{
		yield return body;
		foreach ( var child in body.GameObject.Children )
		{
			if ( !child.Tags.Has( "clothing" ) ) continue;
			if ( child.GetComponent<SkinnedModelRenderer>() is { Model: { IsError: false } model } worn && ArmsPose.HasArms( model ) )
				yield return worn;
		}
	}

	/// <summary>Whether the copies still look like the body and its clothes.</summary>
	bool IsCurrent( SkinnedModelRenderer body )
	{
		if ( _body != body ) return false;
		var count = 0;
		foreach ( var part in Seen( body ) )
		{
			if ( count >= _parts.Count || _parts[count] is not { Copy.IsValid: true } known ) return false;
			if ( known.From != part || known.Model != part.Model
				|| known.Groups != part.BodyGroups || known.Skin != part.MaterialGroup ) return false;
			count++;
		}
		return count == _parts.Count;
	}

	/// <summary>Makes a copy of a renderer that is drawn the way the weapon is. It stays hidden until <see cref="Show"/>.</summary>
	SkinnedModelRenderer Copy( SkinnedModelRenderer from )
	{
		var go = new GameObject( view.GameObject, false, "own arms" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved;
		var copy = go.AddComponent<SkinnedModelRenderer>();
		copy.UseAnimGraph = false;
		copy.CopyFrom( from );
		copy.MaterialOverride = from.MaterialOverride;
		copy.RenderType = ModelRenderer.ShadowRenderType.Off;
		copy.RenderOptions.Game = view.RenderOptions.Game;
		copy.RenderOptions.Overlay = view.RenderOptions.Overlay;
		go.Enabled = true;
		for ( var i = 0; i < from.Materials.Count; i++ )
			if ( from.Materials.GetOverride( i ) is { } material ) copy.Materials.SetOverride( i, material );
		// These say how old and how dark the skin of an avatar is.
		foreach ( var name in (string[])["skin_age", "skin_tint"] )
			if ( from.Attributes.GetFloat( name, float.MinValue ) is var value and > float.MinValue ) copy.Attributes.Set( name, value );
		if ( copy.SceneModel is { } model ) model.RenderingEnabled = false;
		return copy;
	}

	/// <summary>
	/// Puts the arms where the weapon's animations have the soldier's. It has to run after the engine has posed the weapon.
	/// </summary>
	internal void Pose()
	{
		if ( _parts.Count == 0 || !_body.IsValid() || view.SceneModel is not { } weapon || !weapon.IsValid() ) return;
		if ( ArmsPose.Of( view.Model, _body.Model ) is not { } pose ) return;
		Fit( ref _soldierPose, view.Model.BoneCount );
		Fit( ref _bodyPose, _body.Model.BoneCount );
		for ( var i = 0; i < _soldierPose.Length; i++ ) _soldierPose[i] = weapon.GetBoneWorldTransform( i );
		pose.Solve( _soldierPose, _bodyPose );
		// The engine works out a model's bounds from the bones it posed itself. For the copies that is a body that stands with its arms at
		// its sides, so they get the bounds of the weapon, with some room for the arms.
		var bounds = weapon.Bounds.Grow( 32 );
		foreach ( var part in _parts )
		{
			if ( !part.Copy.IsValid() || part.Copy.SceneModel is not { } arms || !arms.IsValid() ) continue;
			var bones = part.Model.Bones.AllBones;
			Fit( ref _partPose, bones.Count );
			foreach ( var bone in bones )
				_partPose[bone.Index] = part.From == _body ? _bodyPose[bone.Index] : PlaceWorn( bone, pose );
			for ( var i = 0; i < _partPose.Length; i++ ) arms.SetBoneWorldTransform( i, _partPose[i] );
			arms.Bounds = bounds;
		}
		IsReady = true;

		static void Fit( ref Transform[] poses, int count )
		{
			if ( poses.Length != count ) poses = new Transform[count];
		}
	}

	/// <summary>
	/// Where a bone of something the body wears goes. Most have the name of a bone of the body and go with that. Clothes can also have
	/// bones of their own, which hang from the others.
	/// </summary>
	Transform PlaceWorn( BoneCollection.Bone bone, ArmsPose pose )
	{
		if ( _body.Model.Bones.GetBone( bone.Name ) is { } same ) return _bodyPose[same.Index];
		if ( bone.Parent is not { } parent ) return pose.Nowhere( _bodyPose ).ToWorld( bone.LocalTransform );
		return _partPose[parent.Index].ToWorld( parent.LocalTransform.ToLocal( bone.LocalTransform ) );
	}

	/// <summary>Shows or hides the copies, as the weapon is shown or hidden.</summary>
	internal void Show( bool shown )
	{
		foreach ( var part in _parts )
		{
			if ( !part.Copy.IsValid() || part.Copy.SceneModel is not { } arms || !arms.IsValid() ) continue;
			if ( arms.RenderingEnabled != shown ) arms.RenderingEnabled = shown;
		}
	}

	/// <summary>Removes the copies.</summary>
	internal void Clear()
	{
		foreach ( var part in _parts )
			if ( part.Copy.IsValid() ) part.Copy.GameObject.Destroy();
		_parts.Clear();
		_body = null;
		IsReady = false;
	}
}
