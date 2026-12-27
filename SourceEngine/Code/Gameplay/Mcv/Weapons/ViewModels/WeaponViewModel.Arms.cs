namespace Source1.Mcv;

/// <summary>
/// The arms on a view model, which has none of its own: a soldier's, in the uniform that the player wears, or those of the player's own
/// body.
/// </summary>
public sealed partial class WeaponViewModel
{
	OwnArms _ownArms;
	/// <summary>What the soldier's arms were last dressed for.</summary>
	(Model Arms, Model Soldier, string Skin, ulong Parts, Color Dye) _dressedArms;

	/// <summary>The uniform of the game's that the player wears, or null.</summary>
	IUniform Uniform => IUniform.FindOn( HeldWeapon?.Holder?.GameObject );

	private protected override SkinnedModelRenderer ArmsBodyRenderer =>
		Uniform?.Body is { IsValid: true, Model: not null } soldier ? soldier : base.ArmsBodyRenderer;

	void UpdateArms()
	{
		ApplyUniformToArms();
		// Players in one of the game's uniforms keep the soldier's arms.
		if ( Renderer.IsValid() )
			(_ownArms ??= new( Renderer )).Update( OwnArmsSystem.UseOwnArms && Uniform is null ? base.ArmsBodyRenderer : null );
		UpdateArmsVisibility();
	}

	/// <summary>Gives the soldier's arms the sleeves, gloves and color of the wearer's uniform.</summary>
	void ApplyUniformToArms()
	{
		if ( MergedRenderer is not { Model: { IsError: false } arms } renderer ) return;
		var soldier = ArmsBodyRenderer;
		var worn = (arms, soldier?.Model, soldier?.MaterialGroup, soldier?.BodyGroups ?? 0, Dye: Uniform?.Dye ?? Color.White);
		if ( worn == _dressedArms ) return;
		_dressedArms = worn;
		SoldierHands.ApplyUniform( renderer, soldier );
		ClothDye.Apply( renderer, worn.Dye, McvMount.Ident );
	}

	/// <summary>
	/// Hides the arms with the weapon, and the soldier's while the player's own are shown. A hidden weapon, such as one whose clips are
	/// still loading, gives the arms no pose, so they would show by themselves for a moment.
	/// </summary>
	void UpdateArmsVisibility()
	{
		var shown = Renderer?.SceneModel is { } model && model.IsValid() && model.RenderingEnabled;
		var own = _ownArms?.IsReady == true;
		_ownArms?.SetVisible( shown && own );
		if ( MergedRenderer?.SceneModel is not { } arms || !arms.IsValid() ) return;
		if ( arms.RenderingEnabled != (shown && !own) ) arms.RenderingEnabled = shown && !own;
	}

	internal void PoseOwnArms() => _ownArms?.Pose();
}
