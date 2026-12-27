using System;

namespace Source1.Mcv;

/// <summary>
/// Shows the effects that some kinds of zombie have around them all the time, such as the stink of the fat ones and the smoke of the
/// burning one. Also has the effects that other NPCs and attacks send to every machine.
/// </summary>
[Hide]
public sealed class ZombieEffects : ZombieBehaviour
{
	/// <summary>
	/// Each entry is a particle effect and the model's attachment that it goes on, with a space between, such as
	/// "vietnam_zombies_fat_idlestink flag".
	/// </summary>
	[Property] public List<string> AttachedEffects { get; set; } = [];
	readonly List<GameObject> _activeEffects = [];
	Model _attachedTo;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !Npc.IsValid() || Npc.Health <= 0 )
		{
			Enabled = false;
			return;
		}
		if ( Npc.Renderer?.Model is not { IsError: false } model || model == _attachedTo || !Npc.Renderer.Enabled ) return;
		_attachedTo = model;
		StopEffects();
		foreach ( var entry in AttachedEffects )
			if ( entry.Split( ' ' ) is [var name, var attachment]
				&& MountedEffects.Attach( name, GetEffectAnchor( attachment ), MountName ) is { } effect )
				_activeEffects.Add( effect );
	}

	void StopEffects()
	{
		foreach ( var effect in _activeEffects )
			if ( effect.IsValid() ) ITemporaryEffect.DisableLoopingEffects( effect );
		_activeEffects.Clear();
	}

	protected override void OnDisabled() => StopEffects();

	/// <summary>Shows a particle effect and plays a sound on every machine. Either can be null.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void PlayEffect( string mount, string particle, Vector3 position, Rotation rotation, string sound )
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !string.IsNullOrEmpty( particle ) ) MountedEffects.Spawn( particle, new Transform( position, rotation ), mount );
		if ( !string.IsNullOrEmpty( sound ) && Sounds.Sound( sound, mount ) is { } played ) Sound.Play( played, position );
	}

	/// <summary>Covers a player's view with a color. Only shows on that player's machine.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void BlindPlayer( GameObject victim, Color color, float seconds )
	{
		if ( Application.IsDedicatedServer
			|| victim?.GetComponent<PlayerController>() is not { IsValid: true, IsProxy: false } player ) return;
		// Holds for 40% of the time and then fades.
		ScreenFade.Show( player.Scene.Camera, color, seconds * 0.4f, seconds * 0.6f );
	}
}
