namespace Source1.Mcv;

/// <summary>What the prefabs of all objects to place have in common.</summary>
internal static class PlaceablePrefab
{
	/// <summary>Gives a prefab a solid model, sends it to all players, and lets the Sandbox game's remover delete it.</summary>
	/// <param name="holder">What to put the model on: the prefab's root, or an object below it that moves the model.</param>
	internal static void AddBody( EntityPrefab prefab, GameObject holder )
	{
		prefab.Root.NetworkMode = NetworkMode.Object;
		prefab.Root.Tags.Add( "removable" );
		prefab.AddModel( holder );
		prefab.Model.Collider = holder.AddComponent<ModelCollider>();
	}
}
