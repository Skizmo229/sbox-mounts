using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Something that a kind of zombie does, as a component beside the <see cref="Zombie"/>. Every frame each of them can take over the zombie
/// (<see cref="CreatureBehaviour.Think"/>). They are asked in the order in which they were added, and the claws come last.
/// </summary>
public abstract class ZombieBehaviour : CreatureBehaviour
{
	protected Zombie Zombie => Npc as Zombie;
	protected string Mount => MountContent.Of( GameObject );

	/// <summary>Whether the zombie's hands are busy, so that it can't claw.</summary>
	internal virtual bool HoldsArms => false;
	/// <summary>Whether a hard blow can send the zombie reeling now.</summary>
	internal virtual bool CanStagger => true;
	/// <summary>The speed that the zombie needs now, in inches a second, or null if this part doesn't mind.</summary>
	internal virtual float? Speed => null;

	/// <summary>Ends whatever the zombie was doing, because a blow has sent it reeling.</summary>
	internal virtual void Interrupt() { }
	/// <summary>The claws have hit someone.</summary>
	internal virtual void OnStruck( GameObject victim ) { }
	/// <summary>Adds to the zombie's pose, on every machine, while the zombie stands or walks by itself.</summary>
	internal virtual void Pose( AnimationPlayer player ) { }

	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [];
	protected override void OnConfigure( Model model, ModelSequences sequences ) { }

	/// <summary>The time in a clip at which its event of this name comes, in seconds.</summary>
	/// <param name="otherwise">Where in the clip that is if the clip has no such event, from 0 at its start to 1 at its end.</param>
	protected float Moment( ModelSequences sequences, string clip, string name, float otherwise ) =>
		(sequences.Get( clip )?.Events.FirstOrDefault( e => e.Name == name )?.Cycle ?? otherwise) * Duration( clip, 1 );

	/// <summary>Whether nothing solid is between the zombie's eyes and someone.</summary>
	protected bool CanSee( GameObject target )
	{
		var hit = Scene.Trace.Ray( Npc.EyePosition, Npcs.CapturePoint( target ) ).IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "trigger", "npc", "projectile", "playerclip" ).Run();
		return !hit.Hit || hit.GameObject?.Root == target.Root;
	}

	/// <summary>Everyone alive within a distance of a point whom the zombie sees as an enemy.</summary>
	protected IEnumerable<GameObject> Victims( Vector3 center, float radius )
	{
		var found = new HashSet<GameObject>();
		foreach ( var thing in Scene.FindInPhysics( new Sphere( center, radius ) ) )
		{
			var victim = Characters.Of( thing );
			if ( victim.IsValid() && victim != GameObject && found.Add( victim )
				&& Npcs.HealthOf( victim ) is { Health: > 0 } && Npc.GetDisposition( victim ) == Disposition.Hostile )
				yield return victim;
		}
	}

	/// <summary>The object to hang an effect on: that of an attachment of the model, or the body if there is no such attachment.</summary>
	protected GameObject Anchor( string attachment ) => Npc.Renderer?.GetAttachmentObject( attachment ) ?? Npc.Renderer?.GameObject;
}
