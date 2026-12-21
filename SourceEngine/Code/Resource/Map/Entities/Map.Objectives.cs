using System;

namespace Source1;

partial class MapLoader
{
	private sealed class ObjectiveLoader( Func<Mcv.MapObjectives, List<GameObject>> list ) : ModelEntityLoader
	{
		public override void Load( EntityBuilder builder, MapEntity entity )
		{
			var instance = builder.BuildProp( Read( entity ), entity, animated: true );
			if ( !instance.IsValid() ) return;
			if ( Configure( entity, instance ) is { } animation ) builder.RegisterEntityIO( entity, animation );
			// Every player's game follows the setting by itself, so an objective needs no network object.
			instance.Parent = builder.World;
			instance.NetworkMode = NetworkMode.Snapshot;
			instance.Enabled = false;
			list( builder.World.GetOrAddComponent<Mcv.MapObjectives>() ).Add( instance );
		}
	}
}
