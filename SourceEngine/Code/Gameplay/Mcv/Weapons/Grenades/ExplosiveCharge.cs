using System;

namespace Source1.Mcv;

/// <summary>
/// A C4 or dynamite charge that has been thrown, dropped or stuck to a surface. The scripts give both a fuse of nine seconds.
/// </summary>
[Hide]
public sealed class ExplosiveCharge : ThrownGrenade
{
	/// <summary>Distance of the origin from the surface. A blast from inside the surface would reach nobody.</summary>
	const float SurfaceClearance = 2;

	[Sync( SyncFlags.FromHost )] bool IsStuck { get; set; }
	/// <summary>The object that the charge is stuck to. Null while it's loose or stuck to the world.</summary>
	[Sync( SyncFlags.FromHost )] GameObject SupportObject { get; set; }
	/// <summary>The charge's place in the space of <see cref="SupportObject"/>.</summary>
	[Sync( SyncFlags.FromHost )] Transform SupportOffset { get; set; }

	/// <summary>Host only. Whether there is a <see cref="SupportObject"/>, which can move or be destroyed.</summary>
	bool _hasSupport;
	/// <summary>Whether the body and the collider are set up for being stuck.</summary>
	bool _isFrozen;
	SoundHandle _fuseSound;

	/// <summary>C4 has a timer and a blinking light. Anything else is dynamite with a burning fuse.</summary>
	bool IsC4 => ModelPath?.Contains( "c4", StringComparison.OrdinalIgnoreCase ) == true;
	protected internal override BlastMode Blast => BlastMode.PropFalloff;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		UpdateFrozen();
		if ( !IsStuck || !Visual.IsValid() || !Renderer.IsValid() || Renderer.Model is not { IsError: false } model ) return;
		// The charge itself lags a physics step behind a moving vehicle, so the model is placed by the vehicle's current position.
		var visual = ComputeVisualTransform( model );
		if ( SupportObject.IsValid() ) Visual.WorldTransform = SupportObject.WorldTransform.ToWorld( SupportOffset ).ToWorld( visual );
		else Visual.LocalTransform = visual;
	}

	protected override void OnDisabled()
	{
		_fuseSound?.Stop();
		base.OnDisabled();
	}

	protected override bool Simulate()
	{
		if ( !IsStuck ) return true;
		// The charge drops when its object is gone.
		if ( _hasSupport && !SupportObject.IsValid() ) IsStuck = false;
		else if ( _hasSupport ) WorldTransform = SupportObject.WorldTransform.ToWorld( SupportOffset );
		UpdateFrozen();
		return true;
	}

	protected override void AttachTrail( Vector3 tail )
	{
		var effect = IsC4 ? "vietnam_weaponeffect_c4_blinklight" : "vietnam_weaponeffect_dynamite_fuse";
		MountedEffects.Attach( effect, Visual, MountName, new Transform( tail ) );
		var loop = IsC4 ? "Weapon_C4.TickingLoop" : "Weapon_C4.FuseBurningLoop";
		if ( Sounds.Sound( loop, MountName ) is { } sound ) _fuseSound = GameObject.PlaySound( sound );
	}

	protected override void Expire()
	{
		ExplosiveRound.ShakeScreens( WorldPosition, Radius * 2, 128, 0.3f );
		Explode( particle: BlastEffects.FindParticle( Scene, MountName, "artillery", WorldPosition ), sound: "BaseExplosionEffect.Sound" );
	}

	/// <summary>Sticks the charge flat to a surface, level on a wall and across the view on a floor. It moves with the object.</summary>
	/// <param name="view">The direction in which whoever plants it looks.</param>
	internal void StickTo( SceneTraceResult surface, Vector3 view )
	{
		var across = surface.Normal.Cross( MathF.Abs( surface.Normal.z ) > 0.7f ? view : Vector3.Up ).Normal;
		var position = surface.EndPosition + surface.Normal * SurfaceClearance;
		WorldTransform = new Transform( position, Rotation.LookAt( surface.Normal, across ), WorldScale );
		Transform.ClearInterpolation();
		_hasSupport = surface.GameObject.IsValid();
		if ( _hasSupport )
		{
			SupportObject = surface.GameObject;
			SupportOffset = SupportObject.WorldTransform.ToLocal( WorldTransform );
		}
		IsStuck = true;
		UpdateFrozen();
		PlayPlantSound();
	}

	/// <summary>A stuck charge neither moves by itself nor collides.</summary>
	void UpdateFrozen()
	{
		if ( _isFrozen == IsStuck ) return;
		_isFrozen = IsStuck;
		if ( GetComponent<Rigidbody>() is { } body && body.IsValid() ) body.MotionEnabled = !IsStuck;
		if ( GetComponent<BoxCollider>() is { } box && box.IsValid() ) box.IsTrigger = IsStuck;
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void PlayPlantSound()
	{
		if ( Application.IsDedicatedServer ) return;
		var name = IsC4 ? "Weapon_C4_Demolition.Plant" : "Weapon_Dynamite_Demolition.Plant";
		if ( Sounds.Sound( name, MountName ) is { } sound ) Sound.Play( sound, WorldPosition );
	}

	/// <summary>
	/// Where the model goes on a stuck charge, whose forward axis points away from the surface: flat on its broadest side, with the light
	/// or the fuse on the outside.
	/// </summary>
	static Transform ComputeVisualTransform( Model model )
	{
		var size = model.Bounds.Size;
		Vector3[] axes = [Vector3.Forward, Vector3.Left, Vector3.Up];
		float Length( Vector3 axis ) => MathF.Abs( size.Dot( axis ) );
		var thinAxis = axes.MinBy( Length );
		var isFittingBehind = FittingPosition( model ).Dot( thinAxis ) < model.Bounds.Center.Dot( thinAxis );
		var turned = Rotation.LookAt( thinAxis * (isFittingBehind ? -1 : 1), axes.MaxBy( Length ) ).Inverse;
		return new Transform( Vector3.Forward * (Length( thinAxis ) / 2 - SurfaceClearance) - turned * model.Bounds.Center, turned );
	}

	/// <summary>The light or the fuse is at the model's first attachment.</summary>
	static Vector3 FittingPosition( Model model ) => model.Attachments.All.FirstOrDefault()?.WorldTransform.Position ?? model.Bounds.Center;
}
