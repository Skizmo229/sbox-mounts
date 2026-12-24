using System;
using System.Text.Json.Serialization;

namespace Source1.Mcv;

/// <summary>
/// The weight of a weapon that lies on the ground or flies. A player can set it to the weight in the weapon's script, to that of its model,
/// or to any other. The push of every hit is made for the weight of the model: one bullet would send a thing as light as a real pistol
/// across the map. So a lighter weapon takes only a share of each push, and hits send it off no faster than they would its model.
/// </summary>
[Title( "Weapon Weight" )]
[Category( "Source 1" )]
[Icon( "scale" )]
public sealed class WeaponWeight : Component, IScenePhysicsEvents, IPushShare
{
	/// <summary>
	/// The speed at which the Sandbox game's physics gun throws things, in units a second. No other throw is faster, so anything that gets
	/// faster than this at once was hit.
	/// </summary>
	const float FastestThrow = 2000;
	/// <summary>The limits for a weight that a player sets, in kilograms.</summary>
	const float Lightest = 0.1f, Heaviest = 50;

	/// <summary>The weight in the weapon's script, in kilograms, or 0 if the script has none.</summary>
	[Property, Hide, Sync( SyncFlags.FromHost )] public float Real { get; set; }
	/// <summary>Whether the weapon has its model's weight.</summary>
	[Property, Hide, Sync( SyncFlags.FromHost )] public bool IsOriginal { get; set; }
	/// <summary>The weight that a player has set, in kilograms, or 0.</summary>
	[Property, Hide, Sync( SyncFlags.FromHost )] public float Chosen { get; set; }

	/// <summary>
	/// If this is on, the weapon weighs what it does in the game. If it's off, it has the original weight of its model, which is 8 kg for
	/// most long weapons and 4 kg for most others, or the weight that you set below.
	/// </summary>
	[Property, ClientEditable, JsonIgnore]
	public bool RealisticWeight
	{
		get => Chosen <= 0 && !IsOriginal && Real > 0;
		set
		{
			(IsOriginal, Chosen) = (!value, 0);
			Replace();
		}
	}

	/// <summary>The weight of the weapon. If you set it here, it stays until you use the switch above.</summary>
	[Property, ClientEditable, JsonIgnore, Title( "Weight (kg)" ), Range( Lightest, Heaviest ), Step( 0.1f )]
	public float Weight
	{
		get
		{
			if ( Chosen > 0 ) return Chosen;
			return RealisticWeight ? Real : WeightOf( Model );
		}
		set
		{
			Chosen = value.Clamp( Lightest, Heaviest );
			Replace();
		}
	}

	Rigidbody _body;
	/// <summary>The weight that this component has given the body last.</summary>
	float _given;
	/// <summary>How fast the body flew and turned after the last step.</summary>
	Vector3 _velocity, _spin;

	Model Model => GetComponent<ModelCollider>() is { } collider ? collider.Model
		: GetComponentInChildren<ModelRenderer>( true )?.Model;

	/// <summary>
	/// The share of a push that the weapon takes. It takes all of it while something else has set its weight, such as a tool that carries
	/// it.
	/// </summary>
	float Share => _body.IsValid() && _body.Mass.AlmostEqual( Weight, 0.01f ) && WeightOf( Model ) is > 0 and var modelWeight
		? Math.Min( Weight / modelWeight, 1 ) : 1;

	/// <summary>The weight of a model by itself, or 0 if it has no physics.</summary>
	static float WeightOf( Model model ) => model?.Physics?.Parts is { Count: > 0 } parts ? parts[0].Mass : 0;

	float IPushShare.PushShare => Share;

	/// <summary>Has the weight that was just set take the place of whatever weight the body has now, even one from a tool.</summary>
	void Replace()
	{
		if ( _body.IsValid() ) _given = _body.MassOverride;
	}

	protected override void OnEnabled() => _velocity = _spin = default;

	void IScenePhysicsEvents.PrePhysicsStep()
	{
		if ( !_body.IsValid() ) _body = GetComponent<Rigidbody>();
		if ( !_body.IsValid() || _body.PhysicsBody is not { } physics || !physics.IsValid() ) return;
		var modelWeight = WeightOf( Model );
		// The new body of a prop starts with its model's weight, which this may replace, just like a weight from here. Any other weight is
		// from a tool, and stays.
		var current = _body.MassOverride;
		var isReplaceable = current <= 0 || current == modelWeight || current == _given || current == Weight;
		if ( isReplaceable && Weight is > 0 and var weight )
		{
			_given = weight;
			if ( current != weight ) _body.MassOverride = weight;
		}
		// Each time a collider builds its shapes, it puts its model's weight on the body, in place of the one that the body was given.
		if ( _body.MassOverride is > 0 and var given && physics.Mass != given && physics.Mass == modelWeight ) physics.Mass = given;

		var push = _body.Velocity - _velocity;
		if ( IsProxy || push.Length <= FastestThrow ) return;
		var share = Share;
		(_body.Velocity, _body.AngularVelocity) = (_velocity + push * share, _spin + (_body.AngularVelocity - _spin) * share);
	}

	// This notes the speed after each step, so that what the step itself did, such as a bounce, doesn't count as a push.
	void IScenePhysicsEvents.PostPhysicsStep()
	{
		if ( _body.IsValid() ) (_velocity, _spin) = (_body.Velocity, _body.AngularVelocity);
	}
}
