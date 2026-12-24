using System;

namespace Source1;

// The volumes that no strike can be called into.
partial class MapLoader
{
	/// <summary>Loads Military Conflict: Vietnam's func_airstrike_blocker, a volume that binoculars can't call a strike into.</summary>
	private sealed class StrikeBlockerLoader : EntityLoader
	{
		public override bool SupportsSkybox => false;
		public override void Load( EntityBuilder builder, MapEntity entity ) => builder.BuildStrikeBlocker( entity );
	}

	private sealed partial class EntityBuilder
	{
		public void BuildStrikeBlocker( MapEntity entity )
		{
			if ( BrushBounds( entity ) is not { } bounds ) return;
			var go = new GameObject( World, false, entity.Get( "targetname", "func_airstrike_blocker" ) );
			go.LocalPosition = bounds.Center;
			go.AddComponent<Mcv.StrikeBlocker>().Size = bounds.Size;
			go.Enabled = true;
		}
	}
}
