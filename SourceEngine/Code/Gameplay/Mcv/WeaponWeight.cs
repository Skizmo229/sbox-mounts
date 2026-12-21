using System;
using System.Text.Json.Serialization;

namespace Source1.Mcv;

/// <summary>
/// What a weapon that lies about or flies weighs, with the settings for it: what its script says, what its model does, or anything else. Hits
/// still push a lighter one only as hard as they would its model, which every push is made for: one bullet would send anything as light as a real
/// pistol across the map.
/// </summary>
[Title( "Weapon Weight" )]
[Category( "Source 1" )]
[Icon( "scale" )]
public sealed class WeaponWeight : Component, IScenePhysicsEvents
{
	/// <summary>In units a second. The Sandbox's physics gun throws things this fast, and no other throw is faster, so whatever is was a hit.</summary>
	const float FastestThrow = 2000;
	const float Lightest = 0.1f, Heaviest = 50;

	/// <summary>In kilograms, as the weapon's script has it. 0 where that says nothing.</summary>
	[Property, Hide, Sync( SyncFlags.FromHost )] public float Real { get; set; }
	[Property, Hide, Sync( SyncFlags.FromHost )] public bool IsOriginal { get; set; }
	/// <summary>The weight that someone gave it, or 0.</summary>
	[Property, Hide, Sync( SyncFlags.FromHost )] public float Chosen { get; set; }

	/// <summary>
	/// On, it weighs what the weapon does in the game. Off, it has its model's original weight, which is 8 kg for most long weapons and 4 kg for
	/// most others, or the one set below.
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

	/// <summary>Set by hand, it stays until the switch above is used.</summary>
	[Property, ClientEditable, JsonIgnore, Title( "Weight (kg)" ), Range( Lightest, Heaviest ), Step( 0.1f )]
	public float Weight
	{
		get => Chosen > 0 ? Chosen : RealisticWeight ? Real : Of( Model );
		set
		{
			Chosen = value.Clamp( Lightest, Heaviest );
			Replace();
		}
	}

	Rigidbody _body;
	float _given;
	Vector3 _velocity, _spin;

	Model Model => GetComponent<ModelCollider>() is { } collider ? collider.Model : GetComponentInChildren<ModelRenderer>( true )?.Model;

	/// <summary>The share of a push that it takes. All of it while something else has set its weight, as what carries it does.</summary>
	float Share => _body.IsValid() && _body.Mass.AlmostEqual( Weight, 0.01f ) && Of( Model ) is > 0 and var made ? Math.Min( Weight / made, 1 ) : 1;

	/// <summary>What a model weighs by itself, or 0.</summary>
	static float Of( Model model ) => model?.Physics?.Parts is { Count: > 0 } parts ? parts[0].Mass : 0;

	/// <summary>The share of a hit's push that something takes, which is all of it for anything but the game's weapons.</summary>
	internal static float ShareOf( GameObject target ) => target.IsValid() && target.GetComponentInParent<WeaponWeight>() is { } weapon ? weapon.Share : 1;

	/// <summary>Takes the place of a weight that a tool has set.</summary>
	void Replace()
	{
		if ( _body.IsValid() ) _given = _body.MassOverride;
	}

	protected override void OnEnabled() => _velocity = _spin = default;

	void IScenePhysicsEvents.PrePhysicsStep()
	{
		if ( !_body.IsValid() ) _body = GetComponent<Rigidbody>();
		if ( !_body.IsValid() || _body.PhysicsBody is not { } physics || !physics.IsValid() ) return;
		var made = Of( Model );
		// A prop's new body starts with its model's weight. Any other that isn't from here is a tool's, which it keeps.
		if ( _body.MassOverride is var set && (set <= 0 || set == made || set == _given || set == Weight) && Weight is > 0 and var weight )
		{
			_given = weight;
			if ( set != weight ) _body.MassOverride = weight;
		}
		// A collider puts its model's weight on the body each time it builds its shapes, over the one that the body was given.
		if ( _body.MassOverride is > 0 and var given && physics.Mass != given && physics.Mass == made ) physics.Mass = given;

		var push = _body.Velocity - _velocity;
		if ( IsProxy || push.Length <= FastestThrow ) return;
		var share = Share;
		(_body.Velocity, _body.AngularVelocity) = (_velocity + push * share, _spin + (_body.AngularVelocity - _spin) * share);
	}

	// What a step does to it, such as a bounce, isn't a push.
	void IScenePhysicsEvents.PostPhysicsStep()
	{
		if ( _body.IsValid() ) (_velocity, _spin) = (_body.Velocity, _body.AngularVelocity);
	}
}
