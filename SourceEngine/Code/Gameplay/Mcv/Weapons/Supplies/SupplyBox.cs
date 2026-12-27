using System;

namespace Source1.Mcv;

/// <summary>
/// A medical or ammunition box in the world. It gives a small dose to everyone nearby once a second, and all that is left to whoever
/// presses use on it. A box that was thrown or spawned also goes to anyone who touches it, except for its thrower and
/// their enemies.
/// </summary>
[Hide]
public sealed partial class SupplyBox : Component
{
	/// <summary>Where a box comes from, which decides how it can be used and when it goes away.</summary>
	public enum Sources
	{
		/// <summary>Thrown by someone. Gone when it's used up or after a minute.</summary>
		Thrown,
		/// <summary>Spawned as a pickup. Gone when it's used up.</summary>
		Item,
		/// <summary>Placed by a map. Comes back some time after it was used up.</summary>
		Placed,
		/// <summary>A prop with a box's model, from a player or a map. Only answers the use key. Refills some time later.</summary>
		Prop
	}

	const float MedicalCapacity = 75;
	const float AmmunitionCapacity = 100;
	const float HealthPerDose = 5;
	const float DoseInterval = 1;
	const float HelpRange = 64;
	const float ThrownLifetime = 60;
	const float RefillTime = 30;
	/// <summary>How near to the box counts as touching it, to the sides and above.</summary>
	static readonly Vector3 TouchMargin = new( 24, 24, 12 );
	/// <summary>Boxes look past each other for the people nearby, so that a pile doesn't get in its own way.</summary>
	const string BoxTag = "supply_box";

