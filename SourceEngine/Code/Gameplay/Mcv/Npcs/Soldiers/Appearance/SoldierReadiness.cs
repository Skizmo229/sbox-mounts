namespace Source1.Mcv;

/// <summary>
/// Finds out whether the engine can draw a soldier with everything that they wear. It only starts to prepare a model once it is to be
/// drawn, so a hat that stayed hidden until the body is there would appear up to a second after the bare head.
/// </summary>
internal sealed class SoldierReadiness
{
	readonly HashSet<Model> _drawable = [];

	/// <summary>Has to be asked every frame until it is true.</summary>
	internal bool IsReady( SkinnedModelRenderer body, IEnumerable<SkinnedModelRenderer> worn )
	{
		var isReady = true;
		foreach ( var part in worn.Prepend( body ) )
		{
			if ( !part.IsValid() || part.Model is not { IsError: false } model || _drawable.Contains( model ) ) continue;
			if ( ModelRenderProbe.CanDraw( model ) ) _drawable.Add( model );
			else isReady = false;
		}
		return isReady;
	}

	/// <summary>For another body, or for one that nobody has seen for a while.</summary>
	internal void Reset() => _drawable.Clear();
}
