namespace Source1;

// Limits how many of a costly particle system play at once.
static partial class MountedEffects
{
	/// <summary>
	/// The prefab of a particle system, or of its cheaper replacement while as many of it are playing as <see cref="SourceParticleLimit"/>
	/// allows.
	/// </summary>
	static GameObject FindPrefabWithinLimit( string name, string mountName )
	{
		var prefab = Prefab( name, mountName );
		if ( !prefab.IsValid() || prefab.GetComponent<SourceParticleLimit>( true ) is not { } limit
			|| Game.ActiveScene is not { } scene ) return prefab;
		return scene.GetAllComponents<SourceParticleLimit>().Count( playing => playing.SystemName == limit.SystemName ) >= limit.MaxCount
			? Prefab( limit.Replacement, mountName ) ?? prefab : prefab;
	}
}
