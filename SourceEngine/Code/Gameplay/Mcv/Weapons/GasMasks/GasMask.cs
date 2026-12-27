namespace Source1.Mcv;

/// <summary>
/// A gas mask. Drawing it puts it on, and attack1 takes it off or puts it back on. It stays on when the player puts the item away, and
/// comes off when they drop it.
/// </summary>
public sealed class GasMask : Weapon
{
	/// <summary>The fraction of the animation after which the mask is on.</summary>
	const float PutOnFraction = 0.7f;
	/// <summary>The fraction of the other animation after which the mask is off.</summary>
	const float TakeOffFraction = 0.2f;
	/// <summary>The mask's middle in its model. It is at the height of a soldier's head, with the origin at their feet.</summary>
	static readonly Vector3 ModelCenter = new( 1.4f, 0, 66.4f );
	/// <summary>The middle of the mask, relative to the hand.</summary>
	static readonly Vector3 HandOffset = new( 3, 0, 0 );

	/// <summary>Whether the mask is on its owner's head.</summary>
	[Property, Sync( SyncFlags.FromHost )] public bool IsWorn { get; set; }

	readonly record struct MaskChange( bool PutsOn, TimeUntil Completes );

	/// <summary>Host only. The mask is being put on or taken off. Null while it stays as it is.</summary>
	MaskChange? _pendingChange;
	/// <summary>If the mask is already on when the player draws it, there is nothing to show in their hands.</summary>
	bool _wasWornWhenDrawn;

	internal string WornModelPath => Setup.Data?.WorldModel;
	bool IsInHand => HasOwner && Inventory.IsValid() && Inventory.ActiveItem == this;

	internal static bool IsWearing( GameObject player ) => WornBy( player ) is not null;

	/// <summary>The mask that someone has on, or null.</summary>
	internal static GasMask WornBy( GameObject player ) =>
		player.GetComponent<BaseInventoryComponent>()?.Items.OfType<GasMask>().FirstOrDefault( mask => mask.IsWorn );

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_wasWornWhenDrawn = IsWorn;
		PutOnWhenConfigured();
	}

	/// <summary>The animations are only known once the weapon has been set up.</summary>
	async void PutOnWhenConfigured()
	{
		await WeaponSetup.ConfigureWeapon( this );
		if ( !this.IsValid() || Holder is ISoldier || !IsInHand ) return;
		if ( !Owner.IsProxy ) ExplainKey( true );
		if ( Networking.IsHost && !IsWorn ) _pendingChange = new( true, ClipDuration( true ) * PutOnFraction );
	}

	protected override void OnHolstered()
	{
		// Putting the item away in the middle of the animation still finishes the change.
		if ( _pendingChange is { } change ) SetWorn( change.PutsOn );
		base.OnHolstered();
	}

	protected override bool OnDrop()
	{
		if ( !base.OnDrop() ) return false;
		// The model's origin is a head's height below the mask. This makes the mask drop from where other weapons do.
		WorldPosition -= WorldRotation * ModelCenter;
		return true;
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( Networking.IsHost && _pendingChange is { } change && change.Completes <= 0 ) SetWorn( change.PutsOn );
		if ( Networking.IsHost && IsWorn && !IsHeld && !GetComponentInParent<BaseInventoryComponent>( true ).IsValid() ) IsWorn = false;
		if ( _wasWornWhenDrawn && WeaponModel is ViewModel { Renderer.SceneModel: { RenderingEnabled: true } hands } )
			hands.RenderingEnabled = false;
		// A mask on the head isn't also in the hand.
		if ( !WorldModel.IsValid() ) return;
		if ( WorldModel.Enabled == IsWorn ) WorldModel.Enabled = !IsWorn;
		if ( WorldModel.GetComponentInChildren<SkinnedModelRenderer>( true ) is { } renderer )
			renderer.LocalPosition = HandOffset - ModelCenter;
	}

	public override bool CanPrimaryAttack() => HasOwner && !IsDeploying && NextPrimaryFire <= 0;
	public override bool CanSecondaryAttack() => false;
	public override void PrimaryAttack() => ToggleWorn();

	[Rpc.Host( NetFlags.OwnerOnly )]
	void ToggleWorn()
	{
		if ( _pendingChange.HasValue || IsDeploying || !IsInHand ) return;
		var duration = ClipDuration( !IsWorn );
		_pendingChange = new( !IsWorn, duration * (IsWorn ? TakeOffFraction : PutOnFraction) );
		PlayToggle( !IsWorn, duration );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void PlayToggle( bool on, float duration )
	{
		SetNextFire( duration );
		if ( _wasWornWhenDrawn && WeaponModel is ViewModel { Renderer.SceneModel: { } arms } ) arms.RenderingEnabled = true;
		_wasWornWhenDrawn = false;
		if ( WeaponModel is ViewModel view && WeaponViewModel.FindClip( this, ActivityFor( on ) ) is { } clip ) view.OnThrow( clip );
		if ( HasOwner && !Owner.IsProxy ) ExplainKey( on );
	}

	void SetWorn( bool on )
	{
		_pendingChange = null;
		// Only one mask fits on a head.
		if ( on && Inventory.IsValid() )
			foreach ( var other in Inventory.Items.OfType<GasMask>() ) other.IsWorn = false;
		IsWorn = on;
	}

	static string ActivityFor( bool on ) => on ? "ACT_VM_DRAW" : "ACT_VM_HOLSTER";

	float ClipDuration( bool on ) =>
		WeaponViewModel.FindClip( this, ActivityFor( on ) ) is { } clip ? WeaponClips.Duration( Setup.ViewModel, clip ) : 1;

	internal override IEnumerable<(string Name, bool Loop)> AdditionalViewSequences =>
		WeaponViewModel.FindClip( this, ActivityFor( false ) ) is { } clip ? [(clip, false)] : [];

	void ExplainKey( bool worn )
	{
		var action = worn ? "take the gas mask off" : "put the gas mask on";
		WeaponCardSystem.ShowKeyHint( this, $"Press {WeaponKeys.KeyName( "attack1" )} to {action}" );
	}
}
