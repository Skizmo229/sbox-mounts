using System;
using Sandbox.Npcs.Layers;
using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>
/// The game's living animals. MCV's server has one class for living animals, CChicken, which is its chicken and, in another mode, its
/// rat. It hears shots and bullet impacts, follows a player who uses it, and bursts apart in an explosion. Its chicken has 45 health. The
/// rooster and the water buffalo are props in the game, but here they are alive too. The game's fish are another class, CFish, and only
/// one of its maps has them. The elephant is left out because it only has an idle clip, and so are the flocks of crows and seagulls,
/// which have one still clip for a whole flock.
/// </summary>
[Library]
public static class MilitaryConflictVietnamAnimals
{
	/// <summary>The animals' titles start with this, so that they stand together in the Sandbox game's list of NPCs.</summary>
	internal const string Prefix = "Animal: ";

	/// <summary>An animal that walks on land.</summary>
	/// <param name="body">The width, depth and height of the box that bullets and movement use, in inches.</param>
	/// <param name="configure">Sets what is different for this animal.</param>
	/// <param name="facing">Which way the model in the file points, in degrees from ahead.</param>
	/// <param name="zoom">How large the animal is in the spawn menu's picture. See <see cref="MenuPicture"/>.</param>
	static EntityDefinition Kind( string name, string title, string description, string model,
		(string Idle, string Walk, string Run) clips, float health, Vector3 body, Action<Animal> configure, float facing = 0,
		float zoom = MenuPicture.BeingZoom ) =>
		new( Rounds.Mount, EntityKind.Npc, $"animal_{name}", Prefix + title, model, clips.Idle )
		{
			Description = description,
			Build = p =>
			{
				var animal = p.Npc<Animal>();
				animal.Health = animal.MaxHealth = health;
				(animal.Idle, animal.Move, animal.Run) = clips;
				animal.Attack = null;
				animal.EyeHeight = body.z * 0.8f;
				configure( animal );
				p.Navigation( radius: MathF.Min( body.x, body.y ) * 0.5f, height: body.z );
				p.BoxAt( Vector3.Up * (body.z * 0.5f), body );
				var senses = p.Root.GetComponent<SensesLayer>( true );
				senses.SightRange = 1024;
				p.Root.AddComponent<AnimalInstinct>();
				(MenuPicture.Being with { Zoom = zoom }).Set( p.Root, facing );
			}
		};

	/// <summary>All animals, for the spawn menu.</summary>
	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> All()
	{
		if ( !Gameplay.Npcs ) yield break;
		yield return Kind( "chicken", "Chicken", "Pecks about, runs from gunfire, follows you if you use it",
			model: "models/animals/chicken.mdl",
			clips: ("idle01", "walk01", "run01"), health: 45, body: new( 20, 20, 24 ), chicken =>
		{
			chicken.Calls = "Vietnam_Creature_Chicken";
			chicken.Friendly = true;
			chicken.Bursts = true;
			chicken.ShyDistance = 100;
		}, zoom: 1.5f );

		// The rooster isn't alive in the game. Here it has the chicken's ways and voice.
		yield return Kind( "rooster", "Rooster", "Struts about, runs from gunfire, follows you if you use it",
			model: "models/animals/rooster.mdl",
			clips: ("idle01", "walk01", "run01"), health: 45, body: new( 20, 20, 26 ), rooster =>
		{
			rooster.Calls = "Vietnam_Creature_Chicken";
			rooster.Friendly = true;
			rooster.Bursts = true;
			rooster.ShyDistance = 100;
		}, zoom: 1.43f );

		// The buffalo is a prop in the game. Here it grazes, runs from gunfire and rams whoever hurts it. The
		// numbers of its health and its ram are ours.
		yield return Kind( "buffalo", "Water Buffalo", "Grazes, runs from gunfire, and charges whoever hurts it",
			model: "models/props_critters/buffalo.mdl",
			clips: ("idle", "walk_loop", "run_loop"), health: 400, body: new( 64, 64, 72 ), buffalo =>
		{
			buffalo.Calls = "Vietnam_Creature_Buffalo";
			buffalo.Charges = true;
			buffalo.RamDamage = 40;
			buffalo.ShyDistance = 0;
			buffalo.HearingRange = 2000;
			buffalo.WanderRadius = 384;
		}, zoom: 1.8f );

		// The rat is MCV's chicken class in its rat mode, with the voice of the zombie rat. Its health is our guess.
		yield return Kind( "rat", "Rat", "Scurries about and away from anyone who comes near",
			model: "models/props_critters/rat.mdl",
			clips: ("idle", "walk", "run01"), health: 10, body: new( 14, 14, 12 ), rat =>
		{
			rat.Calls = "Vietnam_Zombie_Rat";
			rat.Bursts = true;
			rat.PassesWires = true;
			rat.ShyDistance = 180;
			rat.WanderRadius = 192;
		}, facing: -90, zoom: 2.15f );

		yield return new( Rounds.Mount, EntityKind.Npc, "animal_fish", Prefix + "Fish", "models/animals/fish01.mdl", "swim" )
		{
			Description = "Swims about in water, darts off from gunfire and people, and can't live on land",
			Build = p =>
			{
				var fish = p.Npc<Fish>();
				// The game's fish dies of any hit.
				fish.Health = fish.MaxHealth = 1;
				(fish.Idle, fish.Move, fish.Attack) = ("idle", "swim", null);
				fish.Aquatic = true;
				fish.Locomotion = CreatureNpc.Locomotions.Flying;
				fish.EyeHeight = 0;
				fish.BloodImpactParticle = "vietnam_fish_impact";
				fish.Bodies = [.. Enumerable.Range( 1, 3 ).Select( i => $"models/animals/fish0{i}.mdl" )];
				p.Root.AddComponent<FishSwim>();
				p.BoxAt( fish.Frame.Center, fish.Frame.Size );
				// People and other animals pass through the fish, as in the game.
				p.Root.Tags.Add( SourceGameMount.LooseDebrisTag );
				// On land, the fish can tumble in every direction.
				p.Root.GetComponent<Rigidbody>( true ).Locking = default;
				p.Root.GetComponent<SensesLayer>( true ).SightRange = 256;
				(MenuPicture.Being with { Zoom = 1.4f }).Set( p.Root );
			}
		};
	}
}

