using System;

namespace Source1.Mcv;

/// <summary>
/// Shows the effects that some kinds of zombie have around them all the time, such as the stink of the fat ones and the smoke of the
/// burning one. Also has the effects that the other parts share.
/// </summary>
[Hide]
public sealed class ZombieEffects : ZombieBehaviour
{
	/// <summary>
	/// The name of a particle effect and the attachment of the model that it goes on, with a space between, such as
	/// "vietnam_zombies_fat_idlestink flag".
	/// </summary>
	[Property] public List<string> Worn { get; set; } = [];
	/// <summary>The effects that are shown now.</summary>
	readonly List<GameObject> _shown = [];
	/// <summary>The body that the effects were attached to.</summary>
	Model _dressed;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !Npc.IsValid() || Npc.Health <= 0 )
		{
			Enabled = false;
			return;
		}
		if ( Npc.Renderer?.Model is not { IsError: false } model || model == _dressed || !Npc.Renderer.Enabled ) return;
		_dressed = model;
		Stop();
		foreach ( var worn in Worn )
			if ( worn.Split( ' ' ) is [var name, var place] && MountedEffects.Attach( name, Anchor( place ), Mount ) is { } effect )
				_shown.Add( effect );
	}

	/// <summary>Lets the effects end by themselves.</summary>
	void Stop()
	{
		foreach ( var effect in _shown )
			if ( effect.IsValid() ) ITemporaryEffect.DisableLoopingEffects( effect );
		_shown.Clear();
	}

	protected override void OnDisabled() => Stop();

	/// <summary>Shows a particle effect and plays a sound at a place, on every machine. Either can be null.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void Burst( string mount, string particle, Vector3 position, Rotation rotation, string sound )
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !string.IsNullOrEmpty( particle ) ) MountedEffects.Spawn( particle, new Transform( position, rotation ), mount );
		if ( !string.IsNullOrEmpty( sound ) && Sounds.Sound( sound, mount ) is { } played ) Sound.Play( played, position );
	}

	/// <summary>Covers the view of a player with a color, on that player's machine only.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void Blind( GameObject victim, Color color, float seconds )
	{
		if ( Application.IsDedicatedServer
			|| victim?.GetComponent<PlayerController>() is not { IsValid: true, IsProxy: false } player ) return;
		// The color stays for 40% of the time and then fades.
		ScreenFade.Show( player.Scene.Camera, color, seconds * 0.4f, seconds * 0.6f );
	}

	/// <summary>
	/// Lets go of an effect whose object is about to be destroyed. What the effect has let out so far thins out by itself.
	/// </summary>
	/// <param name="seconds">How long the effect takes to thin out.</param>
	internal static void Linger( GameObject effect, float seconds )
	{
		if ( !effect.IsValid() ) return;
		effect.SetParent( null, true );
		ITemporaryEffect.DisableLoopingEffects( effect );
		effect.AddComponent<TemporaryEffect>().DestroyAfterSeconds = seconds;
	}
}
