using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A round cloud that soldiers and zombies can't see through. As in the game, what counts is how much smoke the line between two people crosses,
/// all clouds together: more than 116.2 units of it hides them. Someone in the thick of a cloud, within 85% of its radius, is
/// seen only from 48 units or nearer.
/// </summary>
[Hide]
public sealed class SmokeScreen : Component
{
	// The clouds stand on the ground: their middles are this far above what makes them.
	const float Rise = 60, Thick = 0.7225f, Near = 48, Most = 116.2f;

	internal float Radius { get; set; }
	/// <summary>How long it lasts by itself, or 0 for as long as what makes it.</summary>
	internal float Lasts { get; set; }
	TimeSince _made;

	protected override void OnStart() => _made = 0;

	protected override void OnFixedUpdate()
	{
		if ( Lasts > 0 && _made > Lasts ) GameObject.Destroy();
	}

	/// <summary>Leaves a cloud somewhere, on the host alone: only it thinks for the NPCs.</summary>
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

	/// <summary>Whether the smoke about hides two points from each other.</summary>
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

	float Crossed( Vector3 from, Vector3 to )
	{
		var center = WorldPosition + Vector3.Up * Rise;
		var squared = Radius * Radius;
		if ( from.DistanceSquared( center ) < squared * Thick || to.DistanceSquared( center ) < squared * Thick )
			return from.Distance( to ) is var apart && apart > Near ? float.PositiveInfinity : apart;
		var way = to - from;
		var along = way.LengthSquared > 0 ? Math.Clamp( (center - from).Dot( way ) / way.LengthSquared, 0, 1 ) : 0;
		var off = (from + way * along).DistanceSquared( center );
		return off < squared ? 2 * MathF.Sqrt( squared - off ) : 0;
	}
}

/// <summary>
/// Takes whoever is behind smoke out of what each soldier and zombie has just seen. The engine looks around for them at the start of a frame, with no
/// say for a game in what blocks their sight, and they think later in it. They still hear.
/// </summary>
public sealed class SmokeSight : GameObjectSystem<SmokeSight>
{
	public SmokeSight( Scene scene ) : base( scene ) => Listen( Stage.StartUpdate, 1, Look, "Hide people behind smoke from MCV soldiers and zombies" );

	void Look()
	{
		if ( !Networking.IsHost || !Scene.GetAllComponents<SmokeScreen>().Any() ) return;
		foreach ( var npc in Scene.GetAllComponents<Soldier>().Cast<BaseNpc>().Concat( Scene.GetAllComponents<Zombie>() ) )
		{
			if ( !npc.Senses.IsValid() ) continue;
			Forget( npc, npc.Senses.VisibleHostiles );
			Forget( npc, npc.Senses.VisibleThreats );
		}
	}

	void Forget( BaseNpc npc, IReadOnlyList<GameObject> seen )
	{
		if ( seen.Count > 0 && seen is List<GameObject> list )
			list.RemoveAll( person => person.IsValid() && SmokeScreen.Hides( Scene, npc.EyePosition, CombatNpc.Body( person ).Center ) );
	}
}
