namespace Source1.Mcv;

/// <summary>
/// Shows the arms of the player's own body on a first-person weapon instead of the soldier's arms. It draws a copy of the whole body,
/// whatever body that is, and of the sleeves and gloves on it, and shrinks everything but the arms to nothing.
/// </summary>
/// <param name="view">The renderer of the weapon in the player's view.</param>
internal sealed class OwnArms( SkinnedModelRenderer view )
{
	/// <summary>The body or something it wears, its copy, and what the copy was made from.</summary>
	sealed record Part( SkinnedModelRenderer Source, SkinnedModelRenderer Copy, Model Model, ulong BodyGroups, string Skin );

	readonly List<Part> _parts = [];
	/// <summary>World transforms of the soldier's bones on the weapon.</summary>
	Transform[] _soldierPose = [];
	/// <summary>The same for the player's body.</summary>
	Transform[] _bodyPose = [];
	/// <summary>The same for the part that is being posed.</summary>
	Transform[] _partPose = [];
	/// <summary>The body that the copies were made from.</summary>
	SkinnedModelRenderer _body;

	/// <summary>
	/// Whether there are arms to show, which they are once they have been posed. The body needs arms and fingers like a person's for that.
	/// </summary>
	internal bool IsReady { get; private set; }

	/// <summary>Runs every frame. Makes new copies when the body or its clothes have changed.</summary>
	/// <param name="body">Null for none.</param>
	internal void Update( SkinnedModelRenderer body )
	{
		if ( body?.Model is not { IsError: false } model || ArmRetargeter.Get( view.Model, model ) is null )
		{
			Clear();
			return;
		}
		if ( IsCurrent( body ) ) return;
		Clear();
		_body = body;
		foreach ( var part in FindParts( body ) )
			_parts.Add( new( part, CreateCopy( part ), part.Model, part.BodyGroups, part.MaterialGroup ) );
	}

	/// <summary>The body, and those of its clothes that have arms.</summary>
	static IEnumerable<SkinnedModelRenderer> FindParts( SkinnedModelRenderer body )
	{
		yield return body;
		foreach ( var child in body.GameObject.Children )
		{
			if ( !child.Tags.Has( "clothing" ) ) continue;
			if ( child.GetComponent<SkinnedModelRenderer>() is { Model: { IsError: false } model } worn && ArmRetargeter.HasArms( model ) )
				yield return worn;
		}
	}

	/// <summary>Whether the copies still look like the body and its clothes.</summary>
	bool IsCurrent( SkinnedModelRenderer body )
	{
		if ( _body != body ) return false;
		var count = 0;
		foreach ( var part in FindParts( body ) )
		{
			if ( count >= _parts.Count || _parts[count] is not { Copy.IsValid: true } known ) return false;
			if ( known.Source != part || known.Model != part.Model
				|| known.BodyGroups != part.BodyGroups || known.Skin != part.MaterialGroup ) return false;
			count++;
		}
		return count == _parts.Count;
	}

	/// <summary>A copy that is drawn the way the weapon is. It stays hidden until <see cref="SetVisible"/>.</summary>
	SkinnedModelRenderer CreateCopy( SkinnedModelRenderer from )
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
		// Age and color of an avatar's skin
		foreach ( var name in (string[])["skin_age", "skin_tint"] )
			if ( from.Attributes.GetFloat( name, float.MinValue ) is var value and > float.MinValue ) copy.Attributes.Set( name, value );
		if ( copy.SceneModel is { } model ) model.RenderingEnabled = false;
		return copy;
	}

	/// <summary>Moves the arms to the soldier's. Has to run after the engine has posed the weapon.</summary>
	internal void Pose()
	{
		if ( _parts.Count == 0 || !_body.IsValid() || view.SceneModel is not { } weapon || !weapon.IsValid() ) return;
		if ( ArmRetargeter.Get( view.Model, _body.Model ) is not { } retargeter ) return;
		Resize( ref _soldierPose, view.Model.BoneCount );
		Resize( ref _bodyPose, _body.Model.BoneCount );
		for ( var i = 0; i < _soldierPose.Length; i++ ) _soldierPose[i] = weapon.GetBoneWorldTransform( i );
		retargeter.Solve( _soldierPose, _bodyPose );
		// The engine works out bounds from the bones that it posed itself, which for the copies is a body that stands with its arms down.
		// So they get the bounds of the weapon, with some room for the arms.
		var bounds = weapon.Bounds.Grow( 32 );
		foreach ( var part in _parts )
		{
			if ( !part.Copy.IsValid() || part.Copy.SceneModel is not { } arms || !arms.IsValid() ) continue;
			var bones = part.Model.Bones.AllBones;
			Resize( ref _partPose, bones.Count );
			foreach ( var bone in bones )
				_partPose[bone.Index] = part.Source == _body ? _bodyPose[bone.Index] : PoseClothingBone( bone, retargeter );
			for ( var i = 0; i < _partPose.Length; i++ ) arms.SetBoneWorldTransform( i, _partPose[i] );
			arms.Bounds = bounds;
		}
		IsReady = true;

		static void Resize( ref Transform[] poses, int count )
		{
			if ( poses.Length != count ) poses = new Transform[count];
		}
	}

	/// <summary>Most bones of clothes are named after a bone of the body and go with it. The others hang from those.</summary>
	Transform PoseClothingBone( BoneCollection.Bone bone, ArmRetargeter retargeter )
	{
		if ( _body.Model.Bones.GetBone( bone.Name ) is { } same ) return _bodyPose[same.Index];
		if ( bone.Parent is not { } parent ) return retargeter.ComputeHiddenTransform( _bodyPose ).ToWorld( bone.LocalTransform );
		return _partPose[parent.Index].ToWorld( parent.LocalTransform.ToLocal( bone.LocalTransform ) );
	}

	internal void SetVisible( bool shown )
	{
		foreach ( var part in _parts )
		{
			if ( !part.Copy.IsValid() || part.Copy.SceneModel is not { } arms || !arms.IsValid() ) continue;
			if ( arms.RenderingEnabled != shown ) arms.RenderingEnabled = shown;
		}
	}

	internal void Clear()
	{
		foreach ( var part in _parts )
			if ( part.Copy.IsValid() ) part.Copy.GameObject.Destroy();
		_parts.Clear();
		_body = null;
		IsReady = false;
	}
}
