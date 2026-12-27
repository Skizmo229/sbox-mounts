using System;

namespace Source1.Mcv;

/// <summary>
/// Hides what a soldier wears and holds until their body is drawn too. A body's model holds every choice of clothes and gear, some 600,000
/// vertices, and the engine draws nothing of it before all of it is ready. That takes one to four seconds for the first soldier with a
/// face, and again once nobody has had that face for a while. A hat and a gun are ready at once, and would hang in the air.
/// </summary>
internal sealed class SoldierReveal
{
	readonly List<ModelRenderer> _hidden = [];
	readonly SoldierReadiness _readiness = new();
	/// <summary>The body's model that the two flags are about.</summary>
	Model _model;
	bool _isDrawable;
	bool _isRevealed;

	/// <summary>Call every frame.</summary>
	/// <param name="root">The soldier, with everything that hangs on them.</param>
	internal void Update( GameObject root, SkinnedModelRenderer body )
	{
		if ( Application.IsDedicatedServer || body?.Model is not { IsError: false } model ) return;
		if ( _model != model )
		{
			(_model, _isDrawable, _isRevealed) = (model, false, false);
			_readiness.Reset();
		}
		if ( _isRevealed ) return;
		if ( !_isDrawable )
		{
			var clothes = root.GetComponentsInChildren<SkinnedModelRenderer>()
				.Where( worn => worn.BoneMergeTarget == body && IsClothing( worn.Model ) );
			_isDrawable = _readiness.IsReady( body, clothes );
		}
		// The body is also hidden while its animations load.
		if ( _isDrawable && body.SceneObject is { RenderingEnabled: true } )
		{
			_isRevealed = true;
			ShowAll();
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

	/// <summary>Shows everything that was hidden, wherever it is by now, such as a dropped gun or the hat of a corpse.</summary>
	internal void ShowAll()
	{
		foreach ( var renderer in _hidden )
			if ( renderer.IsValid() && renderer.SceneObject is { } item && item.IsValid() ) item.RenderingEnabled = true;
		_hidden.Clear();
	}
}
