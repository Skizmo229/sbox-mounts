using System;

namespace Source1.Mcv;

/// <summary>
/// A medical or ammunition box in the world. Each second it gives a little to everyone beside it. It gives all it has left to anyone who
/// presses use on it, and to a friend of whoever threw it who touches it.
/// </summary>
[Hide]
public sealed class SupplyBox : Component, Component.IPressable
{
	/// <summary>Where a box comes from, which says how it can be used and when it goes.</summary>
	public enum Sources
	{
		/// <summary>Thrown by someone. It's gone once it's used up or a minute has passed.</summary>
		Thrown,
		/// <summary>Spawned as a thing to pick up. It's gone once it's used up, however long that takes.</summary>
		Item,
		/// <summary>Placed by a map as a thing to use. It comes back some time after it's used up.</summary>
		Placed,
		/// <summary>The model of a box, spawned by a player or part of a map's scenery. It only answers use, and fills up again.</summary>
		Prop
	}

	/// <summary>Whether it is a medical box. If not, it's a box of ammunition.</summary>
	[Property, Sync( SyncFlags.FromHost )] public bool Heals { get; set; }
	/// <summary>Where the box comes from.</summary>
	[Property, Sync( SyncFlags.FromHost )] public Sources Source { get; set; }
	/// <summary>Who threw the box, or null.</summary>
	[Sync( SyncFlags.FromHost )] public GameObject Thrower { get; private set; }
	/// <summary>
	/// What is left in the box: rounds, or the health that a medical box gives to someone who takes all of it. A dose for someone beside a
	/// medical box takes only 1 from this, as it does in the game.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public float Left { get; private set; }
	/// <summary>Whether the box is used up and will be back later.</summary>
	[Sync( SyncFlags.FromHost )] public bool Empty { get; private set; }

	/// <summary>What a full medical box and a full box of ammunition have in them.</summary>
	const float Doses = 75, Rounds = 100;
	/// <summary>The health that each dose gives to someone beside the box, and how close they have to be, in units.</summary>
	const float Dose = 5, Range = 64;
	/// <summary>Seconds between two doses, until a thrown box is gone, and until an empty box is back.</summary>
	const float Interval = 1, Lifetime = 60, ReturnTime = 30;
	/// <summary>How close to the box someone touches it, to the sides and above, in units.</summary>
	static readonly Vector3 Touch = new( 24, 24, 12 );
	/// <summary>The tag of all boxes. A box looks past it for the people beside it, so that boxes in a pile don't hide them.</summary>
	const string Tag = "supply_box";
	/// <summary>When the next dose is given, and when an empty box is back.</summary>
	TimeUntil _nextDose, _returns;
	TimeSince _age;
	/// <summary>Whether the box isn't drawn, because it's a map's and empty.</summary>
	bool _hidden;