	/// <summary>Whether it's a medical box rather than ammunition.</summary>
	[Property, Sync( SyncFlags.FromHost )] public bool Heals { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public Sources Source { get; set; }
	/// <summary>Null for a box that nobody threw.</summary>
	[Sync( SyncFlags.FromHost )] public GameObject Thrower { get; private set; }
	/// <summary>Rounds, or the health in a whole medical box. As in the game, a dose of health only takes 1 from this.</summary>
	[Sync( SyncFlags.FromHost )] public float Remaining { get; private set; }
	/// <summary>Whether the box is used up and waits to be refilled.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsEmpty { get; private set; }

	TimeUntil _nextDose;
	TimeUntil _nextRefill;
	TimeSince _age;
	bool _isHidden;

	/// <summary>Throws a box. If the thrower has too many of this kind lying about, the oldest ones go. Called on the host.</summary>
	internal static void Throw( GameObject thrower, string mount, string model, bool heals, Vector3 position, Vector3 velocity )
	{
		if ( model is null ) return;
		var others = thrower.Scene.GetAllComponents<SupplyBox>()
			.Where( other => other.Source == Sources.Thrown && other.Thrower == thrower && other.Heals == heals );
		foreach ( var old in others.OrderByDescending( other => (float)other._age ).SkipLast( SupplyItem.MaxUses - 1 ).ToArray() )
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

	internal static EntityDefinition CreateDefinition( string mount, string name, string title, string model, bool heals ) =>
		new( mount, EntityKind.Pickup, name, title, model, null )
		{
			Build = p =>
			{
				p.Root.Tags.Add( "prop", "removable" );
				p.Root.NetworkMode = NetworkMode.Object;
				p.Root.Network.SetOrphanedMode( NetworkOrphaned.ClearOwner );
				AddTo( p.Root, heals, Sources.Item );
				var collider = p.Root.AddComponent<ModelCollider>();
				p.Root.AddComponent<Rigidbody>().EnableImpactDamage = false;
				p.AddModel( new GameObject( p.Root, true, "Visual" ) );
				p.Model.Collider = collider;
				(heals ? ThumbnailView.MedicalKit : ThumbnailView.Item).AddTo( p.Root );
			}
		};

	/// <summary>Makes a box of an object that already has the model of one.</summary>
	internal static SupplyBox AddTo( GameObject go, bool heals, Sources source = Sources.Placed )
	{
		var box = go.AddComponent<SupplyBox>();
		box.Heals = heals;
		box.Source = source;
		return box;
	}

	/// <summary>True for the model of a medical box, false for one of ammunition, null for any other.</summary>
	internal static bool? IdentifyModel( Model model )
	{
		if ( MountContent.Of( model ) != McvMount.Ident ) return null;
		return System.IO.Path.GetFileName( model.Name ).Split( '.' )[0].ToLowerInvariant() switch
		{
			"w_medicbox" or "w_vcmedicbox" => true,
			"w_box" or "w_vcammobox" => false,
			_ => null
		};
	}

	protected override void OnStart()
	{
		Tags.Add( BoxTag );
		if ( Networking.IsHost ) Remaining = Heals ? MedicalCapacity : AmmunitionCapacity;
		_age = 0;
		_nextDose = DoseInterval;
	}

	protected override void OnUpdate()
	{
		var hide = IsEmpty && Source == Sources.Placed;
		if ( hide == _isHidden ) return;
		_isHidden = hide;
		foreach ( var renderer in GetComponentsInChildren<ModelRenderer>( true ) ) renderer.Enabled = !hide;
		foreach ( var collider in GetComponentsInChildren<Collider>( true ) ) collider.Enabled = !hide;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( IsEmpty )
		{
			if ( !_nextRefill ) return;
			IsEmpty = false;
			Remaining = Heals ? MedicalCapacity : AmmunitionCapacity;
		}
		if ( Source == Sources.Prop ) return;
		if ( Source == Sources.Thrown && _age > ThrownLifetime )
		{
			GameObject.Destroy();
			return;
		}
		if ( Source is Sources.Thrown or Sources.Item && TryGiveToTouching() ) return;

		if ( !_nextDose ) return;
		_nextDose = DoseInterval;
		GiveDoses();
	}

	/// <summary>Gives the box to a gun or a person that touches it.</summary>
	bool TryGiveToTouching()
	{
		var bounds = GameObject.GetBounds();
		var touch = new BBox( bounds.Mins - TouchMargin.WithZ( 0 ), bounds.Maxs + TouchMargin );
		// Ammunition that is set down against a gun on a tripod or a vehicle refills its guns.
		if ( !Heals && Scene.GetAll<ITakesAmmunition>().Any( gun =>
			gun is Component { GameObject: { } mounted } && touch.Overlaps( mounted.GetBounds() ) && gun.Resupply() ) )
		{
			SupplyRules.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
			GameObject.Destroy();
			return true;
		}
		foreach ( var person in SupplyRules.FindPeople( Scene ) )
		{
			if ( person == Thrower || !touch.Overlaps( CombatNpc.Body( person ) ) ) continue;
			if ( Thrower.IsValid() && SupplyRules.AreEnemies( Thrower, person ) ) continue;
			if ( TryGiveAll( person ) ) return true;
		}
		return false;
	}

	/// <summary>Gives everyone nearby a dose of health, or a magazine for each of their guns, until the box is empty.</summary>
	void GiveDoses()
	{
		foreach ( var person in SupplyRules.FindPeople( Scene ).ToArray() )
		{
			if ( !IsNearby( person ) ) continue;
			int given;
			if ( Heals ) given = SupplyRules.Heal( person, HealthPerDose ) ? 1 : 0;
			else given = SupplyRules.GiveMagazines( person, (int)Remaining );
			if ( given == 0 ) continue;
			SupplyRules.PlaySound( Heals ? "HealthKit.TouchIncrement" : "BaseCombatCharacter.AmmoPickupIncrement", WorldPosition );
			Remaining -= given;
			if ( Remaining > 0 ) continue;
			Deplete();
			return;
		}
	}

	bool IsNearby( GameObject person )
	{
		var body = CombatNpc.Body( person );
		var center = GameObject.GetBounds().Center;
		if ( body.ClosestPoint( center ).Distance( center ) > HelpRange ) return false;
		return !Scene.Trace.Ray( center, body.Center ).IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( person )
			.WithoutTags( "trigger", "player", "npc", "ragdoll", BoxTag, "playerclip" ).Run().Hit;
	}

	bool IsNeededBy( GameObject person ) => Heals ? SupplyRules.IsHurt( person ) : SupplyRules.NeedsRounds( person, person != Thrower );

	/// <summary>Gives someone all that is left, but the thrower no more than from the hand. False if they need nothing.</summary>
	bool TryGiveAll( GameObject person )
	{
		var isThrower = person == Thrower;
		var isUsed = Heals
			? SupplyRules.Heal( person, isThrower ? Math.Min( Remaining, SupplyRules.KitHealth ) : Remaining )
			: SupplyRules.GiveBox( person, (int)Remaining, !isThrower );
		if ( !isUsed ) return false;
		SupplyRules.PlaySound( Heals ? "HealthKit.Touch" : "BaseCombatCharacter.AmmoPickup", WorldPosition );
		if ( person.GetComponent<ISoldier>() is { } soldier && !isThrower ) soldier.SayThanks();
		if ( person.GetComponent<PlayerController>() is { } player )
			Hint.ShowTo( player, Heals ? "You took a medical box." : "You took an ammunition box." );
		Deplete();
		return true;
	}

	void Deplete()
	{
		if ( Source is Sources.Thrown or Sources.Item )
		{
			GameObject.Destroy();
			return;
		}
		IsEmpty = true;
		_nextRefill = RefillTime;
	}
}
