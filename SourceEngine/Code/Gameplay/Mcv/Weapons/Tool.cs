using System;

namespace Source1.Mcv;

/// <summary>
/// A weapon that is used instead of fired, such as a mine or a medical box. A use starts a clip in the viewmodel, and the host acts when
/// that clip reaches the moment at which the thing happens.
/// </summary>
public abstract class Tool : Weapon
{
	readonly WorldDress _dress = new();
	/// <summary>On the host: when the use that has begun takes effect, or null while there is none.</summary>
	TimeUntil? _actAt;
	/// <summary>On the host: whether that use was begun with attack2.</summary>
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

	/// <summary>The activity of the clip for a use with attack1, or with attack2 if <paramref name="alternate"/> is true.</summary>
	protected abstract string Activity( bool alternate );
	/// <summary>
	/// The name of the event in the clip that marks the moment at which the use takes effect. Null for the clips without one, which go by
	/// <see cref="Moment"/>.
	/// </summary>
	protected virtual string MomentEvent => null;
	/// <summary>The share of the clip after which the use takes effect.</summary>
	protected virtual float Moment => 0.6f;
	/// <summary>The least number of seconds from one use to the next.</summary>
	protected virtual float Cycle => 0;
	/// <summary>Whether the holder can use it right now. Asked on the host.</summary>
	protected virtual bool CanUse( bool alternate ) => true;
	/// <summary>Tells the holder why they can't use it. Runs on the host.</summary>
	protected virtual void Refuse( bool alternate ) { }
	/// <summary>Has the use take effect. Runs on the host. If it returns false, the item keeps its ammunition.</summary>
	protected abstract bool Use( bool alternate );

	/// <summary>On the host: begins a use, which takes effect later in its clip.</summary>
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

	/// <summary>Plays a use on every machine: its clip in the holder's view, and the attack on their body.</summary>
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
		if ( !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		if ( !Use( _alternate ) ) return;
		TakePrimaryAmmo( 1 );
		if ( !HasPrimaryAmmo() ) OnSpent();
	}

	/// <summary>Runs on the host when the holder has used the last one. It takes the item away.</summary>
	protected virtual void OnSpent()
	{
		var inventory = Inventory;
		inventory.Remove( this );
		inventory.SwitchToBest();
	}

	/// <summary>Plays only the motion of a use, for a soldier.</summary>
	internal void Show() => Present( null, 0 );

	protected override void OnHolstered()
	{
		_actAt = null;
		base.OnHolstered();
	}
}
