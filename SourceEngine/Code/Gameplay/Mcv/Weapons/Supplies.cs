using System;

namespace Source1.Mcv;

/// <summary>
/// A medical or ammunition box, which attack1 throws for others and attack2 uses on oneself, or morphine, which attack1 gives to
/// whoever is in front. The holder keeps the empty item, and gets one use back every half a minute.
/// </summary>
public sealed class Supplies : Tool
{
	[Property] public bool Heals { get; set; }
	[Property] public bool Drops { get; set; }

	internal const int Most = 3;
	const float Reach = 96;
	TimeSince _refused = 10;
	bool _spent, _explained;

	// The game acts on the press. Morphine isn't in its code, and acts when the needle is in.
	protected override float Moment => Drops ? 0 : base.Moment;
	protected override float Cycle => 1;
	protected override string Activity( bool alternate ) => alternate ? "ACT_VM_SELF" : Drops ? "ACT_VM_THROW" : "ACT_VM_GIVE";
	internal override IEnumerable<(string Name, bool Loop)> AdditionalViewSequences => Drops ? [("throw", false)] : [];

	GameObject Patient()
	{
		var hit = Scene.Trace.Ray( Owner.EyeTransform.ForwardRay, Reach ).IgnoreGameObjectHierarchy( Owner.GameObject ).WithoutTags( "trigger", "playerclip" ).Radius( 8 ).Run();
		return hit.GameObject?.GetComponentInParent<PlayerController>()?.GameObject ?? (hit.GameObject?.GetComponentInParent<IFighter>() as Component)?.GameObject;
	}

	protected override bool CanUse( bool alternate )
	{
		if ( !alternate && Drops ) return true;
		var target = alternate ? Owner.GameObject : Patient();
		return Heals ? Aid.IsHurt( target ) : Aid.NeedsRounds( target, false );
	}

	protected override void Refuse( bool alternate )
	{
		if ( _refused < 1 ) return;
		_refused = 0;
		Aid.Refuse( Owner, !alternate ? "Nobody in front of you is hurt." : Heals ? "You aren't hurt." : Aid.FullMessage( Owner.GameObject ) );
	}

	protected override bool Use( bool alternate )
	{
		var holder = Owner.GameObject;
		if ( !alternate && Drops )
		{
			var aim = Owner.EyeTransform;
			var start = Scene.Trace.Sphere( 6, aim.Position, aim.Position + aim.Forward * 26 + aim.Right * 5 + aim.Down * 2 ).IgnoreGameObjectHierarchy( holder ).WithoutTags( "trigger", "playerclip" ).Run();
			Throw( holder, start.EndPosition, aim.Forward * (250 + 450 * Math.Min( Owner.Velocity.Length / 268.5f, 1 )) );
			return true;
		}

		var target = alternate ? holder : Patient();
		if ( Heals ? !Aid.Heal( target, Aid.Kit ) : !Aid.Refill( target ) ) return false;
		Aid.PlaySound( Heals ? "HealthKit.Use" : "BaseCombatCharacter.AmmoUse", target.WorldPosition + Vector3.Up * 40 );
		if ( target != holder ) target.GetComponent<IFighter>()?.Thank();
		Hint.Tell( Owner, !alternate ? "You healed them." : Heals ? "You healed yourself." : "You refilled your guns." );
		return true;
	}

	internal void Throw( GameObject thrower, Vector3 from, Vector3 velocity ) =>
		SupplyBox.Throw( thrower, MountContent.OfWeapon( this ), Script?.WorldModel, Heals, from, velocity );

	// An empty one stays, and is put away once its clip has played.
	protected override void OnSpent() => _spent = true;
	protected override bool OnCanSwitchTo() => base.OnCanSwitchTo() && (!HasOwner || HasPrimaryAmmo());

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_spent = false;
		if ( _explained || !HasOwner || Owner.IsProxy ) return;
		_explained = true;
		WeaponCards.Explain( this, !Drops ? "Attack: give morphine to whoever is in front of you. Aim: heal yourself."
			: Heals ? "Attack: throw a medical box for others. Aim: heal yourself." : "Attack: throw an ammunition box for others. Aim: refill your own guns." );
	}

	protected override void OnAdded( BaseInventoryComponent inventory )
	{
		base.OnAdded( inventory );
		if ( Networking.IsHost ) SupplyReturns.Begin( inventory );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( !Networking.IsHost || !_spent || !NextPrimaryFire ) return;
		_spent = false;
		if ( HasOwner && Inventory.IsValid() && Inventory.ActiveItem == this && !HasPrimaryAmmo() ) Inventory.SwitchToBest();
	}
}

