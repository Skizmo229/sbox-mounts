using System;

namespace Source1.Mcv;

/// <summary>
/// Hides what a soldier wears and holds until their body can be seen as well. The model of a body holds every choice of clothes and gear,
/// some 600,000 vertices, and the engine draws nothing of it before all of it is ready. That takes one to four seconds for the first
/// soldier with a face, and again once nobody has had that face for a while. A hat and a gun are ready at once, and would hang in the air.
/// </summary>
internal sealed class SoldierEntrance
{
	/// <summary>What is hidden now.</summary>
	readonly List<ModelRenderer> _hidden = [];
	readonly SoldierReadiness _readiness = new();
	// The body's model, whether the engine can draw the soldier, and whether everything is shown.
	Model _model;
	bool _drawn, _done;

	/// <summary>Hides or shows the soldier's things. Runs every frame.</summary>
	/// <param name="root">The soldier, with everything that hangs on them.</param>
	internal void Update( GameObject root, SkinnedModelRenderer body )
	{
		if ( Application.IsDedicatedServer || body?.Model is not { IsError: false } model ) return;
		if ( _model != model )
		{
			(_model, _drawn, _done) = (model, false, false);
			_readiness.Reset();
		}
		if ( _done ) return;
		if ( !_drawn )
		{
			var clothes = root.GetComponentsInChildren<SkinnedModelRenderer>()
				.Where( worn => worn.BoneMergeTarget == body && IsClothing( worn.Model ) );
			_drawn = _readiness.Check( body, clothes );
		}
		// The body is also hidden while its animations load.
		if ( _drawn && body.SceneObject is { RenderingEnabled: true } )
		{
			_done = true;
			Reveal();
			return;
		}
		foreach ( var renderer in root.GetComponentsInChildren<ModelRenderer>() )
			if ( renderer != body && renderer.SceneObject is { } item && item.IsValid() && item.RenderingEnabled )
			{
				item.RenderingEnabled = false;
				_hidden.Add( renderer );
			}
	}

	static bool IsClothing( Model model ) => model?.ResourcePath?.Contains( "/models/player/", StringComparison.OrdinalIgnoreCase ) == true;

	/// <summary>
	/// Shows everything that was hidden, wherever it is by now: on the soldier, a gun that was dropped, or a hat on a corpse.
	/// </summary>
	internal void Reveal()
	{
		foreach ( var renderer in _hidden )
			if ( renderer.IsValid() && renderer.SceneObject is { } item && item.IsValid() ) item.RenderingEnabled = true;
		_hidden.Clear();
	}
}

/// <summary>
/// Finds out whether a soldier can be seen with everything that they wear. The engine only starts to get a model ready once it is to be
/// drawn. A hat that is hidden until the body is there would therefore appear up to a second after the bare head.
/// </summary>
internal sealed class SoldierReadiness
{
	/// <summary>The models that the engine is known to draw.</summary>
	readonly HashSet<Model> _drawn = [];

	/// <summary>Whether the engine can draw the body and everything on it. Has to be asked again until it says yes.</summary>
	/// <param name="worn">The models on the body.</param>
	internal bool Check( SkinnedModelRenderer body, IEnumerable<SkinnedModelRenderer> worn )
	{
		var isReady = true;
		foreach ( var part in worn.Prepend( body ) )
		{
			if ( !part.IsValid() || part.Model is not { IsError: false } model || _drawn.Contains( model ) ) continue;
			if ( BodyProbe.IsDrawn( model ) ) _drawn.Add( model );
			else isReady = false;
		}
		return isReady;
	}

	/// <summary>Forgets what is ready, for another body or for one that nobody has seen for a while.</summary>
	internal void Reset() => _drawn.Clear();
}
