namespace Source1.Mcv;

// Where the parts of the gameplay (Gameplay.cs) add what they offer. Each part implements some of the partial methods below in its folder
// beside this file. A method whose folder isn't there does nothing.
public sealed partial class MilitaryConflictVietnam
{
	// Weapons
	partial void AddWeaponPages( List<SpawnPage> pages );
	/// <summary>Adds the paper shell of the old shotguns.</summary>
	partial void AddWeaponModels( MountContext context );
	/// <summary>Adds a weapon for each of the game's scripts.</summary>
	partial void AddWeapons( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities );

	// NPCs
	partial void AddNpcPages( List<SpawnPage> pages );
	/// <summary>For the spawn menu's pictures.</summary>
	partial void AddNpcModels( MountContext context );
	/// <summary>Adds the soldiers, who carry the weapons of these scripts.</summary>
	partial void AddSoldiers( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities );
	/// <summary>Puts fish into a map's func_fish_pool.</summary>
	partial void StockFishPool( MapEntity pool, GameObject world, ref Component placed );
	/// <summary>Finds the water buffalo's hide, if this is the name of its material.</summary>
	partial void FindBuffaloHide( string name, ref Material hide );
	/// <summary>Corrects what the files of the animals say about their animations.</summary>
	partial void CorrectAnimalSequences( string modelPath, SourceModelSequenceData[] sequences );
	/// <summary>Gives the rats a ragdoll, which the game doesn't have.</summary>
	partial void AddRatRagdoll( ModelBuilder builder, string modelPath, string[] boneNames, Transform[] bones );

	// Objects
	partial void AddObjectPages( List<SpawnPage> pages );
	/// <summary>Adds the crates with a weapon on them, and the lockers for the spawn menu's pictures.</summary>
	partial void AddObjectModels( MountContext context );

	// Vehicles
	partial void AddVehiclePages( List<SpawnPage> pages );
	/// <summary>Adds the guns on tripods in the pose that they stand in.</summary>
	partial void AddVehicleModels( MountContext context );
	/// <summary>Adds the vehicles and the guns on tripods.</summary>
	partial void AddVehicles( MountContext context );
	/// <summary>Places the gun of a map's prop_mountedgun_*. Leaves other entities alone.</summary>
	partial void PlaceMountedGun( MapEntity entity, GameObject world, BspFile bsp, ref Component placed );

	// Aircraft
	/// <summary>Adds the sounds and guns of aircraft.</summary>
	partial void AddAircraft( MountContext context );

	void AddPartModels( MountContext context )
	{
		if ( Gameplay.Weapons ) AddWeaponModels( context );
		if ( Gameplay.Vehicles ) AddVehicleModels( context );
		if ( Gameplay.Npcs ) AddNpcModels( context );
		if ( Gameplay.Objects ) AddObjectModels( context );
	}

	private protected override IEnumerable<EntityDefinition> WeaponDefinitions( IEnumerable<SourceModelWeaponData> scripts )
	{
		var entities = new List<EntityDefinition>();
		if ( Gameplay.Weapons ) AddWeapons( scripts, entities );
		if ( Gameplay.Npcs ) AddSoldiers( scripts, entities );
		return entities;
	}

	/// <summary>Adds the vehicles last, because their prefabs are built from models that the mount itself puts together.</summary>
	protected override Task Mount( MountContext context )
	{
		var mounted = base.Mount( context );
		if ( Gameplay.Vehicles ) AddVehicles( context );
		if ( Gameplay.Aircraft ) AddAircraft( context );
		return mounted;
	}

	internal override Component CreateMapPoint( MapEntity entity, GameObject world, BspFile bsp, string contentRoot )
	{
		Component placed = null;
		if ( entity.Get( "classname" ) == "func_fish_pool" )
		{
			if ( Gameplay.Npcs ) StockFishPool( entity, world, ref placed );
		}
		else if ( Gameplay.Vehicles ) PlaceMountedGun( entity, world, bsp, ref placed );
		return placed;
	}

	// The spawn menu

	/// <summary>This mount's pages in the Sandbox game's spawn menu, without items whose files the installed game lacks.</summary>
	internal List<SpawnPage> BuildSpawnPages()
	{
		var pages = new List<SpawnPage>();
		if ( Gameplay.Npcs ) AddNpcPages( pages );
		if ( Gameplay.Weapons ) AddWeaponPages( pages );
		if ( Gameplay.Vehicles ) AddVehiclePages( pages );
		if ( Gameplay.Objects ) AddObjectPages( pages );
		return
		[
			.. pages.Select( page => page with
			{
				Sections =
				[
					.. page.Sections
						.Select( section => section with { Items = [.. section.Items.Where( HasItem )] } )
						.Where( section => section.Items.Length > 0 )
				]
			} ).Where( page => page.Sections.Length > 0 )
		];

		bool HasItem( SpawnItem item ) => GetByPath( item.Path ) is not null;
	}

	static SpawnSection CreateSection( string title, IEnumerable<EntityDefinition> entities ) =>
		new( title, [.. entities.Select( entity => new SpawnItem( entity.Title, entity.Path ) )] );

	/// <summary>The same without the label at the start of the entities' titles, as in "Animal: Chicken".</summary>
	static SpawnSection CreateSectionWithoutLabels( string title, IEnumerable<EntityDefinition> entities ) =>
		new( title, [.. entities.Select( entity => new SpawnItem( entity.Title.Split( ": " )[^1], entity.Path ) )] );

	// What the parts read from the game's files

	EquipmentIcons _equipmentIcons;
	internal EquipmentIcons EquipmentIcons => _equipmentIcons ??= new( this );

	/// <summary>Reads the first block of a text file in KeyValues format, or null if the game doesn't have the file.</summary>
	/// <param name="textToRemove">Text that would break the format.</param>
	internal VmtNode ReadKeyValues( string path, string textToRemove = null )
	{
		if ( !TryOpenContentFile( path, out var stream ) ) return null;
		using var reader = new System.IO.StreamReader( stream );
		var text = reader.ReadToEnd();
		return ScriptManifest.Parse( textToRemove is null ? text : text.Replace( textToRemove, "" ), path, message => Log.Trace( message ) )
			.FirstOrDefault( node => node.IsBlock );
	}
}
