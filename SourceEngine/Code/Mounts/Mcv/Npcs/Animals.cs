using System;
using Sandbox.Npcs.Layers;
using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>
/// The game's living animals. MCV's server has one living-animal class, CChicken, which is its chicken and (in its other mode) its
/// rat: it hears shots and bullet impacts, follows a player who uses it, and bursts apart in a blast. Its chicken has 45 health. The
/// rooster and the water buffalo are props in the game; here they live too. Its fish are another class, CFish, which only one map
/// has. The elephant (only an idle clip) and the crow and seagull flocks (one still clip for a whole flock) are left out.
/// </summary>
[Library]
public static class MilitaryConflictVietnamAnimals
{
	/// <summary>Spawn-menu titles start with this, so the animals stand together in the game's list of NPCs.</summary>
	internal const string Prefix = "Animal: ";

	static EntityDefinition Kind( string name, string title, string description, string model, (string Idle, string Walk, string Run) clips, float health, Vector3 body, Action<Animal> configure ) =>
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
			}
		};

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> All()
	{
		if ( !Gameplay.Npcs ) yield break;
		yield return Kind( "chicken", "Chicken", "Pecks about, runs from gunfire, follows you if you use it", "models/animals/chicken.mdl", ("idle01", "walk01", "run01"), 45, new( 20, 20, 24 ), chicken =>
		{
			chicken.Calls = "Vietnam_Creature_Chicken";
			chicken.Friendly = true;
			chicken.Bursts = true;
			chicken.ShyDistance = 100;
		} );

		// Not a living thing in the game: it gets the chicken's ways and voice.
		yield return Kind( "rooster", "Rooster", "Struts about, runs from gunfire, follows you if you use it", "models/animals/rooster.mdl", ("idle01", "walk01", "run01"), 45, new( 20, 20, 26 ), rooster =>
		{
			rooster.Calls = "Vietnam_Creature_Chicken";
			rooster.Friendly = true;
			rooster.Bursts = true;
			rooster.ShyDistance = 100;
		} );

		// A prop in the game. Here it grazes, runs from gunfire and rams whoever hurts it; its health and ram are our numbers.
		yield return Kind( "buffalo", "Water Buffalo", "Grazes, runs from gunfire, and charges whoever hurts it", "models/props_critters/buffalo.mdl", ("idle", "walk_loop", "run_loop"), 400, new( 64, 64, 72 ), buffalo =>
		{
			buffalo.Calls = "Vietnam_Creature_Buffalo";
			buffalo.Charges = true;
			buffalo.RamDamage = 40;
			buffalo.ShyDistance = 0;
			buffalo.HearingRange = 2000;
			buffalo.WanderRadius = 384;
		} );

		// MCV's chicken class in its rat mode, which cries with the zombie rat's voice. Its health is our guess.
		yield return Kind( "rat", "Rat", "Scurries about and away from anyone who comes near", "models/props_critters/rat.mdl", ("idle", "walk", "run01"), 10, new( 14, 14, 12 ), rat =>
		{
			rat.Calls = "Vietnam_Zombie_Rat";
			rat.Bursts = true;
			rat.PassesWires = true;
			rat.ShyDistance = 180;
			rat.WanderRadius = 192;
		} );

		yield return new( Rounds.Mount, EntityKind.Npc, "animal_fish", Prefix + "Fish", "models/animals/fish01.mdl", "swim" )
		{
			Description = "Swims about in water, darts off from gunfire and people, and can't live on land",
			Build = p =>
			{
				var fish = p.Npc<Fish>();
				// The game's dies of any hit.
				fish.Health = fish.MaxHealth = 1;
				(fish.Idle, fish.Move, fish.Attack) = ("idle", "swim", null);
				fish.Aquatic = true;
				fish.Locomotion = CreatureNpc.Locomotions.Flying;
				fish.EyeHeight = 0;
				fish.BloodImpactParticle = "vietnam_fish_impact";
				fish.Bodies = [.. Enumerable.Range( 1, 3 ).Select( i => $"models/animals/fish0{i}.mdl" )];
				p.Root.AddComponent<FishSwim>();
				p.BoxAt( fish.Frame.Center, fish.Frame.Size );
				// People and other animals go through it, as in the game.
				p.Root.Tags.Add( SourceGameMount.LooseDebrisTag );
				// On land it tumbles about freely.
				p.Root.GetComponent<Rigidbody>( true ).Locking = default;
				p.Root.GetComponent<SensesLayer>( true ).SightRange = 256;
			}
		};
	}
}

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// Puts the fish of a map's func_fish_pool in its water. Only the hospital has one. It names four kinds of fish, a size and a colour each, for
	/// three fish. The game draws one for every fish, then forgets about it and makes them all the first kind. Here they are as the map asks.
	/// </summary>
	partial void StockPool( MapEntity pool, GameObject world, ref Component placed )
	{
		var prefab = GameObject.GetPrefab( $"mount://{Ident}/entities/npcs/animal_fish.prefab" );
		var kinds = new[] { "", "2", "3", "4" }.Select( n => (Model: pool.Get( $"model{n}" ), Coat: pool.Integer( $"skin{n}" )) ).Where( kind => !string.IsNullOrEmpty( kind.Model ) ).ToArray();
		if ( !prefab.IsValid() || kinds.Length == 0 ) return;
		var count = pool.Integer( "fish_count" );
		for ( var i = 0; i < count; i++ )
		{
			var obj = prefab.Clone( new CloneConfig { Parent = world, StartEnabled = false } );
			obj.Name = pool.Get( "targetname", "func_fish_pool" );
			// They all start in the middle, and look every way.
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

	Material _buffalo;
	readonly object _buffaloLock = new();

	/// <summary>
	/// The water buffalo's hide with duller eyes. They are painted on it as plain black patches, and are the only part of it that reflects, at
	/// 80%: next to sharp reflections of the scene they look like mirrors. A wet eye gives back a few hundredths of the light, and more at a glance.
	/// </summary>
	partial void FindHide( string name, ref Material hide )
	{
		if ( name != "buffalo" ) return;
		lock ( _buffaloLock )
		{
			// Mounting the game again loads its textures anew. A copy from before is still valid, but its own no longer sharpen up close.
			if ( _buffalo is { IsValid: true } && GetMaterialSource( _buffalo ) is not null )
			{
				hide = _buffalo;
				return;
			}
			const string path = "materials/models/props_critters/buffalo";
			var bindings = new SourceMaterialOverrides();
			bindings.Vectors["g_vSourceEnvTint"] = new( 0.07f, 0.07f, 0.07f );
			// Its highlight's ranges, doubling towards the rim, serve the reflection too.
			bindings.Scalars["g_flSourceEnvFresnel"] = 1;
			bindings.Scalars["g_flSourceEnvRoughness"] = 0.12f;
			hide = _buffalo = CreateMaterialVariant( LoadContentMaterial( $"{path}.vmt" ), $"source1/{Ident}/{path}_eyes.vmat", bindings );
		}
	}
}
