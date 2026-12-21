using System;
using Sandbox.Npcs.Layers;
using Source1.Mcv;

namespace Source1.Valve;

public sealed partial class MilitaryConflictVietnam
{
	internal override bool HasLooseDebris => true;
	internal override bool HasFadedContent => true;
	internal override bool BulletsReachHitboxes => true;
	// A squad's blades need the pose of a soldier who may be among them, and still be loading.
	internal override bool LoadsModelsUndisturbed => true;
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

	internal VmtNode ReadResource( string path )
	{
		if ( !TryOpenContentFile( path, out var stream ) ) return null;
		using var reader = new System.IO.StreamReader( stream );
		return ScriptManifest.Parse( reader.ReadToEnd(), path, message => Log.Trace( message ) ).FirstOrDefault( node => node.IsBlock );
	}

	/// <summary>The game's guns kill in two or three hits. As with Counter-Strike's bots, soldiers hit for less, so a firefight lasts.</summary>
	internal override void ApplyWeaponDefaults( BaseCombatWeapon weapon, WeaponSetup setup, string worldModel )
	{
		base.ApplyWeaponDefaults( weapon, setup, worldModel );
		setup.NpcDamageScale = Css.Rules.NpcDamageScale;
	}

	protected internal override string[] VoicePatterns( string prefix, VoiceLine line ) => line switch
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

	/// <summary>A soldier of each side for every class, with the main weapons the game gives that class.</summary>
	IEnumerable<EntityDefinition> SoldierDefinitions( IReadOnlyCollection<string> guns )
	{
		if ( Loadouts is not { } loadouts ) yield break;
		foreach ( var (side, title, friendly, faces) in new[] { (Loadouts.American, "US", true, Soldiers.Americans), (Loadouts.Vietnamese, "VC", false, Soldiers.VietCong) } )
			for ( var i = 0; i < Loadouts.Roles.Length; i++ )
			{
				var role = Loadouts.Roles[i];
				var weapons = loadouts.Weapons( side, role, "primary" ).Select( name => name["weapon_".Length..].ToLowerInvariant() ).Where( guns.Contains ).ToArray();
				if ( weapons.Length > 0 )
					yield return Soldier( side, role, $"{title} {char.ToUpperInvariant( role[0] )}{role[1..]}", friendly, faces, faces[i % faces.Length], weapons );
			}
	}

	EntityDefinition Soldier( string side, string role, string title, bool friendly, string[] faces, string preview, string[] weapons ) =>
		new( Ident, EntityKind.Npc, $"{side.ToLowerInvariant()}_{role}", title, preview, "rifle_menu" )
		{
			ModelPath = faces[0],
			RequiredPrefabs = [$"entities/weapons/{weapons[0]}.prefab"],
			Build = p =>
			{
				p.Root.AddComponent<SoldierAnimator>();
				// Goes before the soldier, who starts with the weapon it chooses.
				var choice = p.Root.AddComponent<SpawnChoice>();
				choice.ModelChoices = [.. faces];
				choice.Team = side;
				var npc = p.Npc<Soldier>();
				npc.Side = side;
				npc.Role = role;
				npc.Friendly = friendly;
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
