namespace Source1.Mcv;

// What all NPCs add to the mount: the models for their pictures, and a page in the spawn menu.
public sealed partial class MilitaryConflictVietnam
{
	partial void AddNpcModels( MountContext context )
	{
		AddSoldierPictures( context );
		foreach ( var creature in ZombieDefinitions.All().Concat( AnimalDefinitions.All() ) )
		{
			if ( GetContentPath( creature.ModelPath ) is null ) continue;
			var picture = new CreaturePicture( creature.Name, creature.ModelPath, creature.PreviewSequence );
			context.Add( ResourceType.Model, CreaturePicture.GetModelPath( creature.Name ),
				new CreaturePicture.Loader( picture ) { Flags = ResourceFlags.DeveloperOnly } );
		}
	}

	partial void AddNpcPages( List<SpawnPage> pages )
	{
		var sections = new List<SpawnSection>();
		foreach ( var army in Army.All.Where( army => !army.IsWw2 ) )
			sections.Add( new( army.Title, [.. Loadouts.Roles.Select( role => CreateItem( army, role, Capitalize( role ) ) )] ) );
		// The headings already say what is left out of the titles.
		sections.Add( new( "Second World War",
			[.. Army.All.Where( army => army.IsWw2 ).Select( army => CreateItem( army, null, army.Title.Replace( "WW2 ", "" ) ) )] ) );
		sections.Add( new( "Zombies", [.. ZombieDefinitions.All()
			.Select( entity => new SpawnItem( entity.Title.Replace( "Zombie ", "" ), entity.Path ) )] ) );
		sections.Add( CreateSectionWithoutLabels( "Animals", AnimalDefinitions.All() ) );
		pages.Add( new( "npcs", "NPCs", "Soldiers, zombies and animals", "groups", [.. sections] ) );

		SpawnItem CreateItem( Army army, string role, string title ) =>
			new( title, $"mount://{Ident}/entities/npcs/{SoldierPicture.GetPrefabName( army, role )}.prefab" );
	}

	static string Capitalize( string word ) => $"{char.ToUpperInvariant( word[0] )}{word[1..]}";
}
