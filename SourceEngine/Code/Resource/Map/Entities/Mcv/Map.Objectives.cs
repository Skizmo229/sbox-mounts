using System;

namespace Source1;

partial class MapLoader
{
	private sealed class ObjectiveLoader( Func<Mcv.MapObjectives, List<GameObject>> list ) : DynamicPropEntityLoader
	{
		protected override string InitialSequence( MapEntity entity, Model model ) => ModelSequences.Of( model ).All.FirstOrDefault()?.Name;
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
			if ( entity.Get( "classname" ) == "vietnam_conquest_point" ) builder.OfferToCapture( entity, instance );
		}
	}

	private sealed partial class EntityBuilder
	{
		/// <summary>Lets a conquest flag be captured, if there is anything for that.</summary>
		public void OfferToCapture( MapEntity point, GameObject instance ) => AddControlPoint( point, instance );
		partial void AddControlPoint( MapEntity point, GameObject instance );
	}
}
