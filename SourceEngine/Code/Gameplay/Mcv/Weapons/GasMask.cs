namespace Source1.Mcv;

/// <summary>
/// A gas mask. Drawing it puts it on, and attack1 takes it off or puts it on again. It stays on when the player puts it away, and comes off
/// when they drop it. Its viewmodel has two clips, one for putting the mask on and one for taking it off.
/// </summary>
public sealed class GasMask : Weapon
{
	/// <summary>
	/// The share of its clip after which the mask closes over the eyes, and the share of the other clip after which it leaves them.
	/// </summary>
	const float Closes = 0.7f, Opens = 0.2f;
	/// <summary>
	/// The middle of the mask in its model, whose origin is at a soldier's feet, so that the mask is where their head would be.
	/// </summary>
	static readonly Vector3 Middle = new( 1.4f, 0, 66.4f );
	/// <summary>Where the middle of the mask is held in the hand.</summary>
	static readonly Vector3 InHand = new( 3, 0, 0 );
	/// <summary>Whether the mask is on its owner's head.</summary>
	[Property, Sync( SyncFlags.FromHost )] public bool Worn { get; set; }
	/// <summary>On the host: whether the mask is being put on or taken off, and when it's done. Null for neither.</summary>
	(bool On, TimeUntil At)? _turning;
	/// <summary>Whether the mask was on already when the player drew it. Then there is nothing in their hands to show.</summary>
	bool _drawnOn;
	/// <summary>The path of the model that shows the mask on a head.</summary>
	internal string WornModel => Setup.Data?.WorldModel;

	/// <summary>Whether someone has a gas mask on.</summary>
	internal static bool Wears( GameObject player ) => WornBy( player ) is not null;

	/// <summary>The gas mask that someone has on, or null.</summary>
	internal static GasMask WornBy( GameObject player ) =>
		player.GetComponent<BaseInventoryComponent>()?.Items.OfType<GasMask>().FirstOrDefault( mask => mask.Worn );

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_drawnOn = Worn;
		Ready();
	}

	/// <summary>Begins to put the mask on once the weapon has been set up, as only then its clips are known.</summary>
	async void Ready()
	{
		await WeaponSetup.ConfigureWeapon( this );
		if ( !this.IsValid() || !HasOwner || Holder is IFighter || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		if ( !Owner.IsProxy ) Explain( true );
		if ( Networking.IsHost && !Worn ) _turning = (true, ClipLength( true ) * Closes);
	}

	protected override void OnHolstered()
	{
		// A player who puts the mask away while it goes on or comes off still ends up with it on or off.
		if ( _turning is { } turn ) Wear( turn.On );
		base.OnHolstered();
	}

	/// <summary>On the host: puts the mask on its owner's head or takes it off.</summary>
	void Wear( bool on )
	{
		_turning = null;
		// A head has room for one mask, so any other mask comes off.
		if ( on && Inventory.IsValid() )
			foreach ( var other in Inventory.Items.OfType<GasMask>() ) other.Worn = false;
		Worn = on;
	}

	protected override bool OnDrop()
	{
		if ( !base.OnDrop() ) return false;
		// The mask is a head's height above the origin of its model. This lowers it by that, so that it drops from where any other weapon
		// does.
		WorldPosition -= WorldRotation * Middle;
		return true;
	}

	internal override IEnumerable<(string Name, bool Loop)> AdditionalViewSequences =>
		WeaponViewModel.Clip( this, ActivityFor( false ) ) is { } clip ? [(clip, false)] : [];

	/// <summary>The activity of the clip for putting the mask on or taking it off.</summary>
	static string ActivityFor( bool on ) => on ? "ACT_VM_DRAW" : "ACT_VM_HOLSTER";

	/// <summary>Seconds that it takes to put the mask on or take it off.</summary>
	float ClipLength( bool on ) =>
		WeaponViewModel.Clip( this, ActivityFor( on ) ) is { } clip ? WeaponClips.Duration( Setup.ViewModel, clip ) : 1;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( Networking.IsHost && _turning is { } turn && turn.At <= 0 ) Wear( turn.On );
		if ( Networking.IsHost && Worn && !IsHeld && !GetComponentInParent<BaseInventoryComponent>( true ).IsValid() ) Worn = false;
		if ( _drawnOn && WeaponModel is ViewModel { Renderer.SceneModel: { RenderingEnabled: true } hands } )
			hands.RenderingEnabled = false;
		// A mask that is on the head isn't in the hand as well.
		if ( !WorldModel.IsValid() ) return;
		if ( WorldModel.Enabled == Worn ) WorldModel.Enabled = !Worn;
		if ( WorldModel.GetComponentInChildren<SkinnedModelRenderer>( true ) is { } renderer )
			renderer.LocalPosition = InHand - Middle;
	}

	public override bool CanPrimaryAttack() => HasOwner && !IsDeploying && NextPrimaryFire <= 0;
	public override bool CanSecondaryAttack() => false;

	public override void PrimaryAttack() => Turn();

	/// <summary>On the host: begins to take the mask off if it's on, or to put it on if it's off.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void Turn()
	{
		if ( _turning.HasValue || IsDeploying || !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		var length = ClipLength( !Worn );
		_turning = (!Worn, length * (Worn ? Opens : Closes));
		Present( !Worn, length );
	}

	/// <summary>Plays the mask going on or coming off, on every machine.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Present( bool on, float length )
	{
		SetNextFire( length );
		if ( _drawnOn && WeaponModel is ViewModel { Renderer.SceneModel: { } arms } ) arms.RenderingEnabled = true;
		_drawnOn = false;
		if ( WeaponModel is ViewModel view && WeaponViewModel.Clip( this, ActivityFor( on ) ) is { } clip ) view.OnThrow( clip );
		if ( HasOwner && !Owner.IsProxy ) Explain( on );
	}

	/// <summary>Tells the player what attack1 does with the mask.</summary>
	void Explain( bool worn )
	{
		var does = worn ? "take the gas mask off" : "put the gas mask on";
		WeaponCards.Explain( this, $"Press {WeaponKeys.KeyName( "attack1" )} to {does}" );
	}
}
