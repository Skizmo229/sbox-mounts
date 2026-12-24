using System;

namespace Source1;

// Flags, explosives and crates of the game's modes.
partial class MapLoader
{
	/// <summary>
	/// Loads an entity that belongs to one of the game's modes, such as a flag. It is hidden until a setting of
	/// <see cref="Mcv.MapObjectives"/> shows it.
	/// </summary>
	/// <param name="list">Picks the list of <see cref="Mcv.MapObjectives"/> that the entity goes in.</param>
	private sealed class ObjectiveLoader( Func<Mcv.MapObjectives, List<GameObject>> list ) : DynamicPropEntityLoader
	{
		protected override string InitialSequence( MapEntity entity, Model model ) => ModelSequences.Of( model ).All.FirstOrDefault()?.Name;
		public override void Load( EntityBuilder builder, MapEntity entity )
		{
			var instance = builder.BuildProp( Read( entity ), entity, animated: true );
			if ( !instance.IsValid() ) return;
			if ( Configure( entity, instance ) is { } animation ) builder.RegisterEntityIO( entity, animation );
			// Every player's game reads the setting for itself, so the objective doesn't need to be a network object.
			instance.Parent = builder.World;
			instance.NetworkMode = NetworkMode.Snapshot;
			instance.Enabled = false;
			list( builder.World.GetOrAddComponent<Mcv.MapObjectives>() ).Add( instance );
			if ( entity.Get( "classname" ) == "vietnam_conquest_point" ) builder.OfferToCapture( entity, instance );
		}
	}

	private sealed partial class EntityBuilder
	{
		/// <summary>Lets a conquest flag be captured, if the mount has the objects part of its gameplay.</summary>
		public void OfferToCapture( MapEntity point, GameObject instance ) => AddControlPoint( point, instance );
		/// <summary>Implemented by the objects part. Without that part, the call does nothing.</summary>
		partial void AddControlPoint( MapEntity point, GameObject instance );
	}
}
