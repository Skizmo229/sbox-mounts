using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A soldier of one of the six classes. On spawning they get random weapons for the slots of their class (<see cref="Loadouts"/>) and
/// random clothes (<see cref="Outfit"/>), both by the game's rules.
/// </summary>
[Title( "MCV Soldier" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class Soldier : CombatNpc
{
	/// <summary>
	/// The engine's own property, with a slider in the Sandbox game's menu. Without limits, the menu shows a bare number there. More health
	/// than the soldier began with counts as full health.
	/// </summary>
	[Property, Title( "Health" ), Range( 1, 1000 ), Step( 1 ), ClientEditable]
	public new float Health
	{
		get => base.Health;
		set
		{
			base.Health = value;
			if ( Networking.IsHost && value > MaxHealth ) MaxHealth = value;
		}
	}

	/// <summary>The army: US, VC, WW2_US, WW2_GER or WW2_SOV.</summary>
	[Property] public string Side { get; set; }
	/// <summary>The class, one of <see cref="Loadouts.Roles"/>. If empty, a class is picked that can carry the soldier's weapon.</summary>
	[Property] public string Role { get; set; }
	/// <summary>Null if <see cref="Side"/> names no army.</summary>
	internal Army Army => Army.Find( Side );
	string LoadoutSection => Army?.LoadoutSection;

	/// <summary>The clothes, as an <see cref="Outfit"/> in JSON. Every machine dresses its own copy of the soldier.</summary>
	[Sync( SyncFlags.FromHost )] public string OutfitJson { get; private set; }

	BaseCombatWeapon _primary;
	BaseCombatWeapon _sidearm;
	/// <summary>What only this class has, such as a rocket launcher, a flamethrower or a supply box.</summary>
	BaseCombatWeapon _equipment;
	Melee _meleeWeapon;
	readonly List<GrenadeWeapon> _grenades = [];
	Model _ragdollSetFor;
	readonly SoldierDresser _dresser = new();
	TimeUntil _nextFlinch;

	/// <summary>Null if the game's files can't be read.</summary>
	Loadouts Loadouts => (Renderer?.GetComponent<MountedModel>( true )?.SourceMount as MilitaryConflictVietnam)?.GetLoadouts( Army );

	protected override void OnStart()
	{
		// SpawnChoice ran before this, so the soldier already has a face and a primary weapon.
		var needsLoadout = Networking.IsHost && OutfitJson is null;
		if ( needsLoadout && string.IsNullOrEmpty( Role ) )
		{
			// Prefabs of the Second World War come without a class.
			Role = Loadouts?.PickRoleFor( LoadoutSection, GetScriptName( Weapon ) ) ?? Loadouts.Roles[0];
			Medic = Role == "medic";
		}
		var secondary = needsLoadout && Loadouts is { } loadouts ? loadouts.PickSecondaryItems( LoadoutSection, Role ) : default;
		var outfit = needsLoadout ? PickVoiceAndOutfit( secondary.Equipment ) : null;
		base.OnStart();
		if ( Animation.IsValid() ) Animation.Triggered += OnAnimationTriggered;
		if ( needsLoadout && Inventory.IsValid() && Weapon is Weapon primary )
			EquipLoadout( primary, secondary, outfit?.HasGasMask == true );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( Networking.IsHost && _nextWeaponChoice && Health > 0 )
		{
			_nextWeaponChoice = 0.25f;
			ChooseWeapon();
			UpdateCare();
			SeekFlag();
		}
		if ( Health > 0 && Renderer.IsValid() && Renderer.Model is { IsError: false } model )
			NpcCorpse.PrepareRagdoll( Renderer, model, ref _ragdollSetFor );
		_dresser.Update( Renderer, Army, OutfitJson );
	}

	protected override void OnDestroy()
	{
		if ( Animation.IsValid() ) Animation.Triggered -= OnAnimationTriggered;
		base.OnDestroy();
	}

	/// <summary>
	/// When a vehicle is deleted, the engine takes whoever sits in it out. For a soldier who is being deleted too, that would leave their
	/// collision behind, and the next thing that spawns would land on it.
	/// </summary>
	public override void OnParentDestroy()
	{
		if ( !GameObject.IsDestroyed ) base.OnParentDestroy();
	}

	protected override void OnDamaged( Component.IDamageable.DamageEvent damage )
	{
		// Otherwise a player without a uniform could shoot soldiers, and they would never fight back. Friends are forgiven
		if ( damage.Instigator.IsValid() && GetDisposition( damage.Instigator ) == Disposition.Neutral )
			SetRelationship( damage.Instigator, Disposition.Hostile, priority: 10 );
		base.OnDamaged( damage );
		if ( Health < 1 || _nextFlinch > 0 || !Animation.IsValid() ) return;
		_nextFlinch = Game.Random.Float( 0.5f, 1 );
		Animation.Trigger( $"flinch_{Characters.GetFlinchRegion( damage.DamageInfo )}" );
	}

	void OnAnimationTriggered( string name )
	{
		if ( name == SwingTrigger ) SinceMeleeSwing = 0;
	}

	void EquipLoadout( Weapon primary, Loadouts.SecondaryItems secondary, bool wearsGasMask )
	{
		_primary = primary;
		_sidearm = GiveWeapon( secondary.Sidearm );
		_equipment = GiveWeapon( secondary.Equipment );
		foreach ( var name in secondary.Grenades ?? [] )
			if ( GiveWeapon( name ) is GrenadeWeapon grenade ) _grenades.Add( grenade );
		_spawnedGrenades = [.. _grenades.Select( GetScriptName )];
		_box = _equipment as SupplyItem;
		_meleeWeapon = GiveWeapon( Loadouts?.PickMelee( LoadoutSection, GetScriptName( _primary ) ) ) as Melee;
		var mask = wearsGasMask ? GiveWeapon( Loadouts?.GetGasMask( LoadoutSection, Role ) ) as GasMask : null;
		SwitchTo( _primary );
		if ( mask.IsValid() ) mask.IsWorn = true;
		_nextThrow = Game.Random.Float( 2, 12 );
		_nextEquipmentUse = Game.Random.Float( 2, 8 );
	}

	/// <summary>Name of a weapon's script. The prefab has the same name without "weapon_".</summary>
	static string GetScriptName( BaseCombatWeapon weapon ) =>
		$"weapon_{System.IO.Path.GetFileNameWithoutExtension( weapon?.GameObject.PrefabInstanceSource ?? "" )}";

	/// <summary>Adds a weapon to the inventory by its script name. Null if there is no such weapon.</summary>
	BaseCombatWeapon GiveWeapon( string name )
	{
		if ( name is null ) return null;
		return GameObject.GetPrefab( Loadouts.GetPrefabPath( MountContent.Of( GameObject ), name ) ) is { } prefab
			? Inventory.Pickup( prefab ) as BaseCombatWeapon : null;
	}

	void SwitchTo( BaseCombatWeapon weapon )
	{
		if ( !weapon.IsValid() || Weapon == weapon ) return;
		Inventory.Switch( weapon );
		_sinceDraw = 0;
	}

	/// <summary>Null if the body or the game's files aren't there.</summary>
	/// <param name="equipment">Script name of the class's equipment, which the soldier may wear gear for.</param>
	Outfit PickVoiceAndOutfit( string equipment )
	{
		if ( Loadouts is not { } loadouts || Renderer.GetComponent<MountedModel>( true ) is not { } body ) return null;
		var model = body.SpawnModel ?? body.ModelPath;
		Voice = Army?.VoicePrefix ?? SoldierModels.GetVoicePrefix( model );
		var outfit = Outfit.PickRandom( loadouts, LoadoutSection, Role, model, [GetScriptName( Weapon ), equipment], allowGasMask: true );
		OutfitJson = Json.Serialize( outfit );
		return outfit;
	}
}
