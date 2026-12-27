namespace Source1.Mcv;

/// <summary>Ends particle effects of NPCs and of what they leave behind.</summary>
static class NpcEffects
{
	/// <summary>Ends a looping effect. Its last particles still live out.</summary>
	internal static void Stop( ref GameObject effect )
	{
		if ( effect.IsValid() ) Component.ITemporaryEffect.DisableLoopingEffects( effect );
		effect = null;
	}

	/// <summary>Detaches an effect from an object that is about to be destroyed, and lets its last particles fade.</summary>
	/// <param name="seconds">How long that takes.</param>
	internal static void DetachAndFade( GameObject effect, float seconds )
	{
		if ( !effect.IsValid() ) return;
		effect.SetParent( null, true );
		Component.ITemporaryEffect.DisableLoopingEffects( effect );
		effect.AddComponent<TemporaryEffect>().DestroyAfterSeconds = seconds;
	}
}
