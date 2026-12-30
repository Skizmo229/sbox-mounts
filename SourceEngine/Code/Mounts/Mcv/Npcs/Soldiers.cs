using System;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

// The soldiers' prefabs and voices.
public sealed partial class MilitaryConflictVietnam
{
	WeaponScriptData[] _weaponScripts = [];
	/// <summary>Script names of the primary weapons that NPCs can fight with.</summary>
	internal IReadOnlySet<string> SoldierPrimaries { get; private set; } = new HashSet<string>();

	/// <summary>The soldiers only carry the game's own weapons.</summary>
	partial void AddSoldiers( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities ) =>
		entities.AddRange( CreateSoldierDefinitions( [.. scripts.OfType<WeaponScriptData>().Where( data => data.AddOn is null )] ) );

	/// <summary>
	/// One soldier per class for the armies of the Vietnam War, with the primary weapons of that class. The armies of the Second World War
	/// have one soldier each, who takes a class that fits the weapon that they get.
	/// </summary>
	IEnumerable<EntityDefinition> CreateSoldierDefinitions( WeaponScriptData[] scripts )
	{
		_weaponScripts = scripts;
		SoldierPrimaries = scripts.Where( data => IsGun( data ) || data.WeaponType?.ToLowerInvariant() == "crossbow" )
			.Select( data => data.ClassName ).ToHashSet( StringComparer.OrdinalIgnoreCase );
		foreach ( var army in Army.All )
		{
			if ( GetDefaultLoadouts( army ) is not { } loadouts ) continue;
			// Names of the weapons' prefabs.
			string[] GetPrimaries( string role ) =>
				[.. loadouts.GetWeapons( army.LoadoutSection, role, "primary" ).Where( SoldierPrimaries.Contains )
					.Select( name => name["weapon_".Length..].ToLowerInvariant() )];
			if ( army.IsWw2 )
			{
				var weapons = Loadouts.Roles.SelectMany( GetPrimaries ).Distinct().ToArray();
				if ( weapons.Length > 0 ) yield return CreateSoldierDefinition( army, null, army.Title, weapons );
				continue;
			}
			foreach ( var role in Loadouts.Roles )
			{
				var weapons = GetPrimaries( role );
				if ( weapons.Length > 0 ) yield return CreateSoldierDefinition( army, role, $"{army.Title} {Capitalize( role )}", weapons );
			}
		}
	}

	/// <param name="role">Null for a soldier who takes a class that fits their weapon.</param>
	/// <param name="weapons">Prefab names of the primary weapons that the soldier can have.</param>
	EntityDefinition CreateSoldierDefinition( Army army, string role, string title, string[] weapons ) =>
		new( Ident, EntityKind.Npc, SoldierPicture.GetPrefabName( army, role ), title, SoldierPicture.GetModelPath( army, role ), null )
		{
			ModelPath = army.Faces[0],
			RequiredPrefabs = [$"entities/weapons/{weapons[0]}.prefab"],
			Build = p =>
			{
				p.Root.AddComponent<SoldierAnimator>();
				p.Root.AddComponent<SoldierWeaponPicker>();
				// Before the Soldier component, which starts with the weapon that this chooses.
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
				// Two guns, a melee weapon, two grenades, the class's equipment and a gas mask are more than an NPC holds by default.
				p.Root.AddComponent<Sandbox.Npcs.BaseNpcInventory>().MaxSlots = 8;
				npc.WeaponChoices = p.WeaponChoices( weapons );
				npc.Weapon = p.Equip( weapons[0] );
				ThumbnailView.Character.AddTo( p.Root );
			}
		};

	protected internal override string[] VoicePatterns( string prefix, VoiceLine line )
	{
		// The Soviets have no recorded words. As in the game, they make the sounds of the Germans.
		if ( prefix == Army.SovietVoicePrefix )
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
}
