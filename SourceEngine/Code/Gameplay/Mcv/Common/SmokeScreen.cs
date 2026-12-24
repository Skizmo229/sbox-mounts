using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A round cloud that soldiers and zombies can't see through. As in the game, two people are hidden from each other when the line between
/// them goes through more than 116.2 inches of smoke, in all clouds together. Someone in the thick of a cloud, within 85% of its radius, is
/// only seen from 48 inches or nearer.
/// </summary>
[Hide]
public sealed class SmokeScreen : Component
{
	/// <summary>How far the middle of the cloud is above the object, in inches, because the cloud stands on the ground.</summary>
	const float Rise = 60;
	/// <summary>The part of the squared radius that is the thick of the cloud: the square of 85%.</summary>
	const float Thick = 0.7225f;
	/// <summary>How near someone in the thick of a cloud can be seen from, in inches.</summary>
	const float Near = 48;
	/// <summary>How much smoke can be seen through, in inches.</summary>
	const float Most = 116.2f;

	/// <summary>Radius of the cloud, in inches.</summary>
	internal float Radius { get; set; }
	/// <summary>
	/// Seconds until this component destroys its object, or 0 for a cloud on an object that goes by itself, such as a grenade.
	/// </summary>
	internal float Lasts { get; set; }
	TimeSince _made;

	protected override void OnStart() => _made = 0;

	protected override void OnFixedUpdate()
	{
		if ( Lasts > 0 && _made > Lasts ) GameObject.Destroy();
	}

	/// <summary>Leaves a cloud somewhere for some seconds. It is only on the host, which does the thinking for all NPCs.</summary>
	internal static void Leave( Vector3 position, float radius, float lasts )
	{
		if ( !Networking.IsHost ) return;
		var go = new GameObject( true, "Smoke screen" );
		go.NetworkMode = NetworkMode.Never;
		go.Flags |= GameObjectFlags.NotSaved;
		go.WorldPosition = position;
		var screen = go.AddComponent<SmokeScreen>();
		(screen.Radius, screen.Lasts) = (radius, lasts);
	}

	/// <summary>Whether the smoke in a scene hides two points from each other.</summary>
	internal static bool Hides( Scene scene, Vector3 from, Vector3 to )
	{
		var crossed = 0f;
		foreach ( var screen in scene.GetAllComponents<SmokeScreen>() )
		{
			crossed += screen.Crossed( from, to );
			if ( crossed > Most ) return true;
		}
		return false;
	}

	/// <summary>
	/// How much of this cloud is between two points, in inches. Infinite if one of them is in the thick of it and the other isn't near.
	/// </summary>
	float Crossed( Vector3 from, Vector3 to )
	{
		var center = WorldPosition + Vector3.Up * Rise;
		var squared = Radius * Radius;
		if ( from.DistanceSquared( center ) < squared * Thick || to.DistanceSquared( center ) < squared * Thick )
			return from.Distance( to ) is var apart && apart > Near ? float.PositiveInfinity : apart;
		// The length of the line inside the sphere, by how close it comes to the center
		var way = to - from;
		var along = way.LengthSquared > 0 ? Math.Clamp( (center - from).Dot( way ) / way.LengthSquared, 0, 1 ) : 0;
		var off = (from + way * along).DistanceSquared( center );
		return off < squared ? 2 * MathF.Sqrt( squared - off ) : 0;
	}
}

/// <summary>
/// Makes soldiers and zombies forget whom they have just seen through smoke. The engine looks around for all NPCs at the start of a frame
/// and doesn't let a game add to what blocks their sight. The NPCs decide what to do later in the frame, so this runs in between. They
/// still hear people behind smoke.
/// </summary>
public sealed class SmokeSight : GameObjectSystem<SmokeSight>
{
	public SmokeSight( Scene scene ) : base( scene ) =>
		Listen( Stage.StartUpdate, 1, Look, "Hide people behind smoke from MCV soldiers and zombies" );

	void Look()
	{

		if ( !Networking.IsHost || !Scene.GetAllComponents<SmokeScreen>().Any() ) return;
		foreach ( var npc in Scene.GetAllComponents<IBlindInSmoke>().OfType<BaseNpc>() )
		{
			if ( !npc.Senses.IsValid() ) continue;
			Forget( npc, npc.Senses.VisibleHostiles );
			Forget( npc, npc.Senses.VisibleThreats );
		}
	}

	/// <summary>Takes the people behind smoke out of one of the lists of whom an NPC sees.</summary>
	void Forget( BaseNpc npc, IReadOnlyList<GameObject> seen )
	{
		if ( seen.Count > 0 && seen is List<GameObject> list )
			list.RemoveAll( person => person.IsValid() && SmokeScreen.Hides( Scene, npc.EyePosition, CombatNpc.Body( person ).Center ) );
	}
}
