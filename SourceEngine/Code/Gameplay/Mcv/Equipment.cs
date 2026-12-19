using System;

namespace Source1.Mcv;

/// <summary>Something used rather than fired: the host acts when the viewmodel's clip reaches the moment that matters.</summary>
public abstract class Tool : Weapon
{
	readonly WorldDress _dress = new();
	TimeUntil? _actAt;
	bool _alternate;
	protected ScriptWeapon Script => Setup.Data as ScriptWeapon;

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_ = WeaponSetup.ConfigureWeapon( this );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_dress.Update( this );
	}

	public override bool HasSecondaryAmmo() => HasPrimaryAmmo();
	public override void PrimaryAttack() => Begin( false );
	public override void SecondaryAttack() => Begin( true );

	protected abstract string Activity( bool alternate );
	/// <summary>The clip's event that marks the moment. Most have none, and act part way through.</summary>
	protected virtual string MomentEvent => null;
	protected virtual float Moment => 0.6f;
	/// <summary>The least time from one use to the next.</summary>
	protected virtual float Cycle => 0;
	protected virtual bool CanUse( bool alternate ) => true;
	/// <summary>Runs on the host when it can't be used, to say why.</summary>
	protected virtual void Refuse( bool alternate ) { }
	/// <summary>Runs on the host. False keeps the item's ammunition.</summary>
	protected abstract bool Use( bool alternate );

	[Rpc.Host( NetFlags.OwnerOnly )]
	void Begin( bool alternate )
	{
		if ( _actAt.HasValue || IsDeploying || !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		if ( !HasPrimaryAmmo() || Setup.ViewModel is not { } model ) return;
		if ( !CanUse( alternate ) )
		{
			Refuse( alternate );
			return;
		}
		var sequences = ModelSequences.Of( model );
		var clip = sequences.Get( WeaponViewModel.Clip( sequences, Activity( alternate ) ) );
		var duration = clip is null ? 1 : WeaponClips.Duration( model, clip.Name );
		var moment = MomentEvent is null ? null : clip?.Events.FirstOrDefault( e => e.Name == MomentEvent );
		_alternate = alternate;
		_actAt = duration * (moment?.Cycle ?? Moment);
		Present( clip?.Name, Math.Max( duration, Cycle ) );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Present( string clip, float duration )
	{
		SetNextFire( duration );
		if ( clip is not null && WeaponModel is ViewModel view ) view.OnThrow( clip );
		PostWeaponEvent( WeaponEvents.Attack );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( !Networking.IsHost || _actAt is not { } moment || moment > 0 ) return;
		_actAt = null;
		if ( !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this || !Use( _alternate ) ) return;
		TakePrimaryAmmo( 1 );
		if ( !HasPrimaryAmmo() ) OnSpent();
	}

	/// <summary>Runs on the host when the last one is used.</summary>
	protected virtual void OnSpent()
	{
		var inventory = Inventory;
		inventory.Remove( this );
		inventory.SwitchToBest();
	}

	/// <summary>The motion of using it, for a soldier who does.</summary>
	internal void Show() => Present( null, 0 );

	protected override void OnHolstered()
	{
		_actAt = null;
		base.OnHolstered();
	}
}

/// <summary>Lays a mine at the feet, for whoever steps on it.</summary>
public sealed class MineLayer : Tool
{
	protected override string Activity( bool alternate ) => "ACT_VM_PLACEMINE";
	protected override string MomentEvent => "AE_WPN_PLACEMINE";
	protected override bool CanUse( bool alternate ) => !alternate && Spot().Hit;

	SceneTraceResult Spot()
	{
		var aim = Owner.EyeTransform.ForwardRay;
		var ahead = Scene.Trace.Ray( aim, 72 ).IgnoreGameObjectHierarchy( Owner.GameObject ).WithoutTags( "trigger", "projectile" ).Run();
		var start = ahead.EndPosition - aim.Forward * 4;
		var ground = Scene.Trace.Ray( start, start + Vector3.Down * 80 ).IgnoreGameObjectHierarchy( Owner.GameObject ).WithoutTags( "trigger", "projectile", "player", "npc" ).Run();
		return ground.Normal.z < 0.7f ? default : ground;
	}

	protected override bool Use( bool alternate )
	{
		if ( Spot() is not { Hit: true } spot || Script is not { } script ) return false;
		var mine = Projectile.Spawn<Mine>( Owner.GameObject, MountContent.OfWeapon( this ), spot.EndPosition, Vector3.Zero, script.ExplosionDamage, script.ExplosionRadius,
			script.WorldModel, null, this, Rotation.LookAt( spot.Normal ) * Rotation.FromPitch( 90 ) );
		mine.Choice = script.Parts.GetValueOrDefault( "mine" );
		return true;
	}
}

[Hide]
public sealed class Mine : Projectile
{
	const float Trigger = 24;
	const float ArmTime = 2;
	/// <summary>Which of the two mines on the model it is.</summary>
	[Sync( SyncFlags.FromHost )] public int Choice { get; set; }
	Model _dressed;

	protected override void OnStart()
	{
		base.OnStart();
		if ( !Application.IsDedicatedServer && Sounds.Sound( "Mine.PutMine", MountName ) is { } sound ) Sound.Play( sound, WorldPosition );
	}

	protected override Vector3 VisualLaunchOrigin() => WorldPosition;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model || model == _dressed ) return;
		_dressed = model;
		if ( model.Parts.Get( "mine" ) is not null ) Renderer.SetBodyGroup( "mine", Choice );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || Age < ArmTime ) return;
		foreach ( var found in Scene.FindInPhysics( new Sphere( WorldPosition + Vector3.Up * 8, Trigger ) ) )
		{
			if ( found.GetComponentInParent<IDamageable>() is not Component victim || !Npcs.IsCharacter( victim.GameObject ) ) continue;
			WorldPosition += Vector3.Up * 8;
			Explode( particle: Blasts.Particle( Scene, MountName, "handgrenade", WorldPosition ), sound: "BaseGrenade.Explode" );
			return;
		}
	}
}

/// <summary>Drawing it puts it on, and it stays on until it is drawn again.</summary>
public sealed class GasMask : Weapon
{
	[Property, Sync( SyncFlags.FromHost )] public bool Worn { get; set; }

	internal static bool Wears( GameObject player ) =>
		player.GetComponent<BaseInventoryComponent>()?.Items.Any( item => item is GasMask { Worn: true } ) == true;

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_ = WeaponSetup.ConfigureWeapon( this );
		if ( Networking.IsHost ) Worn = !Worn;
	}

	public override bool CanPrimaryAttack() => false;
	public override bool CanSecondaryAttack() => false;
}
