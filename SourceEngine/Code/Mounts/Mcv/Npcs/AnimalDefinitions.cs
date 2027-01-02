using System;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>
/// The game's living animals. The game has one class for them, CChicken, which is its chicken and, in another mode, its rat. It hears shots
/// and bullet impacts, follows a player who uses it, and bursts apart in an explosion. The chicken has 45 health. The game's fish are
/// another class, CFish, and only on one map. The elephant is left out because it only has an idle clip, and so are the flocks of crows and
/// seagulls, which have one still clip for a whole flock.
/// </summary>
[Library]
public static class AnimalDefinitions
{
	/// <summary>Keeps the animals together in the Sandbox game's list of NPCs, which is sorted by title.</summary>
	internal const string TitlePrefix = "Animal: ";

	/// <summary>
	/// In inches per second. The walk clip's own speed is 11, but s&amp;box takes anything below 20 for standing still, so they take quicker
	/// steps.
	/// </summary>
	const float PoultryWalkSpeed = 28;

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> All()
	{
		if ( !Gameplay.Npcs ) yield break;
		yield return new AnimalKind( "chicken", "Chicken", "Pecks about, runs from gunfire, follows you if you use it" )
		{
			Model = "models/animals/chicken.mdl",
			IdleClip = "idle01", WalkClip = "walk01", RunClip = "run01",
			Health = 45, BodySize = new( 20, 20, 24 ), ThumbnailZoom = 1.7f,
			Configure = chicken =>
			{
				chicken.SoundPrefix = "Vietnam_Creature_Chicken";
				chicken.Friendly = true;
				chicken.GibsOnExplosion = true;
				chicken.ShyDistance = 100;
				chicken.WalkSpeed = PoultryWalkSpeed;
			}
		}.CreateDefinition();

		// A prop in the game. Here it has the ways and voice of the chicken.
		yield return new AnimalKind( "rooster", "Rooster", "Struts about, runs from gunfire, follows you if you use it" )
		{
			Model = "models/animals/rooster.mdl",
			IdleClip = "idle01", WalkClip = "walk01", RunClip = "run01",
			Health = 45, BodySize = new( 20, 20, 26 ), ThumbnailZoom = 2,
			Configure = rooster =>
			{
				rooster.SoundPrefix = "Vietnam_Creature_Chicken";
				rooster.Friendly = true;
				rooster.GibsOnExplosion = true;
				rooster.ShyDistance = 100;
				rooster.WalkSpeed = PoultryWalkSpeed;
			}
		}.CreateDefinition();

		// A prop in the game. Its health and the damage of its ram are chosen for this mount.
		yield return new AnimalKind( "buffalo", "Water Buffalo", "Grazes, runs from gunfire, and charges whoever hurts it" )
		{
			Model = "models/props_critters/buffalo.mdl",
			IdleClip = "idle", WalkClip = "walk_loop", RunClip = "run_loop",
			Health = 400, BodySize = new( 64, 64, 72 ), ThumbnailZoom = 2.4f,
			Configure = buffalo =>
			{
				buffalo.SoundPrefix = "Vietnam_Creature_Buffalo";
				buffalo.ChargesAttackers = true;
				buffalo.RamDamage = 40;
				buffalo.ShyDistance = 0;
				buffalo.HearingRange = 2000;
				buffalo.WanderRadius = 384;
			}
		}.CreateDefinition();

		// The game's chicken class in its rat mode, with the voice of the zombie rat. Its health is an estimate.
		yield return new AnimalKind( "rat", "Rat", "Scurries about and away from anyone who comes near" )
		{
			Model = "models/props_critters/rat.mdl",
			IdleClip = "idle", WalkClip = "walk", RunClip = "run01",
			Health = 10, BodySize = new( 14, 14, 12 ), ThumbnailZoom = 4.2f,
			Configure = rat =>
			{
				rat.SoundPrefix = "Vietnam_Zombie_Rat";
				rat.GibsOnExplosion = true;
				rat.FitsUnderTripwires = true;
				rat.ShyDistance = 180;
				rat.WanderRadius = 192;
				rat.WalkSpeed = 80;
			}
		}.CreateDefinition();

		yield return CreateFishDefinition();
	}

	static EntityDefinition CreateFishDefinition() =>
		new( McvMount.Ident, EntityKind.Npc, "animal_fish", TitlePrefix + "Fish", CreaturePicture.GetModelPath( "animal_fish" ), "swim" )
		{
			ModelPath = "models/animals/fish01.mdl",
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
				fish.ModelChoices = [.. Enumerable.Range( 1, 3 ).Select( i => $"models/animals/fish0{i}.mdl" )];
				p.Root.AddComponent<FishMovement>();
				p.BoxAt( fish.BodyBounds.Center, fish.BodyBounds.Size );
				// People and other animals pass through the fish, as in the game.
				p.Root.Tags.Add( SourceGameMount.WorldCollisionOnlyTag );
				// On land, the fish can tumble in every direction.
				p.Root.GetComponent<Rigidbody>( true ).Locking = default;
				p.Root.GetComponent<SensesLayer>( true ).SightRange = 256;
				(ThumbnailView.Character with { Zoom = 3 }).AddTo( p.Root );
			}
		};
}
