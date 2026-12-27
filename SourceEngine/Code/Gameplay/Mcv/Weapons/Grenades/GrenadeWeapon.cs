namespace Source1.Mcv;

/// <summary>
/// Grenades, Molotovs and explosive charges in the hand. Attack1 throws overarm, attack2 underarm, and attack2 while crouched rolls the
/// grenade along the ground. With a charge, attack2 sticks it to a surface within reach.
/// </summary>
public sealed partial class GrenadeWeapon : ProjectileWeapon
{
	public enum Payloads { Frag, Smoke, Gas, Molotov, Charge }

	/// <summary>How far from the eyes a charge can be stuck to something.</summary>
	const float PlantReach = 84;
	/// <summary>
	/// The fraction of the planting animation after which the charge is in place. The last charge removes the weapon when it leaves the
	/// hand, which cuts the rest of the animation off.
	/// </summary>
	const float PlantReleaseFraction = 0.9f;

	[Property] public Payloads Payload { get; set; }

	readonly WorldModelAppearance _worldAppearance = new();
	readonly MovementSlowdown _slowdown = new();
	/// <summary>What the charge that is leaving the hand gets stuck to. Null for a throw.</summary>
	SceneTraceResult? _plantSurface;
	/// <summary>The key hints that this player has already seen.</summary>
	static readonly HashSet<string> _explainedKeys = [];

	public GrenadeWeapon() => Kind = Projectile.Kinds.Grenade;

	WeaponScriptData Script => Setup.Data as WeaponScriptData;
	bool IsLocalPlayer => HasOwner && !Owner.IsProxy && Holder is not ISoldier;

	protected override void OnControl()
	{
		base.OnControl();
		if ( Input.Pressed( "reload" ) ) CycleSmoke();
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_worldAppearance.Update( this );
		_slowdown.Update( this );
	}

	protected override void OnEquipped()
	{
		base.OnEquipped();
		Foley.PlayForOthers( this, "player_deploy" );
		if ( !IsLocalPlayer ) return;
		if ( Payload == Payloads.Charge && _explainedKeys.Add( "charge" ) )
			WeaponCardSystem.ShowKeyHint( this, $"Press {WeaponKeys.KeyName( "attack2" )} close to a surface to stick it there" );
		if ( Smokes.Count > 1 && _explainedKeys.Add( Script?.SkinNames?[0] ?? "smoke" ) )
			WeaponCardSystem.ShowKeyHint( this, $"Press {WeaponKeys.KeyName( "reload" )} to change the smoke" );
	}

	protected override void OnHolstered()
	{
		_slowdown.Restore();
		Foley.PlayForOthers( this, "player_holster" );
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		_slowdown.Restore();
		base.OnDisabled();
	}

	public override bool CanSecondaryAttack() => Payload == Payloads.Charge ? CanPrimaryAttack() : base.CanSecondaryAttack();

	public override void SecondaryAttack()
	{
		if ( Payload != Payloads.Charge )
		{
			base.SecondaryAttack();
			return;
		}
		if ( FindPlantSurface( AimRay.Position, AimRay.Forward ) is null )
		{
			if ( IsLocalPlayer ) Hint.Show( Scene, "Get closer to a surface to stick it there" );
			SetNextSecondaryFire( 0.5f );
			return;
		}
		if ( PlantClip is not { } clip ) return;
		var duration = WeaponClips.Duration( Setup.ViewModel, clip );
		ReleaseWithoutWindup( clip, duration * PlantReleaseFraction, duration );
	}

	/// <summary>Null for anything but a charge.</summary>
	string PlantClip => Payload == Payloads.Charge ? WeaponViewModel.FindClip( this, "ACT_VM_PLANT" ) : null;

	internal override IEnumerable<(string Name, bool Loop)> AdditionalViewSequences => PlantClip is { } clip ? [(clip, false)] : [];

	/// <summary>A surface within reach that takes a charge, but not the sky or a character. Null if there is none.</summary>
	SceneTraceResult? FindPlantSurface( Vector3 eye, Vector3 forward )
	{
		if ( !Owner.IsValid() ) return null;
		var hit = Scene.Trace.Ray( eye, eye + forward * PlantReach ).IgnoreGameObjectHierarchy( Owner.GameObject.Root )
			.WithoutTags( TraceTags.NonTarget ).Run();
		return hit.Hit && !hit.StartedSolid && !hit.HasTag( "source1_sky" ) && !Npcs.IsCharacter( hit.GameObject ) ? hit : null;
	}

