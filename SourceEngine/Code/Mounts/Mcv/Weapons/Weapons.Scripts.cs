using System;

namespace Source1.Mcv;

/// <summary>Reads the game's weapon scripts and loadouts.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The years for which the game has loadout files.</summary>
	static readonly int[] LoadoutYears = [1918, 1941, 1945, 1953, 1963, 1964, 1965, 1966, 1967, 1968, 1969, 1970];

	/// <summary>See <see cref="ReadLoadoutBalance"/>.</summary>
	Dictionary<string, int> _loadoutBalance;

	WeaponFacts _weaponFacts;
	internal WeaponFacts WeaponFacts => _weaponFacts ??= WeaponFacts.Read( this );

	internal override SourceModelWeaponData CreateWeaponData( VmtParameters script, VmtNode root ) => WeaponScriptData.Read( script, root );

	/// <summary>Adds what only this game's scripts have to what the shared code reads.</summary>
	private protected override SourceModelWeaponData ReadWeaponScript( VmtNode root, string path, SkillConfig skill )
	{
		if ( base.ReadWeaponScript( root, path, skill ) is not { } data ) return null;

		var script = new VmtParameters( root.Values, path );
		// This game's viewmodels come without arms. These are for players who don't look like one of its soldiers.
		var isVietnamese = data is WeaponScriptData { AddOn: { } addOn } ? addOn.HasVietnameseArms
			: IsVietCongWeapon( data.ClassName, script.String( "origin" ) );
		data.SeparateHandsModel = isVietnamese ? SoldierHands.Vietnamese : SoldierHands.American;
		data.PlayerAnimationExtension = script.String( "anim_prefix" );
		if ( script.Float( "DamageGeneric" ) is > 0 and var damage )
			data.ScriptDamage = data.PlayerDamage = data.NpcDamage = damage;
		// Rounds per minute.
		if ( script.Float( "FireRate" ) is > 0 and var rate ) data.CycleTime = 60 / rate;
		if ( script.Integer( "bullets_per_shot" ) is > 0 and var bullets ) data.Bullets = bullets;
		if ( data is WeaponScriptData { Modes: [var first, ..] } )
			data.FullAuto = first is FireModes.Auto or FireModes.Slow or FireModes.Fast;

		var magazine = "clip_size";
		if ( data is WeaponScriptData { ClipSize: < 0, SecondaryClipSize: > 0 } launcher )
		{
			// A launcher that is mounted under a rifle's barrel shares its rifle's model, and its script uses the fields for a secondary
			// fire.
			magazine = "clip2_size";
			(data.ClipSize, data.SecondaryClipSize) = (data.SecondaryClipSize, -1);
			(data.PrimaryAmmo, data.SecondaryAmmo) = (data.SecondaryAmmo, null);
			if ( launcher.AlternateDelay > 0 ) data.CycleTime = launcher.AlternateDelay;
			if ( data.Sounds.Remove( "double_shot", out var shot ) ) data.Sounds["single_shot"] = shot;
		}

		// "30/90" is a magazine of 30 rounds and a reserve of 90. The shared code only reads the magazine.
		if ( script.String( magazine )?.Split( '/' ) is [_, var max] && int.TryParse( max, out var reserve ) && reserve > 0 )
		{
			data.PrimaryReserveMax = reserve;
			data.PrimaryAmmo ??= data.ClassName;
			data.DefaultClip = Math.Max( data.ClipSize, 0 ) + reserve;
		}
		return data;
	}

	/// <summary>Whether more Viet Cong than American loadouts have a weapon. If they tie, its country of origin decides.</summary>
	bool IsVietCongWeapon( string weapon, string origin )
	{
		_loadoutBalance ??= ReadLoadoutBalance();
		var balance = _loadoutBalance.GetValueOrDefault( weapon );
		if ( balance != 0 ) return balance > 0;
		return origin?.TrimStart( '#' ).ToLowerInvariant() is "soviet_union" or "russian_empire" or "china" or "vietnam" or "north_vietnam"
			or "czechslovakia" or "poland" or "polish_peoples_republic" or "nazi_germany" or "japan";
	}

	/// <summary>For each weapon, the number of Viet Cong loadouts with it minus the number of American ones.</summary>
	Dictionary<string, int> ReadLoadoutBalance()
	{
		var balance = new Dictionary<string, int>( StringComparer.OrdinalIgnoreCase );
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
		return balance;

		void Count( VmtNode node, int side )
		{
			foreach ( var child in node.Children )
				if ( child.IsBlock ) Count( child, side );
				else if ( child.Name.StartsWith( "weapon_", StringComparison.OrdinalIgnoreCase ) )
					balance[child.Name] = balance.GetValueOrDefault( child.Name ) + side;
		}
	}
}