	/// <summary>On the host: throws a box. If the thrower has too many of the kind lying about, the oldest ones go.</summary>
	internal static void Throw( GameObject thrower, string mount, string model, bool heals, Vector3 position, Vector3 velocity )
	{
		if ( model is null ) return;
		var others = thrower.Scene.GetAllComponents<SupplyBox>()
			.Where( other => other.Source == Sources.Thrown && other.Thrower == thrower && other.Heals == heals );
		foreach ( var old in others.OrderByDescending( other => (float)other._age ).SkipLast( Supplies.Most - 1 ).ToArray() )
			old.GameObject.Destroy();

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

	/// <summary>A box in the spawn menu, to pick up.</summary>
	/// <param name="mount">The name of the mount.</param>
	/// <param name="name">The name of the prefab.</param>
	/// <param name="title">What the menu calls it.</param>
	/// <param name="model">The path of its model.</param>
	/// <param name="heals">Whether it's a medical box.</param>
	internal static EntityDefinition Item( string mount, string name, string title, string model, bool heals ) =>
		new( mount, EntityKind.Pickup, name, title, model, null )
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
				(heals ? MenuPicture.MedicalKit : MenuPicture.Thing).Set( p.Root );
			}
		};

	/// <summary>Turns an object that has the model of a box into a box.</summary>
	internal static SupplyBox Place( GameObject go, bool heals, Sources source = Sources.Placed )
	{
		var box = go.AddComponent<SupplyBox>();
		box.Heals = heals;
		box.Source = source;
		return box;
	}

	/// <summary>Whether a model is a medical box (true) or a box of ammunition (false), or null for any other model.</summary>
	internal static bool? HealsAs( Model model )
	{
		if ( MountContent.Of( model ) != "mcv" ) return null;
		return System.IO.Path.GetFileName( model.Name ).Split( '.' )[0].ToLowerInvariant() switch
		{
			"w_medicbox" or "w_vcmedicbox" => true,
			"w_box" or "w_vcammobox" => false,
			_ => null
		};
	}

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
		if ( Source == Sources.Thrown && _age > Lifetime )
		{
			GameObject.Destroy();
			return;
		}
		if ( Source is Sources.Thrown or Sources.Item && GivesToTouching() ) return;

		if ( !_nextDose ) return;
		_nextDose = Interval;
		HelpNearby();
	}

	/// <summary>Gives the box to a gun or to a person that touches it. True if one took it.</summary>
	bool GivesToTouching()
	{
		var bounds = GameObject.GetBounds();
		var touch = new BBox( bounds.Mins - Touch.WithZ( 0 ), bounds.Maxs + Touch );
		// A box of ammunition that is set down against a mounted gun goes into it. One against a vehicle goes into the vehicle's guns.
		if ( !Heals && Scene.GetAll<ITakesAmmunition>().Any( gun =>
			gun is Component { GameObject: { } mounted } && touch.Overlaps( mounted.GetBounds() ) && gun.Resupply() ) )
		{
			Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
			GameObject.Destroy();
			return true;
		}
		foreach ( var person in Aid.People( Scene ) )
		{
			if ( person == Thrower || !touch.Overlaps( CombatNpc.Body( person ) ) ) continue;
			if ( Thrower.IsValid() && Aid.AreEnemies( Thrower, person ) ) continue;
			if ( Empties( person ) ) return true;
		}
		return false;
	}

	/// <summary>Gives a dose of health, or a magazine for each gun, to everyone beside the box, until the box is empty.</summary>
	void HelpNearby()
	{
		foreach ( var person in Aid.People( Scene ).ToArray() )
		{
			if ( !IsBeside( person ) ) continue;
			int given;
			if ( Heals ) given = Aid.Heal( person, Dose ) ? 1 : 0;
			else given = Aid.GiveMagazines( person, (int)Left );
			if ( given == 0 ) continue;
			Aid.PlaySound( Heals ? "HealthKit.TouchIncrement" : "BaseCombatCharacter.AmmoPickupIncrement", WorldPosition );
			Left -= given;
			if ( Left > 0 ) continue;
			Finish();
			return;
		}
	}

	/// <summary>Whether someone is close to the box, with nothing in between.</summary>
	bool IsBeside( GameObject person )
	{
		var body = CombatNpc.Body( person );
		var center = GameObject.GetBounds().Center;
		if ( body.ClosestPoint( center ).Distance( center ) > Range ) return false;
		return !Scene.Trace.Ray( center, body.Center ).IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( person )
			.WithoutTags( "trigger", "player", "npc", "ragdoll", Tag, "playerclip" ).Run().Hit;
	}

	/// <summary>Whether the box has anything that someone needs.</summary>
	bool Helps( GameObject person ) => Heals ? Aid.IsHurt( person ) : Aid.NeedsRounds( person, person != Thrower );

	/// <summary>
	/// Gives someone all that is left in the box. Whoever threw it gets no more than from using it in their hands. False if they need
	/// nothing.
	/// </summary>
	bool Empties( GameObject person )
	{
		var own = person == Thrower;
		var isUsed = Heals
			? Aid.Heal( person, own ? Math.Min( Left, Aid.Kit ) : Left )
			: Aid.GiveBox( person, (int)Left, !own );
		if ( !isUsed ) return false;
		Aid.PlaySound( Heals ? "HealthKit.Touch" : "BaseCombatCharacter.AmmoPickup", WorldPosition );
		if ( person.GetComponent<IFighter>() is { } soldier && !own ) soldier.Thank();
		if ( person.GetComponent<PlayerController>() is { } player )
			Hint.Tell( player, Heals ? "You took a medical box." : "You took an ammunition box." );
		Finish();
		return true;
	}

	/// <summary>Ends a box that is used up. Boxes of a map and models of boxes are back after a while.</summary>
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

	/// <summary>
	/// The item that a box goes back to when the player who threw it presses use and doesn't need it. Null if they didn't throw it or have
	/// all they can carry.
	/// </summary>
	Supplies Origin( GameObject person )
	{
		if ( person != Thrower ) return null;
		return person.GetComponent<BaseInventoryComponent>()?.Items.OfType<Supplies>().FirstOrDefault( item =>
			item.Drops && item.Heals == Heals && item.Inventory.GetAmmo( item.PrimaryAmmoType ) < Supplies.Most );
	}

	/// <summary>
	/// The prop's <see cref="LiveWeapon"/>, while that setting is on. The use key only asks the first component on an object that answers
	/// it, so the box answers for the setting too.
	/// </summary>
	IPressable Live => GetComponent<LiveWeapon>() is { Live: true } live ? live : null;

	// A box that the player has no use for is still a prop that they can carry about, so then this says no.
	bool IPressable.CanPress( IPressable.Event e )
	{
		if ( Live is { } live ) return live.CanPress( e );
		if ( Empty || e.Source?.GetComponentInParent<PlayerController>() is not { } player ) return false;
		return Source != Sources.Prop || Helps( player.GameObject );
	}

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		if ( Live is { } live ) return live.GetTooltip( e );
		if ( Empty || e.Source?.GetComponentInParent<PlayerController>()?.GameObject is not { } person ) return null;
		string what;
		if ( Helps( person ) ) what = Heals ? "Heal yourself" : "Take ammunition";
		else if ( Origin( person ) is not null ) what = "Take it back";
		else what = Heals ? "You aren't hurt" : "You need no ammunition";
		return new IPressable.Tooltip( Heals ? "Medical Box" : "Ammunition Box", Heals ? "medical_services" : "inventory_2", what );
	}

	bool IPressable.Press( IPressable.Event e )
	{
		if ( Live is { } live ) return live.Press( e );
		Take( e.Source.GameObject );
		return true;
	}

	/// <summary>On the host: gives the box to a player who pressed use on it, or back to the item it was thrown from.</summary>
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

/// <summary>
/// Turns the models of boxes that players spawn into boxes. It finds them by the "removable" tag, which marks what a player may remove.
/// </summary>
public sealed class SupplyProps : GameObjectSystem<SupplyProps>
{
	TimeUntil _nextLook;

	// This runs just before LiveWeapons, so that the box comes before the "Live" setting on a prop. See SupplyBox.Live.
	public SupplyProps( Scene scene ) : base( scene ) => Listen( Stage.StartFixedUpdate, -1, Look, nameof( SupplyProps ) );

	void Look()
	{
		if ( !_nextLook || !Networking.IsHost || Sandbox.Mounting.Directory.Get( "mcv" ) is not { IsMounted: true } ) return;
		_nextLook = 0.25f;
		foreach ( var prop in Scene.GetAll<Prop>().ToArray() )
		{
			if ( !prop.Tags.Has( "removable" ) || SupplyBox.HealsAs( prop.Model ) is not { } heals ) continue;
			if ( prop.GetComponent<SupplyBox>( true ).IsValid() ) continue;
			var box = SupplyBox.Place( prop.GameObject, heals, SupplyBox.Sources.Prop );
			if ( prop.Network.Active ) prop.Network.Refresh( box );
		}
	}
}
