namespace Source1.Mcv;

/// <summary>How guns shoot in the hands of soldiers and other NPCs.</summary>
public partial class Firearm
{
	/// <summary>
	/// Share of the damage that a player takes from an NPC. The game's guns kill in two or three hits, and NPCs hardly ever miss a player who
	/// stands still. Each other they hurt as much as a player would.
	/// </summary>
	const float PlayerDamageScale = Css.Rules.NpcDamageScale;
	/// <summary>How far a soldier has the sights up with a rifle that fires slowly, where every shot counts.</summary>
	const float PreciseAimFraction = 0.75f;
	/// <summary>The same for all other guns.</summary>
	const float QuickAimFraction = 0.3f;
	/// <summary>How far past the muzzle somebody counts as too close for it, in inches.</summary>
	const float MuzzleClearance = 16;

	/// <summary>Full angle of an NPC's spread cone, in degrees.</summary>
	Vector2 GetNpcSpread( WeaponScriptData script )
	{
		var isPrecise = script.WeaponType?.ToLowerInvariant() is "sniperrifle" or "ptrd" or "boltactionrifle";
		return Vector2.One * (script.GetSpread( FireMode, isPrecise ? PreciseAimFraction : QuickAimFraction, false ) * SpreadScale);
	}

	/// <summary>
	/// Where an NPC's bullet starts and goes. That is from the muzzle, unless an enemy is so close that the muzzle is inside or behind them,
	/// where a bullet would miss. Then it goes from the eyes to that enemy.
	/// </summary>
	Ray GetNpcAim( Ray aim )
	{
		if ( Holder is not Sandbox.Npcs.BaseNpc npc ) return aim;
		var eye = npc.EyePosition;
		var near = Scene.Trace.Ray( eye, aim.Position + aim.Forward * MuzzleClearance ).UseHitboxes()
			.IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( TraceTags.NonTarget ).Run();
		var isEnemy = near.Hit && Npcs.IsCharacter( near.GameObject )
			&& npc.GetDisposition( near.GameObject.Root ) == Sandbox.Npcs.Disposition.Hostile;
		return isEnemy ? new( eye, (near.HitPosition - eye).Normal ) : aim;
	}

	/// <summary>The share of this weapon's damage that somebody takes.</summary>
	private protected float GetVictimDamageScale( GameObject victim ) =>
		NpcControlled && victim?.GetComponentInParent<PlayerController>() is { IsValid: true } ? PlayerDamageScale : 1;
}
