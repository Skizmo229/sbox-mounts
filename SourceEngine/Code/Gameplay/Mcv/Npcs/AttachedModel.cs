namespace Source1.Mcv;

/// <summary>A model of the game on a child object that each machine makes for itself, such as a hat.</summary>
static class AttachedModel
{
	/// <param name="modelPath">Path of the game's model. It loads in its own time.</param>
	/// <param name="followedBody">The body whose bones the model follows, or null.</param>
	internal static SkinnedModelRenderer Create( GameObject parent, string name, string mountName, string modelPath,
		SkinnedModelRenderer followedBody = null, bool isSaved = false )
	{
		var child = new GameObject( parent, false, name ) { NetworkMode = NetworkMode.Never };
		if ( !isSaved ) child.Flags |= GameObjectFlags.NotSaved;
		var renderer = child.AddComponent<SkinnedModelRenderer>();
		renderer.UseAnimGraph = false;
		if ( followedBody is not null ) renderer.BoneMergeTarget = followedBody;
		var mounted = child.AddComponent<MountedModel>();
		mounted.MountName = mountName;
		mounted.ModelPath = modelPath;
		mounted.Renderer = renderer;
		child.Enabled = true;
		return renderer;
	}
}
