using System;

namespace Source1.Mcv;

/// <summary>Reads the game's weapon scripts, and what other files of the game say about each weapon.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The weapons that the spawn menu pictures by the game's own icon on a card. The models of the fists show nothing to make a picture
	/// of, and the syrette of the morphine (w_morph, under 4 units long) would be only a speck.
	/// </summary>
	static readonly string[] IconCarded = ["fists", "morphine"];
	/// <summary>The path of the game's icon of a weapon, by the weapon's name without weapon_.</summary>
	static string Picture( string name ) => $"materials/panorama/images/icons/equipment/weapon_{name}.svg";
	/// <summary>The path of the model of the card with that icon.</summary>
	static string IconCard( string name ) => $"models/weapons/{name}_icon";
	/// <summary>Whether a weapon is pictured by its icon, and the game has that icon.</summary>
	bool HasIconCard( string name ) => IconCarded.Contains( name ) && GetContentPath( Picture( name ) ) is not null;

	/// <summary>The grenade that is on the muzzle in the picture of a weapon, or null for a weapon that isn't a rifle grenade.</summary>
	internal string GrenadeOnMuzzle( string name ) =>
		name.EndsWith( "_riflegrenade", StringComparison.Ordinal ) ? Rounds + RifleGrenade( name ) : null;

	/// <summary>
	/// The game's icon of the strike that binoculars call, or null for anything else. The icon of the binoculars that call more than one
	/// kind only shows binoculars.
	/// </summary>
	internal string StrikeSign( string name ) =>
		name is "binoculars_artillery" or "binoculars_barrage" or "binoculars_napalm" or "binoculars_phosphorus"
			&& GetContentPath( Picture( name ) ) is not null ? Picture( name ) : null;

	/// <summary>
	/// Mounts the model that a weapon's picture shows, and the card with a weapon's icon for the weapons that have one. Returns the path of
	/// the icon for the weapon bar, or null for the usual picture.
	/// </summary>
	private protected override string MountScriptIcon( MountContext context, string script, VmtNode root )
	{
		var file = System.IO.Path.GetFileNameWithoutExtension( script ).ToLowerInvariant();
		var name = file.StartsWith( "weapon_", StringComparison.Ordinal ) ? file["weapon_".Length..] : null;
		if ( name is null ) return null;
		var picture = new WeaponPictureLoader( name ) { Flags = ResourceFlags.DeveloperOnly };
		context.Add( ResourceType.Model, WeaponPictureLoader.PathOf( name ), picture );
		if ( !HasIconCard( name ) ) return null;
		context.Add( ResourceType.Model, IconCard( name ), new IconCardLoader( Picture( name ) ) { Flags = ResourceFlags.DeveloperOnly } );
		// The weapon bar shows the icon of the fists as well. That of the morphine is only one that a player can choose in its options.
		if ( name != "fists" ) return null;
		var path = $"{script}.icon.vtex";
		context.Add( ResourceType.Texture, path, new VectorIconLoader( Picture( name ) ) );
		return $"mount://{Ident}/{path}";
	}

	/// <summary>What the game's files say about its weapons, once they have been asked for.</summary>
	WeaponFacts _weaponFacts;
	internal WeaponFacts WeaponFacts => _weaponFacts ??= WeaponFacts.Read( this );

	internal override SourceModelWeaponData CreateWeaponData( VmtParameters script, VmtNode root ) => ScriptWeapon.Read( script, root );

	/// <summary>The years that the game has files with loadouts for.</summary>
	static readonly int[] LoadoutYears = [1918, 1941, 1945, 1953, 1963, 1964, 1965, 1966, 1967, 1968, 1969, 1970];
	/// <summary>The result of <see cref="ReadLoadouts"/>, once it has been asked for.</summary>
	Dictionary<string, int> _carriers;

	/// <summary>For each weapon, in how many more of the Viet Cong's loadouts than of the Americans' it is.</summary>
	Dictionary<string, int> ReadLoadouts()
	{
		var carriers = new Dictionary<string, int>( StringComparer.OrdinalIgnoreCase );
		string[] FilesOf( int year ) =>
			[$"resource/loadouts/vietnam_loadout_{year}.txt", $"resource/loadouts/vietnam_loadout_special_{year}.txt"];
		foreach ( var path in LoadoutYears.SelectMany( FilesOf ) )
		{
			if ( !TryOpenContentFile( path, out var stream ) ) continue;
			using var reader = new System.IO.StreamReader( stream );
			foreach ( var root in ScriptManifest.Parse( reader.ReadToEnd(), path, message => Log.Trace( message ) ) )
				foreach ( var side in root.GetBlock( "weapons" )?.Children ?? [] )
					Count( side, side.Name.Equals( "VC", StringComparison.OrdinalIgnoreCase ) ? 1 : -1 );
		}
		return carriers;

		void Count( VmtNode node, int side )
		{
			foreach ( var child in node.Children )
				if ( child.IsBlock ) Count( child, side );
				else if ( child.Name.StartsWith( "weapon_", StringComparison.OrdinalIgnoreCase ) )
					carriers[child.Name] = carriers.GetValueOrDefault( child.Name ) + side;
		}
	}

	/// <summary>
	/// Whether a weapon belongs more to the Viet Cong than to the Americans. It goes by the loadouts, or by the country the weapon is from
	/// if both have it as often or neither has it.
	/// </summary>
	bool IsVietnamese( string weapon, string origin )
	{
		_carriers ??= ReadLoadouts();
		var balance = _carriers.GetValueOrDefault( weapon );
		if ( balance != 0 ) return balance > 0;
		return origin?.TrimStart( '#' ).ToLowerInvariant() is "soviet_union" or "russian_empire" or "china" or "vietnam" or "north_vietnam"
			or "czechslovakia" or "poland" or "polish_peoples_republic" or "nazi_germany" or "japan";
	}

	/// <summary>Reads a weapon's script. The shared code reads the fields that other games have too, and this adds the rest.</summary>
	private protected override SourceModelWeaponData ReadWeaponScript( VmtNode root, string path, SkillConfig skill )
	{
		if ( base.ReadWeaponScript( root, path, skill ) is not { } data ) return null;

		var script = new VmtParameters( root.Values, path );
		// This game's viewmodels have no arms in them. These arms are for a player who isn't one of the game's soldiers.
		var isVietnamese = IsVietnamese( data.ClassName, script.String( "origin" ) );
		data.SeparateHandsModel = isVietnamese ? SoldierHands.Vietnamese : SoldierHands.American;
		data.PlayerAnimationExtension = script.String( "anim_prefix" );
		if ( script.Float( "DamageGeneric" ) is > 0 and var damage )
			data.ScriptDamage = data.PlayerDamage = data.NpcDamage = damage;
		// The script's rate is in rounds per minute.
		if ( script.Float( "FireRate" ) is > 0 and var rate ) data.CycleTime = 60 / rate;
		if ( script.Integer( "bullets_per_shot" ) is > 0 and var bullets ) data.Bullets = bullets;
		if ( data is ScriptWeapon { Modes: [var first, ..] } ) data.FullAuto = first is FireModes.Auto or FireModes.Slow or FireModes.Fast;

		var magazine = "clip_size";
		if ( data is ScriptWeapon { ClipSize: < 0, SecondaryClipSize: > 0 } launcher )
		{
			// The weapon that is only the launcher under a barrel uses the second half of its rifle's model, and its script uses the fields
			// for a second ammunition.
			magazine = "clip2_size";
			(data.ClipSize, data.SecondaryClipSize) = (data.SecondaryClipSize, -1);
			(data.PrimaryAmmo, data.SecondaryAmmo) = (data.SecondaryAmmo, null);
			if ( launcher.AlternateDelay > 0 ) data.CycleTime = launcher.AlternateDelay;
			if ( data.Sounds.Remove( "double_shot", out var shot ) ) data.Sounds["single_shot"] = shot;
		}

		// A script writes "30/90" for a magazine of 30 rounds and a reserve of 90. The shared code keeps only the magazine.
		if ( script.String( magazine )?.Split( '/' ) is [_, var max] && int.TryParse( max, out var reserve ) && reserve > 0 )
		{
			data.PrimaryReserveMax = reserve;
			data.PrimaryAmmo ??= data.ClassName;
			data.DefaultClip = Math.Max( data.ClipSize, 0 ) + reserve;
		}
		return data;
	}
}
