using System;
using Sandbox.Npcs.Layers;
using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>
/// Reads the soldiers' loadouts, face paints and voices from the game's files, and defines the soldiers for the spawn menu.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	Loadouts _loadouts;

	/// <summary>The usual loadouts of the two armies of the Vietnam War, or null until the game's files can be read.</summary>
	internal Loadouts Loadouts => _loadouts ??= ReadResource( "resource/vietnam_loadout.txt" ) is { } loadout
		? new( loadout, ReadResource( "resource/vietnam_loadout_outfits.txt" ) ) : null;

	// The usual loadouts of the armies of the Second World War, by the army's name. And the loadouts that the server's settings ask for
	// instead, by the name of their file or of such an army.
	readonly Dictionary<string, Loadouts> _older = [], _changed = [];

	/// <summary>What an army's soldiers can carry and wear, by the server's settings. Null if the game doesn't have the file.</summary>
	internal Loadouts LoadoutsOf( Army army )
	{
		if ( UsualLoadoutsOf( army ) is not { } usual ) return null;
		var isOlder = army?.IsOlder == true;
		var change = isOlder
			? SoldierArms.AllWartimeWeapons ? army.Id : null
			: SoldierArms.VietnamFile;
		if ( change is null ) return usual;
		if ( _changed.TryGetValue( change, out var loadouts ) ) return loadouts;

		if ( isOlder ) loadouts = Arsenal.Of( army, _weapons, WeaponFacts ) is { } arsenal ? usual.With( arsenal ) : usual;
		// The game's special loadout has two grave accents behind one of its values, and nothing after them
		// could be read. So they are taken out.
		else loadouts = ReadResource( change, "`" ) is { } arms ? usual.With( arms ) : usual;
		return _changed[change] = loadouts;
	}

	/// <summary>What an army's soldiers can carry and wear, whatever the server's settings are.</summary>
	internal Loadouts UsualLoadoutsOf( Army army )
	{
		if ( army is null || !army.IsOlder ) return Loadouts;
		if ( _older.TryGetValue( army.Id, out var loadouts ) ) return loadouts;
		var file = army.File is { } path ? ReadResource( path )
			: ScriptManifest.Parse( Army.Soviets, army.Id, message => Log.Trace( message ) ).FirstOrDefault( node => node.IsBlock );
		return file is null ? null : _older[army.Id] = new( file, null );
	}

	/// <summary>How many choices each part of a soldier's model has, by the model's path and the part's name.</summary>
	readonly Dictionary<string, Dictionary<string, int>> _soldierParts = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>
	/// How many choices a part of a soldier's body has, by the part's name in the game's files. Only
	/// reads the model's header, not its meshes.
	/// </summary>
	internal int PartChoices( string soldier, string part )
	{
		if ( !_soldierParts.TryGetValue( soldier, out var parts ) )
		{
			if ( !TryOpenContentFile( soldier, out var stream ) ) return 0;
			using ( stream )
			{
				var mdl = new MdlFile( stream );
				parts = Enumerable.Range( 0, mdl.BodyPartCount ).DistinctBy( mdl.GetBodyPartName, StringComparer.OrdinalIgnoreCase )
					.ToDictionary( mdl.GetBodyPartName, i => mdl.GetBodyPart( i ).NumModels, StringComparer.OrdinalIgnoreCase );
			}
			_soldierParts[soldier] = parts;
		}
		return parts.GetValueOrDefault( part );
	}

	/// <summary>The heads with a face paint on them, by the plain head and the paint.</summary>
	readonly Dictionary<(Material, string), Material> _painted = [];

	/// <summary>
	/// A soldier's head with a face paint on it, or null for a material that isn't a head's. The materials of the game's heads name the
	/// texture with the paints, but leave it out until a paint is chosen.
	/// </summary>
	/// <param name="name">The name of the paint in the loadout file.</param>
	internal Material PaintedHead( Material head, string side, string name )
	{
		const string paints = "models/player/facepaint/facepaints_full";
		if ( head is null || GetMaterialSource( head )?.Source.Parameters.GetValueOrDefault( "$detail" ) != paints
			|| Loadouts?.Paint( side, name ) is not { } paint ) return null;
		var key = (head, $"{side}_{name}".ToLowerInvariant());
		if ( _painted.TryGetValue( key, out var painted ) && painted.IsValid ) return painted;
		var bindings = new SourceMaterialOverrides();
		bindings.Textures["g_tDetail"] = GetSourceTexture( paints ).GetFrame( paint.Frame );
		bindings.Scalars["g_flSourceDetailBlendFactor"] = 1;
		bindings.Vectors["g_vSourceDetailTransformU"] = new( paint.Scale.x, 0, paint.Offset.x );
		bindings.Vectors["g_vSourceDetailTransformV"] = new( 0, paint.Scale.y, paint.Offset.y );
		var path = $"{System.IO.Path.ChangeExtension( head.Name, null )}_{key.Item2}.vmat";
		return _painted[key] = CreateMaterialVariant( head, path, bindings );
	}

	/// <summary>The names of the game's sounds for a voice line. {0} stands for the soldier's voice.</summary>
	protected internal override string[] VoicePatterns( string prefix, VoiceLine line )
	{
		// The Soviets have no recorded lines, and only make sounds that need no words. The game takes these from the Germans.
		if ( prefix == Army.Speechless )
		{
			return line switch
			{
				VoiceLine.Pain => ["German_Soldier.Pain_Generic"],
				VoiceLine.Death => ["German_Soldier.Death_Generic"],
				_ => []
			};
		}
		return line switch
		{
			VoiceLine.Alert or VoiceLine.AlertNpc => ["{0}.EnemySpotted"],
			VoiceLine.Pain => ["{0}.Pain_Generic"],
			VoiceLine.Death => ["{0}.Death_Generic"],
			VoiceLine.Kill => ["{0}.EnemyDown"],
			VoiceLine.Reload => ["{0}.Reloading"],
			VoiceLine.Cover => ["{0}.ImHit", "{0}.NeedBackup"],
			VoiceLine.Grenade => ["{0}.ThrowingGrenade"],
			VoiceLine.Idle => ["{0}.SectorClear", "{0}.WatchYourStep"],
			VoiceLine.Follow or VoiceLine.Unfollow => ["{0}.ResponseYes"],
			_ => []
		};
	}

	/// <summary>Registers the models of the soldiers, zombies and animals in the spawn menu's pictures.</summary>
	partial void AddNpcModels( MountContext context )
	{
		MountSoldierPictures( context );
		foreach ( var creature in MilitaryConflictVietnamZombies.All().Concat( MilitaryConflictVietnamAnimals.All() ) )
		{
			if ( GetContentPath( creature.ModelPath ) is null ) continue;
			var picture = new CreaturePicture( creature.Name, creature.ModelPath, creature.PreviewSequence );
			context.Add( ResourceType.Model, CreaturePicture.PathOf( creature.Name ),
				new CreaturePicture.Loader( picture ) { Flags = ResourceFlags.DeveloperOnly } );
		}
	}

	/// <summary>Adds the soldiers to what the mount offers, once the weapons' scripts have been read.</summary>
	partial void AddSoldiers( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities ) =>
		entities.AddRange( SoldierDefinitions( [.. scripts.OfType<ScriptWeapon>()] ) );

	/// <summary>The scripts of all the game's weapons.</summary>
	ScriptWeapon[] _weapons = [];
	/// <summary>The script names of the main weapons that soldiers can fight with.</summary>
	internal IReadOnlySet<string> SoldierGuns { get; private set; } = new HashSet<string>();

	/// <summary>
	/// A soldier of each army of the Vietnam War for every class, with the main weapons that the game gives that class. The armies of the
	/// Second World War have one soldier each, who takes the class of the weapon that they get.
	/// </summary>
	IEnumerable<EntityDefinition> SoldierDefinitions( ScriptWeapon[] scripts )
	{
		_weapons = scripts;
		SoldierGuns = scripts.Where( data => IsGun( data ) || data.WeaponType?.ToLowerInvariant() == "crossbow" )
			.Select( data => data.ClassName ).ToHashSet( StringComparer.OrdinalIgnoreCase );
		foreach ( var army in Army.All )
		{
			if ( UsualLoadoutsOf( army ) is not { } loadouts ) continue;
			// The names of the prefabs of a class's main weapons.
			string[] Weapons( string role ) => [.. loadouts.Weapons( army.Section, role, "primary" ).Where( SoldierGuns.Contains )
				.Select( name => name["weapon_".Length..].ToLowerInvariant() )];
			if ( army.IsOlder )
			{
				var weapons = Loadouts.Roles.SelectMany( Weapons ).Distinct().ToArray();
				if ( weapons.Length > 0 ) yield return Soldier( army, null, army.Title, weapons );
				continue;
			}
			foreach ( var role in Loadouts.Roles )
			{
				var weapons = Weapons( role );
				if ( weapons.Length > 0 ) yield return Soldier( army, role, $"{army.Title} {TitleOf( role )}", weapons );
			}
		}
	}

	partial void ListNpcs( List<SpawnPage> pages )
	{
		var sections = new List<SpawnSection>();
		foreach ( var army in Army.All.Where( army => !army.IsOlder ) )
			sections.Add( new( army.Title, [.. Loadouts.Roles.Select( role => Listed( army, role, TitleOf( role ) ) )] ) );
		const string older = "WW2 ", zombie = "Zombie ";
		sections.Add( new( "Second World War",
			[.. Army.All.Where( army => army.IsOlder ).Select( army => Listed( army, null, army.Title.Replace( older, "" ) ) )] ) );
		sections.Add( new( "Zombies", [.. MilitaryConflictVietnamZombies.All()
			.Select( entity => new SpawnItem( entity.Title.Replace( zombie, "" ), entity.Path ) )] ) );
		sections.Add( SectionWithoutLabels( "Animals", MilitaryConflictVietnamAnimals.All() ) );
		pages.Add( new( "npcs", "NPCs", "Soldiers, zombies and animals", "groups", [.. sections] ) );

		SpawnItem Listed( Army army, string role, string title ) =>
			new( title, $"mount://{Ident}/entities/npcs/{SoldierPicture.NameOf( army, role )}.prefab" );
	}

	/// <summary>The name of a class with a capital letter.</summary>
	static string TitleOf( string role ) => $"{char.ToUpperInvariant( role[0] )}{role[1..]}";

	/// <summary>One of the soldiers in the spawn menu.</summary>
	/// <param name="role">The soldier's class, or null for one who takes the class of their weapon.</param>
	/// <param name="weapons">The names of the prefabs of the main weapons that the soldier can have.</param>
	EntityDefinition Soldier( Army army, string role, string title, string[] weapons ) =>
		new( Ident, EntityKind.Npc, SoldierPicture.NameOf( army, role ), title, SoldierPicture.ModelOf( army, role ), null )
		{
			ModelPath = army.Faces[0],
			RequiredPrefabs = [$"entities/weapons/{weapons[0]}.prefab"],
			Build = p =>
			{
				p.Root.AddComponent<SoldierAnimator>();
				p.Root.AddComponent<SoldierArms>();
				// This goes before the soldier's component, which starts with the weapon that this chooses.
				var choice = p.Root.AddComponent<SpawnChoice>();
				choice.ModelChoices = [.. army.Faces];
				choice.Team = army.Id;
				var npc = p.Npc<Soldier>();
				npc.Side = army.Id;
				npc.Role = role;
				npc.Friendly = army.Friendly;
				npc.Medic = role == "medic";
				npc.PatrolRadius = 2048;
				npc.SearchTimeout = 20;
				p.Navigation( radius: 16, opensDoors: true );
				p.Root.GetComponent<SensesLayer>( true ).SightRange = 8192;
				p.Box( 32, 72 );
				// A soldier can have two guns, a blade, two grenades, the class's equipment and a gas mask, which
				// is more than an NPC holds by default.
				p.Root.AddComponent<Sandbox.Npcs.BaseNpcInventory>().MaxSlots = 8;
				npc.WeaponChoices = p.WeaponChoices( weapons );
				npc.Weapon = p.Equip( weapons[0] );
				MenuPicture.Being.Set( p.Root );
			}
		};
}
