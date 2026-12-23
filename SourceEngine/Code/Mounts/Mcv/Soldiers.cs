using System;
using Sandbox.Npcs.Layers;
using Source1.Mcv;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	internal override bool HasLooseDebris => true;
	internal override bool HasPassableProps => true;
	internal override bool HasFadedContent => true;
	internal override bool SeesThroughClips => true;
	// A squad's blades need the pose of a soldier who may be among them, and still be loading.
	internal override bool LoadsModelsUndisturbed => true;
	internal override bool NpcsFallWhenSpawned => true;
	internal override string BodyGroupTitle( string model, string part ) => SoldierParts.Title( model, part );
	internal override string BodyGroupChoiceTitle( string model, string part, int choice, int count ) => SoldierParts.Choice( model, part, choice, count );
	internal override bool HasEyeBones => true;
	// The soldiers' heads have no face shapes of their own; the older class models of their side have the game's.
	internal override string FaceShapeDonor( string model ) => System.IO.Path.GetFileName( model )?.ToLowerInvariant() switch
	{
		{ } file when file.StartsWith( "soldier_vc_", StringComparison.Ordinal ) => "models/player/vc_assault.mdl",
		{ } file when file.StartsWith( "soldier_", StringComparison.Ordinal ) => "models/player/us_assault.mdl",
		_ => null
	};

	Loadouts _loadouts;

	/// <summary>Null until the game's files can be read.</summary>
	internal Loadouts Loadouts => _loadouts ??= ReadResource( "resource/vietnam_loadout.txt" ) is { } loadout
		? new( loadout, ReadResource( "resource/vietnam_loadout_outfits.txt" ) ) : null;

	readonly Dictionary<string, Loadouts> _older = [], _changed = [];

	/// <summary>What an army's soldiers carry and wear, by the server's settings. Null when the game lacks the file.</summary>
	internal Loadouts LoadoutsOf( Army army )
	{
		if ( UsualLoadoutsOf( army ) is not { } usual ) return null;
		var isOlder = army?.IsOlder == true;
		var change = isOlder ? SoldierArms.AllWartimeWeapons ? army.Id : null : SoldierArms.VietnamFile;
		if ( change is null ) return usual;
		if ( _changed.TryGetValue( change, out var loadouts ) ) return loadouts;

		if ( isOlder ) loadouts = Arsenal.Of( army, _weapons, WeaponFacts ) is { } arsenal ? usual.With( arsenal ) : usual;
		// The game's special loadout has two accents after one of its values, which nothing can be read past.
		else loadouts = ReadResource( change, "`" ) is { } arms ? usual.With( arms ) : usual;
		return _changed[change] = loadouts;
	}

	/// <summary>The same without the settings.</summary>
	internal Loadouts UsualLoadoutsOf( Army army )
	{
		if ( army is null || !army.IsOlder ) return Loadouts;
		if ( _older.TryGetValue( army.Id, out var loadouts ) ) return loadouts;
		var file = army.File is { } path ? ReadResource( path )
			: ScriptManifest.Parse( Army.Soviets, army.Id, message => Log.Trace( message ) ).FirstOrDefault( node => node.IsBlock );
		return file is null ? null : _older[army.Id] = new( file, null );
	}

	readonly Dictionary<string, Dictionary<string, int>> _soldierParts = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>How many choices a part of a soldier's body has, by its name in the game's files. This takes none of the body's meshes.</summary>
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

	readonly Dictionary<(Material, string), Material> _painted = [];

	/// <summary>A soldier's head with a face paint on it, or null for a material that isn't a head's. Heads are ready for the paint, and leave it out.</summary>
	internal Material PaintedHead( Material head, string side, string name )
	{
		const string paints = "models/player/facepaint/facepaints_full";
		if ( head is null || GetMaterialSource( head )?.Source.Parameters.GetValueOrDefault( "$detail" ) != paints || Loadouts?.Paint( side, name ) is not { } paint ) return null;
		var key = (head, $"{side}_{name}".ToLowerInvariant());
		if ( _painted.TryGetValue( key, out var painted ) && painted.IsValid ) return painted;
		var bindings = new SourceMaterialOverrides();
		bindings.Textures["g_tDetail"] = GetSourceTexture( paints ).GetFrame( paint.Frame );
		bindings.Scalars["g_flSourceDetailBlendFactor"] = 1;
		bindings.Vectors["g_vSourceDetailTransformU"] = new( paint.Scale.x, 0, paint.Offset.x );
		bindings.Vectors["g_vSourceDetailTransformV"] = new( 0, paint.Scale.y, paint.Offset.y );
		return _painted[key] = CreateMaterialVariant( head, $"{System.IO.Path.ChangeExtension( head.Name, null )}_{key.Item2}.vmat", bindings );
	}

	/// <param name="stray">What to leave out wherever it is.</param>
	internal VmtNode ReadResource( string path, string stray = null )
	{
		if ( !TryOpenContentFile( path, out var stream ) ) return null;
		using var reader = new System.IO.StreamReader( stream );
		var text = reader.ReadToEnd();
		return ScriptManifest.Parse( stray is null ? text : text.Replace( stray, "" ), path, message => Log.Trace( message ) ).FirstOrDefault( node => node.IsBlock );
	}

	/// <summary>The game's guns kill in two or three hits. As with Counter-Strike's bots, soldiers hit for less, so a firefight lasts.</summary>
	internal override void ApplyWeaponDefaults( BaseCombatWeapon weapon, WeaponSetup setup, string worldModel )
	{
		base.ApplyWeaponDefaults( weapon, setup, worldModel );
		setup.NpcDamageScale = Css.Rules.NpcDamageScale;
	}

	protected internal override string[] VoicePatterns( string prefix, VoiceLine line ) => prefix == Army.Speechless
		? line switch { VoiceLine.Pain => ["German_Soldier.Pain_Generic"], VoiceLine.Death => ["German_Soldier.Death_Generic"], _ => [] } : line switch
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

	ScriptWeapon[] _weapons = [];
	/// <summary>The main weapons that soldiers can fight with, by their script names.</summary>
	internal IReadOnlySet<string> SoldierGuns { get; private set; } = new HashSet<string>();

	/// <summary>
	/// A soldier of each side for every class, with the main weapons the game gives that class. The armies of the Second World War
	/// have one soldier each, who takes the class of the weapon that they get.
	/// </summary>
	IEnumerable<EntityDefinition> SoldierDefinitions( ScriptWeapon[] scripts )
	{
		_weapons = scripts;
		SoldierGuns = scripts.Where( data => IsGun( data ) || data.WeaponType?.ToLowerInvariant() == "crossbow" ).Select( data => data.ClassName ).ToHashSet( StringComparer.OrdinalIgnoreCase );
		foreach ( var army in Army.All )
		{
			if ( UsualLoadoutsOf( army ) is not { } loadouts ) continue;
			string[] Weapons( string role ) => [.. loadouts.Weapons( army.Section, role, "primary" ).Where( SoldierGuns.Contains ).Select( name => name["weapon_".Length..].ToLowerInvariant() )];
			if ( army.IsOlder )
			{
				var weapons = Loadouts.Roles.SelectMany( Weapons ).Distinct().ToArray();
				if ( weapons.Length > 0 ) yield return Soldier( army, null, army.Title, weapons );
				continue;
			}
			foreach ( var role in Loadouts.Roles )
			{
				var weapons = Weapons( role );
				if ( weapons.Length > 0 ) yield return Soldier( army, role, $"{army.Title} {char.ToUpperInvariant( role[0] )}{role[1..]}", weapons );
			}
		}
	}

	EntityDefinition Soldier( Army army, string role, string title, string[] weapons ) =>
		new( Ident, EntityKind.Npc, SoldierPicture.NameOf( army, role ), title, SoldierPicture.ModelOf( army, role ), null )
		{
			ModelPath = army.Faces[0],
			RequiredPrefabs = [$"entities/weapons/{weapons[0]}.prefab"],
			Build = p =>
			{
				p.Root.AddComponent<SoldierAnimator>();
				p.Root.AddComponent<SoldierArms>();
				// Goes before the soldier, who starts with the weapon it chooses.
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
				// Two guns, a blade, two grenades, the class's equipment and a gas mask are more than an NPC holds by default.
				p.Root.AddComponent<Sandbox.Npcs.BaseNpcInventory>().MaxSlots = 8;
				npc.WeaponChoices = p.WeaponChoices( weapons );
				npc.Weapon = p.Equip( weapons[0] );
			}
		};

	/// <summary>What soldiers throw or launch goes one at a time, and nothing that explodes is used close by.</summary>
	static BaseCombatWeapon.NpcUsage NpcThrow( BaseCombatWeapon.NpcUsage use, float range ) => use with { MinRange = 0, MaxRange = range, BurstMin = 1, BurstMax = 1 };

	/// <summary>How far off soldiers open fire with each kind of gun, and how many rounds they let go at once.</summary>
	static BaseCombatWeapon.NpcUsage NpcUse( string type, bool automatic, BaseCombatWeapon.NpcUsage use ) => type switch
	{
		"machinegun" => use with { MaxRange = 4096, BurstMin = 6, BurstMax = 16 },
		"sniperrifle" or "ptrd" => use with { MaxRange = 8192, BurstMin = 1, BurstMax = 2 },
		"boltactionrifle" => use with { MaxRange = 4096, BurstMin = 1, BurstMax = 2 },
		"shotgun" => use with { MaxRange = 800, BurstMin = 1, BurstMax = 3 },
		"pistol" or "revolver" or "machinepistol" => use with { MaxRange = 1500 },
		"submachinegun" => use with { MaxRange = 2048 },
		_ => automatic ? use with { MaxRange = 4096 } : use with { MaxRange = 4096, BurstMin = 1, BurstMax = 4 }
	};
}
