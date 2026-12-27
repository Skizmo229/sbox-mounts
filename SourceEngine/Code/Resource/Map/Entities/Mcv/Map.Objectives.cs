using System;

namespace Source1;

// Flags, explosives and crates of the game's modes.
partial class MapLoader
{
	/// <summary>An entity of one of the game's modes. It is hidden until a setting of <see cref="Mcv.MapObjectives"/> shows it.</summary>
	private sealed class ObjectiveLoader( Func<Mcv.MapObjectives, List<GameObject>> list ) : DynamicPropEntityLoader
	{
		protected override string InitialSequence( MapEntity entity, Model model ) => ModelSequences.Of( model ).All.FirstOrDefault()?.Name;
		public override void Load( EntityBuilder builder, MapEntity entity )
		{
			var instance = builder.BuildProp( Read( entity ), entity, animated: true );
			if ( !instance.IsValid() ) return;
			if ( Configure( entity, instance ) is { } animation ) builder.RegisterEntityIO( entity, animation );
			// Every machine reads the setting for itself, so the objective doesn't need to be a network object
			instance.Parent = builder.World;
			instance.NetworkMode = NetworkMode.Snapshot;
			instance.Enabled = false;
			list( builder.World.GetOrAddComponent<Mcv.MapObjectives>() ).Add( instance );
			if ( entity.Get( "classname" ) == "vietnam_conquest_point" ) builder.MakeCapturable( entity, instance );
		}
	}

	private sealed partial class EntityBuilder
	{
		/// <summary>Does nothing if the mount lacks the Objects part of its gameplay, which has the body of the other method.</summary>
		public void MakeCapturable( MapEntity point, GameObject instance ) => AddControlPoint( point, instance );
		partial void AddControlPoint( MapEntity point, GameObject instance );
	}
}