/// <summary>The fish of the game's maps, and the material of the water buffalo.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// Puts the fish of a map's func_fish_pool in its water. Only the map with the hospital has one. It names four kinds of fish, each
	/// with a size and a color, for three fish. The game picks a kind for each fish, but then ignores that and makes all of them the
	/// first kind. Here the fish are as the map asks.
	/// </summary>
	/// <param name="pool">The map's entity.</param>
	/// <param name="placed">Gets the last fish that was made.</param>
	partial void StockPool( MapEntity pool, GameObject world, ref Component placed )
	{
		var prefab = GameObject.GetPrefab( $"mount://{Ident}/entities/npcs/animal_fish.prefab" );
		var kinds = new[] { "", "2", "3", "4" }.Select( n => (Model: pool.Get( $"model{n}" ), Coat: pool.Integer( $"skin{n}" )) )
			.Where( kind => !string.IsNullOrEmpty( kind.Model ) ).ToArray();
		if ( !prefab.IsValid() || kinds.Length == 0 ) return;
		var count = pool.Integer( "fish_count" );
		for ( var i = 0; i < count; i++ )
		{
			// The clone is only enabled at the end, once everything about the fish is set.
			var obj = prefab.Clone( new CloneConfig { Parent = world, StartEnabled = false } );
			obj.Name = pool.Get( "targetname", "func_fish_pool" );
			// All fish start in the middle of the pool, each facing another way.
			var facing = Rotation.FromYaw( pool.Angles.yaw + 360f * i / count );
			obj.LocalTransform = new( pool.Vector( "origin" ) + facing.Forward * 10, facing );
			var fish = obj.GetComponent<Fish>( true );
			fish.Bodies = [kinds[i % kinds.Length].Model];
			fish.Coat = kinds[i % kinds.Length].Coat;
			fish.Roam = pool.Number( "max_range", fish.Roam );
			placed = fish;
			obj.Parent = world.Scene;
			obj.NetworkMode = NetworkMode.Object;
			obj.Enabled = true;
		}
	}

	/// <summary>The hide with duller eyes, once it is made.</summary>
	Material _buffalo;
	readonly object _buffaloLock = new();

	/// <summary>
	/// The water buffalo's hide with duller eyes. The eyes are painted on it as plain black patches. They are the only part of it
	/// that reflects, at 80%, so they look like mirrors next to sharp reflections of the scene. A wet eye reflects a few hundredths
	/// of the light, and more at a flat angle.
	/// </summary>
	/// <param name="name">The name of the model whose material is asked for.</param>
	/// <param name="hide">Gets the hide if the model is the buffalo.</param>
	partial void FindHide( string name, ref Material hide )
	{
		if ( name != "buffalo" ) return;
		lock ( _buffaloLock )
		{
			// Mounting the game again loads its textures anew. A hide from before that is still valid, but its
			// textures no longer get sharper up close.
			if ( _buffalo is { IsValid: true } && GetMaterialSource( _buffalo ) is not null )
			{
				hide = _buffalo;
				return;
			}
			const string path = "materials/models/props_critters/buffalo";
			var bindings = new SourceMaterialOverrides();
			bindings.Vectors["g_vSourceEnvTint"] = new( 0.07f, 0.07f, 0.07f );
			// The ranges of the hide's highlight, which grow stronger toward the edge, also serve the reflection.
			bindings.Scalars["g_flSourceEnvFresnel"] = 1;
			bindings.Scalars["g_flSourceEnvRoughness"] = 0.12f;
			hide = _buffalo = CreateMaterialVariant( LoadContentMaterial( $"{path}.vmt" ), $"source1/{Ident}/{path}_eyes.vmat", bindings );
		}
	}
}
