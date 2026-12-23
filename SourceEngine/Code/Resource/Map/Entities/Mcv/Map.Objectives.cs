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
			if ( entity.Get( "classname" ) == "vietnam_conquest_point" ) builder.AddControlPoint( entity, instance );
		}
	}

	private sealed partial class EntityBuilder
	{
		/// <summary>Lets a conquest flag be captured from the box of the area that names it.</summary>
		public void AddControlPoint( MapEntity point, GameObject instance )
		{
			var zone = bsp.Entities.FirstOrDefault( entity => entity.Get( "classname" ) == "vietnam_conquest_area"
				&& string.Equals( entity.Get( "area_cap_name" ), point.Get( "targetname" ), StringComparison.OrdinalIgnoreCase ) );
			if ( zone?.Get( "model" ) is not { } path || !path.StartsWith( '*' ) || !int.TryParse( path.AsSpan( 1 ), out var index ) || index <= 0 || index >= bsp.Models.Length ) return;
			var toFlag = zone.Vector( "origin" ) - point.Vector( "origin" );
			Mcv.CaptureFlag.AddTo( World, instance, owner.Host.Ident, point, zone,
				new BBox( bsp.Models[index].Mins + toFlag, bsp.Models[index].Maxs + toFlag ) );
		}
	}
}