/// <summary>Gives a player who carries boxes one back every half a minute. It's on the player because an item that's put away does nothing.</summary>
[Hide]
public sealed class SupplyReturns : Component
{
	const float ReturnTime = 30;
	readonly Dictionary<BaseAmmoResource, TimeUntil> _next = [];

	internal static void Begin( BaseInventoryComponent inventory )
	{
		if ( !inventory.GetComponent<PlayerController>().IsValid() ) return;
		inventory.GetOrAddComponent<SupplyReturns>().Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<BaseInventoryComponent>() is not { } inventory ) return;
		// Both sides' boxes share a count, which rises once for the two.
		var kinds = inventory.Items.OfType<Supplies>().Select( item => item.PrimaryAmmoType ).Where( kind => kind is not null ).Distinct().ToArray();
		foreach ( var kind in kinds )
		{
			var left = inventory.GetAmmo( kind );
			if ( left >= Supplies.Most || !_next.TryGetValue( kind, out var next ) ) _next[kind] = ReturnTime;
			else if ( next )
			{
				_next[kind] = ReturnTime;
				inventory.SetAmmo( kind, left + 1 );
			}
		}
	}
}

/// <summary>What the game's boxes do for people. Its amounts of health are for someone who has a hundred.</summary>
// Without this, the games of other players can't find what the host calls in it.
[Library]
static class Aid
{
	internal const float Kit = 50;
	enum Kinds { None, Gun, Launcher, Grenade }

	static Kinds KindOf( Weapon weapon ) => (weapon.Setup.Data as ScriptWeapon)?.WeaponType?.ToLowerInvariant() switch
	{
		"pistol" or "revolver" or "machinepistol" or "submachinegun" or "rifle" or "carbine" or "battlerifle" or "boltactionrifle" or "sniperrifle"
			or "shotgun" or "machinegun" or "ptrd" or "crossbow" or "flaregun" or "c4" => Kinds.Gun,
		"rocketlauncher" or "grenadelauncher" or "riflegrenade" => Kinds.Launcher,
		"grenade" or "smokegrenade" => Kinds.Grenade,
		_ => Kinds.None
	};

	/// <summary>Boxes are for players and the game's own soldiers.</summary>
	internal static IEnumerable<GameObject> People( Scene scene ) => scene.GetAllComponents<PlayerController>().Select( player => player.GameObject )
		.Concat( scene.GetAllComponents<IFighter>().OfType<Component>().Select( soldier => soldier.GameObject ) ).Where( person => Npcs.HealthOf( person ) is { Health: > 0 } );

	internal static bool AreEnemies( GameObject one, GameObject other ) =>
		one.GetComponent<CombatNpc>()?.GetDisposition( other ) == Sandbox.Npcs.Disposition.Hostile || other.GetComponent<CombatNpc>()?.GetDisposition( one ) == Sandbox.Npcs.Disposition.Hostile;

	internal static bool IsHurt( GameObject target, float share = 1 ) => Npcs.HealthOf( target ) is { Health: > 0 } health && health.Health < health.MaxHealth * share;

	internal static bool Heal( GameObject target, float amount )
	{
		if ( !IsHurt( target ) ) return false;
		var health = Npcs.HealthOf( target );
		health.Health = Math.Min( health.Health + amount * health.MaxHealth / 100, health.MaxHealth );
		Recovery.Begin( target );
		return true;
	}

	static IEnumerable<(Weapon Weapon, Kinds Kind, BaseAmmoResource Ammo)> Carried( GameObject target ) => target?.GetComponent<BaseInventoryComponent>() is not { } inventory ? []
		: inventory.Items.OfType<Weapon>().SelectMany( Pools ).Where( item => item.Kind != Kinds.None && item.Weapon.UsesAmmo && item.Ammo is { MaxReserve: > 0 } );

	/// <summary>A rifle with a launcher or a rifle grenade carries for both, and its grenades count as a launcher's.</summary>
	static IEnumerable<(Weapon Weapon, Kinds Kind, BaseAmmoResource Ammo)> Pools( Weapon weapon )
	{
		if ( weapon is not Firearm { GrenadeScript: not null } gun ) return [(weapon, KindOf( weapon ), weapon.PrimaryAmmoType)];
		return [(weapon, KindOf( weapon ), gun.GunAmmo), (weapon, Kinds.Launcher, gun.GrenadeAmmo)];
	}

