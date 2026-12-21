using System;
using Sandbox.Npcs.Layers;
using Source1.Mcv;

namespace Source1.Valve;

/// <summary>
/// The game's living animals. MCV's server has one living-animal class, CChicken, which is its chicken and (in its other mode) its
/// rat: it hears shots and bullet impacts, follows a player who uses it, and bursts apart in a blast. Its chicken has 45 health. The
/// rooster and the water buffalo are props in the game; here they live too. The elephant (only an idle clip), the crow and seagull
/// flocks (one still clip for a whole flock) and the fish (water only) are left out.
/// </summary>
static class MilitaryConflictVietnamAnimals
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
			rat.ShyDistance = 180;
			rat.WanderRadius = 192;
		} );
	}
}
