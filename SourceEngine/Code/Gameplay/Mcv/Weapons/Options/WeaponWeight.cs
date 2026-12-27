using System;
using System.Text.Json.Serialization;

namespace Source1.Mcv;

/// <summary>
/// The weight of a loose weapon: that of the game's script, of its model, or one that a player chooses. Hits push things as if they had
/// their model's weight, and one bullet would send a real pistol's mass across the map. So a lighter weapon takes only a fraction of each
/// push, and flies no faster than its model would.
/// </summary>
[Title( "Weapon Weight" )]
[Category( "Source 1" )]
[Icon( "scale" )]
public sealed class WeaponWeight : Component, IScenePhysicsEvents, IPushScaled
{
	/// <summary>
	/// The speed at which the Sandbox game's physics gun throws things. No other throw is faster, so a bigger change within one step must
	/// come from a hit.
	/// </summary>
	const float MaxThrowSpeed = 2000;
	// In kilograms.
	const float MinWeight = 0.1f;
	const float MaxWeight = 50;

	/// <summary>The weight in the weapon's script in kilograms, or 0 if it has none.</summary>
	[Property, Hide, Sync( SyncFlags.FromHost )] public float ScriptWeight { get; set; }
	/// <summary>Whether the weapon weighs what its model does.</summary>
	[Property, Hide, Sync( SyncFlags.FromHost )] public bool UsesModelWeight { get; set; }
	/// <summary>The weight that a player has chosen in kilograms, or 0.</summary>
	[Property, Hide, Sync( SyncFlags.FromHost )] public float CustomWeight { get; set; }

	/// <summary>
	/// On: the weapon weighs what it does in the game. Off: it has the weight of its model, which is 8 kg for most long weapons and 4 kg
	/// for most others, or the weight that you set below.
	/// </summary>
	[Property, ClientEditable, JsonIgnore]
	public bool RealisticWeight
	{
		get => CustomWeight <= 0 && !UsesModelWeight && ScriptWeight > 0;
		set
		{
			(UsesModelWeight, CustomWeight) = (!value, 0);
			ClaimBodyMass();
		}
	}

	/// <summary>The weight of the weapon. A weight that you set here stays until you use the switch above.</summary>
	[Property, ClientEditable, JsonIgnore, Title( "Weight (kg)" ), Range( MinWeight, MaxWeight ), Step( 0.1f )]
	public float Weight
	{
		get
		{
			if ( CustomWeight > 0 ) return CustomWeight;
			return RealisticWeight ? ScriptWeight : GetModelWeight( Model );
		}
		set
		{
			CustomWeight = value.Clamp( MinWeight, MaxWeight );
			ClaimBodyMass();
		}
	}

	Rigidbody _body;
	float _assignedMass;
	// After the previous physics step.
	Vector3 _lastVelocity;
	Vector3 _lastSpin;

	Model Model => GetComponent<ModelCollider>() is { } collider ? collider.Model
		: GetComponentInChildren<ModelRenderer>( true )?.Model;

	/// <summary>The fraction of a push that the weapon takes. All of it while something else has set the mass, such as a tool.</summary>
	float PushScale => _body.IsValid() && _body.Mass.AlmostEqual( Weight, 0.01f ) && GetModelWeight( Model ) is > 0 and var modelWeight
		? Math.Min( Weight / modelWeight, 1 ) : 1;

	/// <summary>0 for a model without physics.</summary>
	static float GetModelWeight( Model model ) => model?.Physics?.Parts is { Count: > 0 } parts ? parts[0].Mass : 0;

	float IPushScaled.PushScale => PushScale;

	/// <summary>Makes a newly chosen weight replace whatever mass the body has, even one from a tool.</summary>
	void ClaimBodyMass()
	{
		if ( _body.IsValid() ) _assignedMass = _body.MassOverride;
	}

	protected override void OnEnabled() => _lastVelocity = _lastSpin = default;

	void IScenePhysicsEvents.PrePhysicsStep()
	{
		if ( !_body.IsValid() ) _body = GetComponent<Rigidbody>();
		if ( !_body.IsValid() || _body.PhysicsBody is not { } physics || !physics.IsValid() ) return;
		var modelWeight = GetModelWeight( Model );
		// A new prop's body starts with its model's weight, which may be replaced like one set here. Any other mass comes from a tool and
		// stays.
		var current = _body.MassOverride;
		var isReplaceable = current <= 0 || current == modelWeight || current == _assignedMass || current == Weight;
		if ( isReplaceable && Weight is > 0 and var weight )
		{
			_assignedMass = weight;
			if ( current != weight ) _body.MassOverride = weight;
		}
		// When a collider rebuilds its shapes, it resets the body's mass to that of its model.
		if ( _body.MassOverride is > 0 and var given && physics.Mass != given && physics.Mass == modelWeight ) physics.Mass = given;

		var push = _body.Velocity - _lastVelocity;
		if ( IsProxy || push.Length <= MaxThrowSpeed ) return;
		var share = PushScale;
		(_body.Velocity, _body.AngularVelocity) = (_lastVelocity + push * share, _lastSpin + (_body.AngularVelocity - _lastSpin) * share);
	}

	// Read after the step, so that a bounce within the step doesn't count as a push.
	void IScenePhysicsEvents.PostPhysicsStep()
	{
		if ( _body.IsValid() ) (_lastVelocity, _lastSpin) = (_body.Velocity, _body.AngularVelocity);
	}
}
