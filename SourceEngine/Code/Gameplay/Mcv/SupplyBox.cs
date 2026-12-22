using System;

namespace Source1.Mcv;

/// <summary>
/// A medical or ammunition box in the world. It gives a little to everyone beside it each second, and all that's left to a friend of
/// whoever threw it who touches it, or to anyone who presses use.
/// </summary>
[Hide]
public sealed class SupplyBox : Component, Component.IPressable
{
	public enum Sources
	{
		/// <summary>Thrown by someone, and gone once it's used or a minute has passed.</summary>
		Thrown,
		/// <summary>Spawned as a thing to pick up, and gone once it's used, however long that takes.</summary>
		Item,
		/// <summary>Placed by a map as a thing to use, which comes back.</summary>
		Placed,
		/// <summary>A model of one, spawned or part of a map's scenery. It only answers use, and fills up again.</summary>
		Prop
	}

	[Property, Sync( SyncFlags.FromHost )] public bool Heals { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public Sources Source { get; set; }
	[Sync( SyncFlags.FromHost )] public GameObject Thrower { get; private set; }
	/// <summary>How many of its doses or rounds are left.</summary>
	[Sync( SyncFlags.FromHost )] public float Left { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool Empty { get; private set; }

	const float Doses = 75, Rounds = 100, Dose = 5, Range = 64, Interval = 1, Lifetime = 60, ReturnTime = 30;
	// How far from the box itself someone touches it, to the sides and up.
	static readonly Vector3 Touch = new( 24, 24, 12 );
	/// <summary>Boxes in a pile don't block each other's view of who is beside them.</summary>
	const string Tag = "supply_box";
	TimeUntil _nextDose, _returns;
	TimeSince _age;
	bool _hidden;

	internal static void Throw( GameObject thrower, string mount, string model, bool heals, Vector3 position, Vector3 velocity )
	{
		if ( model is null ) return;
		var others = thrower.Scene.GetAllComponents<SupplyBox>().Where( other => other.Source == Sources.Thrown && other.Thrower == thrower && other.Heals == heals );
		foreach ( var old in others.OrderByDescending( other => (float)other._age ).SkipLast( Supplies.Most - 1 ).ToArray() ) old.GameObject.Destroy();

		var go = new GameObject( false, heals ? "Medical box" : "Ammunition box" );
		go.WorldPosition = position;
		go.WorldRotation = Rotation.FromYaw( thrower.WorldRotation.Yaw() );
		go.Tags.Add( "removable" );
		var box = go.AddComponent<SupplyBox>();
		box.Heals = heals;
		box.Thrower = thrower;
		var visual = new GameObject( go, true, "Visual" );
		var renderer = visual.AddComponent<SkinnedModelRenderer>();
		renderer.UseAnimGraph = false;
		var loader = visual.AddComponent<MountedModel>();
		loader.MountName = mount;
		loader.ModelPath = model;
		loader.Renderer = renderer;
		loader.Collider = go.AddComponent<ModelCollider>();
		go.AddComponent<Rigidbody>().Velocity = velocity;
		go.Enabled = true;
		go.NetworkSpawn();
	}

	/// <summary>A box to spawn from the menu and pick up.</summary>
	internal static EntityDefinition Item( string mount, string name, string title, string model, bool heals ) => new( mount, EntityKind.Pickup, name, title, model, null )
	{
		Build = p =>
		{
			p.Root.Tags.Add( "prop", "removable" );
			p.Root.NetworkMode = NetworkMode.Object;
			p.Root.Network.SetOrphanedMode( NetworkOrphaned.ClearOwner );
			Place( p.Root, heals, Sources.Item );
			var collider = p.Root.AddComponent<ModelCollider>();
			p.Root.AddComponent<Rigidbody>().EnableImpactDamage = false;
			p.AddModel( new GameObject( p.Root, true, "Visual" ) );
			p.Model.Collider = collider;
		}
	};

	/// <summary>Makes a box of one that a map places.</summary>
	internal static SupplyBox Place( GameObject go, bool heals, Sources source = Sources.Placed )
	{
		var box = go.AddComponent<SupplyBox>();
		box.Heals = heals;
		box.Source = source;
		return box;
	}

	/// <summary>Whether a model is a box that heals or one with ammunition, or null for anything else.</summary>
	internal static bool? HealsAs( Model model ) => MountContent.Of( model ) != "mcv" ? null : System.IO.Path.GetFileName( model.Name ).Split( '.' )[0].ToLowerInvariant() switch
	{
		"w_medicbox" or "w_vcmedicbox" => true,
		"w_box" or "w_vcammobox" => false,
		_ => null
	};

	protected override void OnStart()
	{
		Tags.Add( Tag );
		if ( Networking.IsHost ) Left = Heals ? Doses : Rounds;
		_age = 0;
		_nextDose = Interval;
	}

	protected override void OnUpdate()
	{
		var hide = Empty && Source == Sources.Placed;
		if ( hide == _hidden ) return;
		_hidden = hide;
		foreach ( var renderer in GetComponentsInChildren<ModelRenderer>( true ) ) renderer.Enabled = !hide;
		foreach ( var collider in GetComponentsInChildren<Collider>( true ) ) collider.Enabled = !hide;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( Empty )
		{
			if ( !_returns ) return;
			Empty = false;
			Left = Heals ? Doses : Rounds;
		}
		if ( Source == Sources.Prop ) return;
		if ( Source is Sources.Thrown or Sources.Item )
		{
			if ( Source == Sources.Thrown && _age > Lifetime )
			{
				GameObject.Destroy();
				return;
			}
			var bounds = GameObject.GetBounds();
			var touch = new BBox( bounds.Mins - Touch.WithZ( 0 ), bounds.Maxs + Touch );
			// A box of ammunition set down against a mounted gun goes into it, and one against a vehicle into its guns.
			if ( !Heals && (Scene.GetAll<MountedGun>().Any( gun => touch.Overlaps( gun.GameObject.GetBounds() ) && gun.Resupply() )
				|| Scene.GetAll<VehicleTurret>().Any( turret => touch.Overlaps( turret.GameObject.GetBounds() ) && turret.Resupply() )) )
			{
				Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
				GameObject.Destroy();
				return;
			}
			foreach ( var person in Aid.People( Scene ) )
				if ( person != Thrower && touch.Overlaps( CombatNpc.Body( person ) ) && !(Thrower.IsValid() && Aid.AreEnemies( Thrower, person )) && Empties( person ) ) return;
		}

		if ( !_nextDose ) return;
		_nextDose = Interval;
		foreach ( var person in Aid.People( Scene ).ToArray() )
		{
			if ( !IsBeside( person ) ) continue;
			var given = Heals ? Aid.Heal( person, Dose ) ? 1 : 0 : Aid.GiveMagazines( person, (int)Left );
			if ( given == 0 ) continue;
			Aid.PlaySound( Heals ? "HealthKit.TouchIncrement" : "BaseCombatCharacter.AmmoPickupIncrement", WorldPosition );
			Left -= given;
			if ( Left > 0 ) continue;
			Finish();
			return;
		}
	}

	bool IsBeside( GameObject person )
	{
		var body = CombatNpc.Body( person );
		var center = GameObject.GetBounds().Center;
		return body.ClosestPoint( center ).Distance( center ) <= Range && !Scene.Trace.Ray( center, body.Center ).IgnoreGameObjectHierarchy( GameObject )
			.IgnoreGameObjectHierarchy( person ).WithoutTags( "trigger", "player", "npc", "ragdoll", Tag, "playerclip" ).Run().Hit;
	}

	/// <summary>Whether the box has anything for someone.</summary>
	bool Helps( GameObject person ) => Heals ? Aid.IsHurt( person ) : Aid.NeedsRounds( person, person != Thrower );

	/// <summary>Gives someone all that's left. The one who threw it gets no more than from using it in hand.</summary>
	bool Empties( GameObject person )
	{
		var own = person == Thrower;
		if ( Heals ? !Aid.Heal( person, own ? Math.Min( Left, Aid.Kit ) : Left ) : !Aid.GiveBox( person, (int)Left, !own ) ) return false;
		Aid.PlaySound( Heals ? "HealthKit.Touch" : "BaseCombatCharacter.AmmoPickup", WorldPosition );
		if ( person.GetComponent<Soldier>() is { } soldier && !own ) soldier.Thank();
		if ( person.GetComponent<PlayerController>() is { } player ) Hint.Tell( player, Heals ? "You took a medical box." : "You took an ammunition box." );
		Finish();
		return true;
	}

	void Finish()
	{
		if ( Source is Sources.Thrown or Sources.Item )
		{
			GameObject.Destroy();
			return;
		}
		Empty = true;
		_returns = ReturnTime;
	}

	/// <summary>The item a box goes back to when the one who threw it doesn't need it.</summary>
	Supplies Origin( GameObject person ) => person != Thrower ? null : person.GetComponent<BaseInventoryComponent>()?.Items.OfType<Supplies>()
		.FirstOrDefault( item => item.Drops && item.Heals == Heals && item.Inventory.GetAmmo( item.PrimaryAmmoType ) < Supplies.Most );

	/// <summary>A prop's "Live" setting while it's on. The use key only asks the first thing on an object, so the box answers for that too.</summary>
	IPressable Live => GetComponent<LiveWeapon>() is { Live: true } live ? live : null;

	// A prop that's of no use now is still one to carry about.
	bool IPressable.CanPress( IPressable.Event e ) => Live is { } live ? live.CanPress( e ) : !Empty && e.Source?.GetComponentInParent<PlayerController>() is { } player
		&& (Source != Sources.Prop || Helps( player.GameObject ));

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		if ( Live is { } live ) return live.GetTooltip( e );
		if ( Empty || e.Source?.GetComponentInParent<PlayerController>()?.GameObject is not { } person ) return null;
		var what = Helps( person ) ? Heals ? "Heal yourself" : "Take ammunition" : Origin( person ) is not null ? "Take it back" : Heals ? "You aren't hurt" : "You need no ammunition";
		return new IPressable.Tooltip( Heals ? "Medical Box" : "Ammunition Box", Heals ? "medical_services" : "inventory_2", what );
	}

	bool IPressable.Press( IPressable.Event e )
	{
		if ( Live is { } live ) return live.Press( e );
		Take( e.Source.GameObject );
		return true;
	}

	[Rpc.Host]
	void Take( GameObject source )
	{
		var player = source?.Root.GetComponent<PlayerController>();
		if ( Empty || !player.IsValid() || (Rpc.Caller is not null && player.Network.Owner != Rpc.Caller) ) return;
		var eye = player.EyeTransform.Position;
		if ( eye.Distance( GameObject.GetBounds().ClosestPoint( eye ) ) > player.ReachLength ) return;
		if ( Empties( player.GameObject ) ) return;
		if ( Origin( player.GameObject ) is { } item )
		{
			item.Inventory.SetAmmo( item.PrimaryAmmoType, item.Inventory.GetAmmo( item.PrimaryAmmoType ) + 1 );
			Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
			GameObject.Destroy();
		}
		else Aid.Refuse( player, Heals ? "You aren't hurt." : Aid.FullMessage( player.GameObject ) );
	}
}

/// <summary>Makes boxes of the models of them that players spawn, which have the tag that marks what a player may remove.</summary>
public sealed class SupplyProps : GameObjectSystem<SupplyProps>
{
	TimeUntil _nextLook;

	// Goes just before LiveWeapons, so that a prop's box comes before its "Live" setting.
	public SupplyProps( Scene scene ) : base( scene ) => Listen( Stage.StartFixedUpdate, -1, Look, nameof( SupplyProps ) );

	void Look()
	{
		if ( !_nextLook || !Networking.IsHost || Sandbox.Mounting.Directory.Get( "mcv" ) is not { IsMounted: true } ) return;
		_nextLook = 0.25f;
		foreach ( var prop in Scene.GetAll<Prop>().ToArray() )
		{
			if ( !prop.Tags.Has( "removable" ) || SupplyBox.HealsAs( prop.Model ) is not { } heals || prop.GetComponent<SupplyBox>( true ).IsValid() ) continue;
			var box = SupplyBox.Place( prop.GameObject, heals, SupplyBox.Sources.Prop );
			if ( prop.Network.Active ) prop.Network.Refresh( box );
		}
	}
}