	protected override bool UnderhandUsesOwnProjectile => true;

	/// <summary>Soldiers throw at their target, wherever they look.</summary>
	protected override (Vector3 Origin, Vector3 Velocity) LaunchTransform(
		Vector3 eye, Vector3 forward, Vector3 inherited, ThrowStyle style )
	{
		_plantSurface = Payload == Payloads.Charge && style != ThrowStyle.Overhand ? FindPlantSurface( eye, forward ) : null;
		if ( Holder is ISoldier { ThrowTarget: { } spot } soldier )
		{
			var from = ThrowOrigin( eye, (spot - eye).Normal, 8 );
			return (from, soldier.ComputeThrowVelocity( from, spot ));
		}
		// Charges are too heavy to go far.
		var strength = Payload == Payloads.Charge ? 0.45f : 1;
		if ( style == ThrowStyle.Roll && Owner.IsValid() )
		{
			var along = forward.WithZ( 0 ).Normal;
			return (CheckThrowPosition( eye, Owner.WorldPosition + Vector3.Up * 10 + along * 18 ), inherited + along * 420 * strength);
		}
		if ( style == ThrowStyle.Lob ) strength *= 0.5f;
		var (direction, speed) = Css.Grenade.ThrowDirection( forward );
		return (ThrowOrigin( eye, direction, 0, style == ThrowStyle.Lob ? -8 : 0 ), inherited + direction * speed * strength);
	}

	protected override Projectile SpawnProjectile( GameObject attacker, Vector3 origin, Vector3 velocity, float damage, float radius )
	{
		if ( Script is not { } script ) return null;
		var mount = MountContent.OfWeapon( this );
		T Throw<T>( string trail = null ) where T : ThrownGrenade, new()
		{
			var thrown = Projectile.Spawn<T>( attacker, mount, origin, velocity, script.ExplosionDamage, script.ExplosionRadius,
				ProjectileModel, trail, this, Rotation.Identity );
			thrown.Fuse = script.FuseTimeRange.y > 0 ? Game.Random.Float( script.FuseTimeRange.x, script.FuseTimeRange.y ) : 2;
			thrown.Skin = ((ISkinChoice)this).ChosenSkin;
			thrown.AddComponent<WeaponWeight>().ScriptWeight = script.Mass;
			return thrown;
		}
		switch ( Payload )
		{
			case Payloads.Smoke or Payloads.Gas:
				var canister = Throw<SmokeGrenade>();
				canister.IsGas = Payload == Payloads.Gas;
				canister.SmokeColor = ChosenSmoke?.Color ?? DefaultColorOf( script );
				return canister;
			case Payloads.Molotov:
				var bottle = Projectile.Spawn<Molotov>( attacker, mount, origin, velocity, 0, 0,
					ProjectileModel, "weapon_molotov_thrown", this, Rotation.Identity );
				bottle.AddComponent<WeaponWeight>().ScriptWeight = script.Mass;
				return bottle;
			case Payloads.Charge:
				var charge = Throw<ExplosiveCharge>();
				if ( _plantSurface is { } surface ) charge.StickTo( surface, AimRay.Forward );
				return charge;
			default:
				var frag = Throw<FragGrenade>( "vietnam_weaponeffect_handgrenade" );
				frag.IgniteRadius = script.TotalIgniteRadius;
				return frag;
		}
	}

	protected override void PlayThrowAnimation( string clip, bool released )
	{
		base.PlayThrowAnimation( clip, released );
		if ( !released ) Foley.PlayForOthers( this, "player_grenade_pullpin" );
	}

	// A soldier who has pulled the pin holds on to the grenade while someone is in the way.
	protected override bool CanReleaseNpcThrow() => Holder is not ISoldier soldier || soldier.HasRoomToThrow();

	/// <summary>Soldiers carry one grenade per weapon.</summary>
	protected override void OnRedraw()
	{
		if ( Holder is ISoldier ) Inventory?.Remove( this );
		else base.OnRedraw();
	}

	public override void DrawCrosshair( Painter painter, Vector2 center ) => Crosshair.Draw( painter, center, CanPrimaryAttack(), 0 );
}
