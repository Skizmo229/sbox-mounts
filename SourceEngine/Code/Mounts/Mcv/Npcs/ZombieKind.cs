using System;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>One kind of zombie, as a row of <see cref="ZombieDefinitions"/>. Builds the kind's prefab.</summary>
/// <param name="Name">Name of the prefab without "zombie_".</param>
sealed record ZombieKind( string Name, string Title, string Description )
{
	/// <summary>
	/// Numbers for settings that the installed game doesn't have. Distances are in inches and speeds in inches per second.
	/// </summary>
	/// <param name="SwingRange">How near the prey must be for the zombie to swing.</param>
	/// <param name="Reach">How near the prey must be for the zombie to lunge. Also how far a swing hits, up to 80 inches.</param>
	internal readonly record struct Stats( float Health, float RunSpeed, float WalkSpeed,
		float AttackDamage, float SwingRange, float Reach );

	/// <summary>The kind's name in <see cref="ZombieSkillSettings"/>. Empty for the common kind.</summary>
	public required string SettingsKey { get; init; }
	/// <summary>The kind's name in its sound scripts.</summary>
	public required string SoundName { get; init; }
	/// <summary>Path of the game's model.</summary>
	public required string Model { get; init; }
	public required Stats Defaults { get; init; }
	/// <summary>Width and height in inches.</summary>
	public Vector2 BodySize { get; init; } = new( 32, 72 );
	public string IdleClip { get; init; } = HumanIdleClip;
	/// <summary>Replaces the setting, in inches.</summary>
	public float? SwingRange { get; init; }
	public string AttackVoiceLine { get; init; } = "Attack";
	public float ThumbnailZoom { get; init; } = 1.17f;
	/// <summary>Sets what is different for this kind, and adds the components for what only it can do.</summary>
	public Action<EntityPrefab, Zombie, ZombieSkillSettings> Configure { get; init; }

	const string HumanIdleClip = "idle01";

	internal EntityDefinition CreateDefinition() =>
		new( McvMount.Ident, EntityKind.Npc, $"zombie_{Name}", Title, CreaturePicture.GetModelPath( $"zombie_{Name}" ), IdleClip )
		{
			ModelPath = Model,
			Description = Description,
			Build = Build
		};

	void Build( EntityPrefab p )
	{
		var settings = ZombieSkillSettings.Read();
		var zombie = p.Npc<Zombie>();
		zombie.SoundPrefix = $"Vietnam_Zombie_{SoundName}";
		// The health settings of two kinds have other names.
		var healthKey = SettingsKey switch { "" => "regular", "havok" => "havoc", _ => SettingsKey };
		zombie.Health = zombie.MaxHealth = settings[$"health_{healthKey}", Defaults.Health];
		var prefix = SettingsKey == "" ? "" : $"{SettingsKey}_";
		zombie.RunSpeed = zombie.MoveSpeed = settings[$"{prefix}run_speed", Defaults.RunSpeed];
		zombie.WalkSpeed = settings[$"{prefix}walk_speed", Defaults.WalkSpeed];
		var attackPrefix = SettingsKey == "" ? "regular_" : prefix;
		zombie.AttackDamage = settings[$"{attackPrefix}attack_damage", Defaults.AttackDamage];
		zombie.Idle = IdleClip;
		zombie.Move = IdleClip == HumanIdleClip ? "walk01" : "walk";
		zombie.Attack = null;
		zombie.EyeHeight = 64;
		zombie.BloodImpactParticle = "greenblood_impact_red_01";
		zombie.MeleeHitSound = "Vietnam_Zombie_Generic.Punch";
		zombie.MeleeHullHalfSize = new( 12, 12, 16 );
		// For kinds that lunge, the setting is greater than the length of an arm with a weapon, which is as far as a swing hits.
		var reach = settings[$"{attackPrefix}attack_melee_range", Defaults.Reach];
		zombie.MeleeRange = Math.Min( reach, 80 );

		p.Navigation( radius: BodySize.x * 0.5f, height: BodySize.y );
		p.Box( BodySize.x, BodySize.y );
		p.Root.GetComponent<SensesLayer>( true ).SightRange = 4096;

		p.Root.AddComponent<ZombieRise>();
		p.Root.AddComponent<ZombieFlinch>();
		// Behaviors are asked in this order, so what only this kind can do comes before its claws.
		Configure?.Invoke( p, zombie, settings );
		var claws = p.Root.AddComponent<ZombieClaws>();
		claws.SwingRange = SwingRange ?? settings[$"{attackPrefix}attack_range", Defaults.SwingRange];
		claws.LungeRange = reach;
		claws.AttackVoiceLine = AttackVoiceLine;
		(ThumbnailView.Character with { Zoom = ThumbnailZoom }).AddTo( p.Root );
	}
}
