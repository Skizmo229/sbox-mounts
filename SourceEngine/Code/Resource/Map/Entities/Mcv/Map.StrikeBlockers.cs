using System;

namespace Source1;

// Volumes that binoculars can't call a strike into (func_airstrike_blocker).
partial class MapLoader
{
	private sealed class StrikeBlockerLoader : EntityLoader
	{
		public override bool SupportsSkybox => false;
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildStrikeBlocker( entity );
	}

	private sealed partial class EntityBuilder
	{
		public void BuildStrikeBlocker( MapEntity entity )
		{
			if ( CreateVolume( entity, "func_airstrike_blocker" ) is not var (go, size) ) return;
			go.AddComponent<Mcv.StrikeBlocker>().Size = size;
			go.Enabled = true;
		}
	}
}