	static int Room( BaseInventoryComponent inventory, BaseAmmoResource ammo ) => Math.Max( ammo.MaxReserve - inventory.GetAmmo( ammo ), 0 );

	static int Add( Weapon weapon, BaseAmmoResource ammo, int rounds )
	{
		rounds = Math.Min( rounds, Room( weapon.Inventory, ammo ) );
		if ( rounds > 0 ) weapon.Inventory.SetAmmo( ammo, weapon.Inventory.GetAmmo( ammo ) + rounds );
		return rounds;
	}

	/// <summary>Whether a box would give someone anything. One's own has nothing that explodes.</summary>
	internal static bool NeedsRounds( GameObject target, bool explosives ) => target?.GetComponent<IFighter>() is { } soldier ? explosives && soldier.LacksGrenades
		: Carried( target ).Any( item => (explosives || item.Kind == Kinds.Gun) && Room( item.Weapon.Inventory, item.Ammo ) > 0 );

	/// <summary>Whether a gun of someone's has less than half of the rounds it can.</summary>
	internal static bool IsLow( GameObject target ) => Carried( target ).Any( item => item.Kind == Kinds.Gun && Room( item.Weapon.Inventory, item.Ammo ) > item.Ammo.MaxReserve * 0.5f );

	internal static string FullMessage( GameObject target )
	{
		var kinds = Carried( target ).Select( item => item.Kind ).ToHashSet();
		return kinds.Contains( Kinds.Gun ) ? "Your guns have all the ammunition you can carry." : kinds.Count > 0 ? "Rockets and grenades only come from others' boxes." : "You have no gun that takes this ammunition.";
	}

	/// <summary>All that someone's own box does: every gun's reserve, to the top.</summary>
	internal static bool Refill( GameObject target ) => Carried( target ).Where( item => item.Kind == Kinds.Gun ).ToArray().Sum( item => Add( item.Weapon, item.Ammo, int.MaxValue ) ) > 0;

	/// <summary>A magazine for each gun, as far as the rounds go. Returns how many that took.</summary>
	internal static int GiveMagazines( GameObject target, int rounds )
	{
		var given = 0;
		foreach ( var (weapon, kind, ammo) in Carried( target ).ToArray() )
			if ( kind == Kinds.Gun ) given += Add( weapon, ammo, Math.Min( weapon.UsesPrimaryClip ? (weapon as Firearm)?.MagazineSize ?? weapon.PrimaryClipSize : 1, rounds - given ) );
		return given;
	}

	/// <summary>What's left in a box for every gun, and one more of everything that explodes.</summary>
	internal static bool GiveBox( GameObject target, int rounds, bool explosives )
	{
		if ( target.GetComponent<IFighter>() is { } soldier ) return explosives && soldier.Restock();
		return Carried( target ).ToArray().Sum( item => item.Kind == Kinds.Gun ? Add( item.Weapon, item.Ammo, rounds ) : explosives ? Add( item.Weapon, item.Ammo, 1 ) : 0 ) > 0;
	}

	internal static void Refuse( PlayerController player, string why )
	{
		PlaySound( "Player.UseDeny", player.EyeTransform.Position );
		Hint.Tell( player, why );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void PlaySound( string name, Vector3 position )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( name, "mcv" ) is { } sound ) Sound.Play( sound, position );
	}
}

/// <summary>After a box has healed someone, their health goes on rising by itself until they're hurt again. A medic's own stops short of full.</summary>
[Hide]
public sealed class Recovery : Component
{
	const float Interval = 0.5f, MedicShare = 0.75f;
	float _last;
	TimeUntil _next;

	internal static void Begin( GameObject target )
	{
		var recovery = target.GetOrAddComponent<Recovery>();
		recovery.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked;
		recovery._last = Npcs.HealthOf( target ).Health;
		recovery._next = Interval;
	}

	static bool IsMedic( GameObject person ) => person.GetComponent<IFighter>() is { } soldier ? soldier.IsMedic
		: person.GetComponent<BaseInventoryComponent>()?.Items.Any( item => item is Supplies { Heals: true, Drops: true } ) == true;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_next ) return;
		_next = Interval;
		var health = Npcs.HealthOf( GameObject );
		var most = health is null ? 0 : health.MaxHealth * (IsMedic( GameObject ) ? MedicShare : 1);
		if ( health is not { Health: > 0 } || health.Health < _last || health.Health >= most )
		{
			Destroy();
			return;
		}
		health.Health = _last = Math.Min( health.Health + health.MaxHealth / 100, most );
	}
}
