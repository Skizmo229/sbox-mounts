using System;

namespace Source1;

// What a mount does with props beyond placing them.
partial class MapLoader
{
	/// <summary>Turns a prop into something to use, if its mount has a use for the model. Returns the component for it, or null.</summary>
	private static Component AddPropUse( MapEntity entity, GameObject instance, Model model )
	{
		var mount = Sandbox.Mounting.Directory.Get( MountContent.Of( model ) ) as SourceGameMount;
		if ( mount?.GetPropInteraction( model ) is not { } addInteraction ) return null;
		MakePressable( entity, instance );
		return addInteraction( instance );
	}

	/// <summary>Lets a player press use on a prop, even on one without collision.</summary>
	private static void MakePressable( MapEntity entity, GameObject instance )
	{
		MakeNetworkRoot( instance );
		if ( entity.Integer( "solid", 6 ) != 0 ) return;
		var trigger = instance.AddComponent<ModelCollider>();
		trigger.IsTrigger = true;
		trigger.Static = true;
		trigger.Model = instance.GetComponent<ModelRenderer>().Model;
	}

	private sealed partial class EntityBuilder
	{
		private readonly Dictionary<string, bool> passableModels = new( StringComparer.OrdinalIgnoreCase );

		/// <summary>Some leaves only have a collision shape to block the view of bots. Neither people nor bullets stop at them.</summary>
		private bool IsPassableModel( string path )
		{
			if ( passableModels.TryGetValue( path, out var known ) ) return known;
			if ( !owner.Host.TryOpenContentFile( path, owner.ContentRoot, out var stream ) ) return false;
			using ( stream ) return passableModels[path] = !MdlFile.HasSolidContents( stream );
		}

		private bool IsPassableProp( MapProp prop, string path ) =>
			prop.Solid != 0 && prop.Physics == PropPhysics.Static && owner.Host.RespectsPropContents && IsPassableModel( path );

		/// <summary>Loose debris doesn't stop characters, and props fade out at the distance that the map gives them.</summary>
		private void AddPropExtras( MapProp prop, GameObject instance )
		{
			if ( owner.Host.LimitsDebrisCollision && instance.Tags.Has( Hl2.ZombieProps.DebrisTag, false ) )
				instance.Tags.Add( SourceGameMount.WorldCollisionOnlyTag );
			if ( prop.FadeDistance <= 0 || skybox || !owner.Host.FadesDistantProps ) return;
			var fade = instance.AddComponent<PropFade>();
			fade.EndDistance = prop.FadeDistance;
			fade.StartDistance = prop.FadeStart;
		}
	}
}
