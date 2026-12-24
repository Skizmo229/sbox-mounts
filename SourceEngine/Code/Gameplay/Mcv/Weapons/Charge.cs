using System;

namespace Source1.Mcv;

/// <summary>
/// A charge of C4 or dynamite, thrown, dropped or stuck on something. The fuse in its script leaves nine seconds to get away.
/// </summary>
[Hide]
public sealed class Charge : Thrown
{
	protected internal override BlastMode Blast => BlastMode.PropFalloff;
	/// <summary>The sound of the ticking or of the burning fuse.</summary>
	SoundHandle _fuse;
	/// <summary>Whether it's C4, with a light and a timer, and not dynamite with a fuse that burns.</summary>
	bool Electric => ModelPath?.Contains( "c4", StringComparison.OrdinalIgnoreCase ) == true;

	/// <summary>
	/// How far off its surface the origin of a stuck charge is, in units. The blast looks for the people it reaches from there, and it
	/// would find none from inside the surface.
	/// </summary>
	const float Clear = 2;
	/// <summary>Whether the charge is stuck to something.</summary>
	[Sync( SyncFlags.FromHost )] bool Stuck { get; set; }
	/// <summary>The object it's stuck to, and where it is on that object.</summary>
	[Sync( SyncFlags.FromHost )] GameObject Support { get; set; }
	[Sync( SyncFlags.FromHost )] Transform Place { get; set; }
	/// <summary>On the host: whether the surface it's stuck to belongs to an object, which can move or go away.</summary>
	bool _supported;
	/// <summary>Whether its body and collider are set for being stuck.</summary>
	bool _held;

	/// <summary>
	/// Presses the charge flat on a surface. It lies level on a wall, and across the view on a floor. It then moves along with what it's
	/// stuck to.
	/// </summary>
	/// <param name="surface">The hit of a trace on the surface.</param>
	/// <param name="view">The direction in which the one who sets it looks.</param>
	internal void Stick( SceneTraceResult surface, Vector3 view )
	{
		var across = surface.Normal.Cross( MathF.Abs( surface.Normal.z ) > 0.7f ? view : Vector3.Up ).Normal;
		var position = surface.EndPosition + surface.Normal * Clear;
		WorldTransform = new Transform( position, Rotation.LookAt( surface.Normal, across ), WorldScale );
		Transform.ClearInterpolation();
		_supported = surface.GameObject.IsValid();
		if ( _supported )
		{
			Support = surface.GameObject;
			Place = Support.WorldTransform.ToLocal( WorldTransform );
		}
		Stuck = true;
		Hold();
		Placed();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Placed()
	{
		if ( Application.IsDedicatedServer ) return;
		var name = Electric ? "Weapon_C4_Demolition.Plant" : "Weapon_Dynamite_Demolition.Plant";
		if ( Sounds.Sound( name, MountName ) is { } sound ) Sound.Play( sound, WorldPosition );
	}

	/// <summary>Stops the charge from moving by itself and from bumping into things while it's stuck.</summary>
	void Hold()
	{
		if ( _held == Stuck ) return;
		_held = Stuck;
		if ( GetComponent<Rigidbody>() is { } body && body.IsValid() ) body.MotionEnabled = !Stuck;
		if ( GetComponent<BoxCollider>() is { } box && box.IsValid() ) box.IsTrigger = Stuck;
	}

	protected override bool Simulate()
	{
		if ( !Stuck ) return true;
		// The charge drops when the object it was stuck to is gone.
		if ( _supported && !Support.IsValid() ) Stuck = false;
		else if ( _supported ) WorldTransform = Support.WorldTransform.ToWorld( Place );
		Hold();
		return true;
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		Hold();
		if ( !Stuck || !Visual.IsValid() || !Renderer.IsValid() || Renderer.Model is not { IsError: false } model ) return;
		// The model is drawn where the charge's place is now. The charge itself is a physics step behind a vehicle that is moving.
		if ( Support.IsValid() ) Visual.WorldTransform = Support.WorldTransform.ToWorld( Place ).ToWorld( Flat( model ) );
		else Visual.LocalTransform = Flat( model );
	}

	/// <summary>
	/// Where the model goes on a stuck charge, whose forward direction points away from the surface. The model lies on its broadest side,
	/// with its light or fuse away from the surface and the surface behind it.
	/// </summary>
	static Transform Flat( Model model )
	{
		var size = model.Bounds.Size;
		Vector3[] axes = [Vector3.Forward, Vector3.Left, Vector3.Up];
		float Length( Vector3 axis ) => MathF.Abs( size.Dot( axis ) );
		var thin = axes.MinBy( Length );
		var isFittingBehind = Fitting( model ).Dot( thin ) < model.Bounds.Center.Dot( thin );
		var turned = Rotation.LookAt( thin * (isFittingBehind ? -1 : 1), axes.MaxBy( Length ) ).Inverse;
		return new Transform( Vector3.Forward * (Length( thin ) / 2 - Clear) - turned * model.Bounds.Center, turned );
	}

	/// <summary>Where the light or the fuse is on the model: at its first attachment. The middle of a model that has none.</summary>
	static Vector3 Fitting( Model model ) => model.Attachments.All.FirstOrDefault()?.WorldTransform.Position ?? model.Bounds.Center;

	/// <summary>Attaches the blinking light or the burning fuse, and its sound.</summary>
	protected override void AttachTrail( Vector3 tail )
	{
		var effect = Electric ? "vietnam_weaponeffect_c4_blinklight" : "vietnam_weaponeffect_dynamite_fuse";
		MountedEffects.Attach( effect, Visual, MountName, new Transform( tail ) );
		var loop = Electric ? "Weapon_C4.TickingLoop" : "Weapon_C4.FuseBurningLoop";
		if ( Sounds.Sound( loop, MountName ) is { } sound ) _fuse = GameObject.PlaySound( sound );
	}

	protected override void Expire()
	{
		ExplosiveRound.Shake( WorldPosition, Radius * 2, 128, 0.3f );
		Explode( particle: Blasts.Particle( Scene, MountName, "artillery", WorldPosition ), sound: "BaseExplosionEffect.Sound" );
	}

	protected override void OnDisabled()
	{
		_fuse?.Stop();
		base.OnDisabled();
	}
}
