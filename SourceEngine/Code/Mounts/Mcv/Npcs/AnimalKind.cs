using System;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>One kind of animal on land, as a row of <see cref="AnimalDefinitions"/>. Builds the kind's prefab.</summary>
/// <param name="Name">Name of the prefab without "animal_".</param>
sealed record AnimalKind( string Name, string Title, string Description )
{
	/// <summary>Path of the game's model.</summary>
	public required string Model { get; init; }
	public required string IdleClip { get; init; }
	public required string WalkClip { get; init; }
	public required string RunClip { get; init; }
	public required float Health { get; init; }
	/// <summary>Width, depth and height of the collision box in inches.</summary>
	public required Vector3 BodySize { get; init; }
	public float ThumbnailZoom { get; init; } = ThumbnailView.CharacterZoom;
	/// <summary>Sets what is different for this animal.</summary>
	public required Action<Animal> Configure { get; init; }

	internal EntityDefinition CreateDefinition() =>
		new( McvMount.Ident, EntityKind.Npc, $"animal_{Name}", AnimalDefinitions.TitlePrefix + Title,
			CreaturePicture.GetModelPath( $"animal_{Name}" ), IdleClip )
		{
			ModelPath = Model,
			Description = Description,
			Build = Build
		};

	void Build( EntityPrefab p )
	{
		var animal = p.Npc<Animal>();
		animal.Health = animal.MaxHealth = Health;
		animal.Idle = IdleClip;
		animal.Move = WalkClip;
		animal.Run = RunClip;
		animal.Attack = null;
		animal.EyeHeight = BodySize.z * 0.8f;
		Configure( animal );
		p.Navigation( radius: MathF.Min( BodySize.x, BodySize.y ) * 0.5f, height: BodySize.z );
		p.BoxAt( Vector3.Up * (BodySize.z * 0.5f), BodySize );
		p.Root.GetComponent<SensesLayer>( true ).SightRange = 1024;
		p.Root.AddComponent<AnimalBehaviour>();
		(ThumbnailView.Character with { Zoom = ThumbnailZoom }).AddTo( p.Root );
	}
}
