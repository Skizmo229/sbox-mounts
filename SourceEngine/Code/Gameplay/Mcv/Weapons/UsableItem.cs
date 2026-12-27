using System;

namespace Source1.Mcv;

/// <summary>
/// Base of the items that are used rather than fired, such as mines and medical boxes. A use starts an animation of the viewmodel, and the
/// host makes the use take effect at a certain point in it.
/// </summary>
public abstract class UsableItem : Weapon
{
	readonly WorldModelAppearance _worldAppearance = new();
	/// <summary>Host only. When the current use takes effect. Null while there is none.</summary>
	TimeUntil? _takesEffect;
	/// <summary>Host only. Whether the current use was begun with attack2.</summary>
	bool _alternate;

	protected WeaponScriptData Script => Setup.Data as WeaponScriptData;
	private protected bool IsInHand => HasOwner && Inventory.IsValid() && Inventory.ActiveItem == this;

	/// <summary>The activity (ACT_VM_...) of the use's animation.</summary>
	/// <param name="alternate">Whether the item is used with attack2, here and in the methods below.</param>
	protected abstract string SelectActivity( bool alternate );
	/// <summary>The animation event at which the use takes effect. Without it, <see cref="EffectFraction"/> decides.</summary>
	protected virtual string EffectEvent => null;
	/// <summary>The fraction of the animation after which the use takes effect.</summary>
	protected virtual float EffectFraction => 0.6f;
	/// <summary>In seconds, for a use whose animation is shorter.</summary>
	protected virtual float MinUseInterval => 0;
	/// <summary>Called on the host.</summary>
	protected virtual bool CanUse( bool alternate ) => true;
	/// <summary>Tells the holder why they can't use the item. Called on the host.</summary>
	protected virtual void ExplainRefusal( bool alternate ) { }
	/// <summary>Makes the use take effect. Called on the host. If it returns false, no ammunition is taken.</summary>
	protected abstract bool TryUse( bool alternate );

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_ = WeaponSetup.ConfigureWeapon( this );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_worldAppearance.Update( this );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( !Networking.IsHost || _takesEffect is not { } remaining || remaining > 0 ) return;
		_takesEffect = null;
		if ( !IsInHand ) return;
		if ( !TryUse( _alternate ) ) return;
		TakePrimaryAmmo( 1 );
		if ( !HasPrimaryAmmo() ) OnUsedUp();
	}

	protected override void OnHolstered()
	{
		_takesEffect = null;
		base.OnHolstered();
	}

	public override bool HasSecondaryAmmo() => HasPrimaryAmmo();
	public override void PrimaryAttack() => BeginUse( false );
	public override void SecondaryAttack() => BeginUse( true );

	[Rpc.Host( NetFlags.OwnerOnly )]
	void BeginUse( bool alternate )
	{
		if ( _takesEffect.HasValue || IsDeploying || !IsInHand ) return;
		if ( !HasPrimaryAmmo() || Setup.ViewModel is not { } model ) return;
		if ( !CanUse( alternate ) )
		{
			ExplainRefusal( alternate );
			return;
		}
		var sequences = ModelSequences.Of( model );
		var clip = sequences.Get( WeaponViewModel.FindClip( sequences, SelectActivity( alternate ) ) );
		var duration = clip is null ? 1 : WeaponClips.Duration( model, clip.Name );
		var effectEvent = EffectEvent is null ? null : clip?.Events.FirstOrDefault( e => e.Name == EffectEvent );
		_alternate = alternate;
		_takesEffect = duration * (effectEvent?.Cycle ?? EffectFraction);
		PlayUse( clip?.Name, Math.Max( duration, MinUseInterval ) );
	}

	/// <summary>Plays the animation in the holder's view and an attack on their body.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	void PlayUse( string clip, float duration )
	{
		SetNextFire( duration );
		if ( clip is not null && WeaponModel is ViewModel view ) view.OnThrow( clip );
		PostWeaponEvent( WeaponEvents.Attack );
	}

	/// <summary>Plays a use on the holder's body only, for a soldier.</summary>
	internal void PlayUseGesture() => PlayUse( null, 0 );

	/// <summary>Takes the item away when the last one has been used. Called on the host.</summary>
	protected virtual void OnUsedUp()
	{
		var inventory = Inventory;
		inventory.Remove( this );
		inventory.SwitchToBest();
	}
}
