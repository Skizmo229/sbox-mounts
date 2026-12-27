namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// Puts the fish of a map's func_fish_pool in its water. Only the map with the hospital has one. It names four kinds of fish, each a
	/// model and a skin, for three fish. The game picks a kind for each fish but then makes all of them the first kind. Here they are as
	/// the map asks.
	/// </summary>
	/// <param name="placed">Receives the last fish.</param>
	partial void StockFishPool( MapEntity pool, GameObject world, ref Component placed )
	{
		var prefab = GameObject.GetPrefab( $"mount://{Ident}/entities/npcs/animal_fish.prefab" );
		var kinds = new[] { "", "2", "3", "4" }.Select( n => (Model: pool.Get( $"model{n}" ), Skin: pool.Integer( $"skin{n}" )) )
			.Where( kind => !string.IsNullOrEmpty( kind.Model ) ).ToArray();
		if ( !prefab.IsValid() || kinds.Length == 0 ) return;
		var count = pool.Integer( "fish_count" );
		for ( var i = 0; i < count; i++ )
		{
			// Enabled at the end, once everything about the fish is set.
			var obj = prefab.Clone( new CloneConfig { Parent = world, StartEnabled = false } );
			obj.Name = pool.Get( "targetname", "func_fish_pool" );
			// All start in the middle of the pool, each facing another way.
			var facing = Rotation.FromYaw( pool.Angles.yaw + 360f * i / count );
			obj.LocalTransform = new( pool.Vector( "origin" ) + facing.Forward * 10, facing );
			var fish = obj.GetComponent<Fish>( true );
			var kind = kinds[i % kinds.Length];
			fish.ModelChoices = [kind.Model];
			fish.Skin = kind.Skin;
			fish.WanderRadius = pool.Number( "max_range", fish.WanderRadius );
			placed = fish;
			obj.Parent = world.Scene;
			obj.NetworkMode = NetworkMode.Object;
			obj.Enabled = true;
		}
	}
}
