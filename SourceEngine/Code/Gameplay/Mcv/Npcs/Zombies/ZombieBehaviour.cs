using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Something that a kind of zombie does, as a component beside the <see cref="Zombie"/>. Every frame the host asks them in the order in
/// which they were added, until one takes over the zombie (<see cref="CreatureBehaviour.Think"/>). <see cref="ZombieClaws"/> comes last.
/// </summary>
public abstract class ZombieBehaviour : CreatureBehaviour
{
	protected Zombie Zombie => Npc as Zombie;
	protected string MountName => MountContent.Of( GameObject );

	/// <summary>Whether this needs the arms now, so that no other attack can start.</summary>
	internal virtual bool KeepsArmsBusy => false;
	/// <summary>Whether a hard hit can make the zombie stagger now.</summary>
	internal virtual bool CanStagger => true;
	/// <summary>In inches per second, or null to leave the speed as it is.</summary>
	internal virtual float? ChaseSpeed => null;

	/// <summary>Ends what this was doing, because the zombie staggers.</summary>
	internal virtual void Interrupt() { }
	internal virtual void OnClawHit( GameObject victim ) { }
	/// <summary>Adds to the pose while the zombie stands or walks by itself. Runs on every machine.</summary>
	internal virtual void ApplyPose( AnimationPlayer player ) { }

	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [];
	protected override void OnConfigure( Model model, ModelSequences sequences ) { }

	/// <summary>Seconds from the start of a clip to its event of this name.</summary>
	/// <param name="fallbackCycle">For a clip without the event. From 0 at the start of the clip to 1 at its end.</param>
	protected float GetEventTime( ModelSequences sequences, string clip, string eventName, float fallbackCycle ) =>
		(sequences.Get( clip )?.Events.FirstOrDefault( e => e.Name == eventName )?.Cycle ?? fallbackCycle) * Duration( clip, 1 );

	protected bool HasLineOfSight( GameObject target )
	{
		var hit = Scene.Trace.Ray( Npc.EyePosition, Npcs.CapturePoint( target ) ).IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "trigger", "npc", "projectile", "playerclip" ).Run();
		return !hit.Hit || hit.GameObject?.Root == target.Root;
	}

	/// <summary>Every living enemy within a radius (inches).</summary>
	protected IEnumerable<GameObject> FindVictims( Vector3 center, float radius )
	{
		var found = new HashSet<GameObject>();
		foreach ( var thing in Scene.FindInPhysics( new Sphere( center, radius ) ) )
		{
			var victim = Characters.FindOwner( thing );
			if ( victim.IsValid() && victim != GameObject && found.Add( victim )
				&& Npcs.HealthOf( victim ) is { Health: > 0 } && Npc.GetDisposition( victim ) == Disposition.Hostile )
				yield return victim;
		}
	}

	/// <summary>The object of one of the model's attachments, or the body if there is no such attachment.</summary>
	protected GameObject GetEffectAnchor( string attachment ) =>
		Npc.Renderer?.GetAttachmentObject( attachment ) ?? Npc.Renderer?.GameObject;

	/// <summary>Shows a looping effect on one of the model's attachments while a condition holds. Call every frame.</summary>
	/// <param name="effect">The effect that is shown now.</param>
	protected void ShowEffectWhile( bool condition, ref GameObject effect, string name, string attachment )
	{
		if ( Application.IsDedicatedServer ) return;
		var show = condition && Npc.IsValid() && Npc.Health > 0;
		if ( show && !effect.IsValid() ) effect = MountedEffects.Attach( name, GetEffectAnchor( attachment ), MountName );
		else if ( !show && effect.IsValid() ) NpcEffects.Stop( ref effect );
	}
}
