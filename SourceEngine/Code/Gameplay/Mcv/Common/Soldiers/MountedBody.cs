namespace Source1.Mcv;

/// <summary>Bodies with one of the game's models that something other than an animation graph poses.</summary>
internal static class MountedBody
{
	/// <summary>Puts a model on an object, which should be disabled until this is done. The model loads in the background.</summary>
	/// <param name="modelPath">The model's path in the game.</param>
	internal static SkinnedModelRenderer AddTo( GameObject holder, string modelPath )
	{
		var renderer = holder.AddComponent<SkinnedModelRenderer>();
		renderer.UseAnimGraph = false;
		var mounted = holder.AddComponent<MountedModel>();
		(mounted.MountName, mounted.ModelPath, mounted.Renderer) = (McvMount.Ident, modelPath, renderer);
		return renderer;
	}
}
