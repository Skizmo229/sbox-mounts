namespace Source1;

// The volumes that make a sound when a player moves through them, such as bushes.
partial class MapLoader
{
	/// <summary>Loads Military Conflict: Vietnam's trigger_audio.</summary>
	private sealed class AudioTriggerLoader( string mount ) : PlayerTriggerLoader( PlayerTrigger.Actors.Players )
	{
		protected override PlayerTrigger Create( GameObject trigger, MapEntity entity )
		{
			var audio = trigger.AddComponent<Mcv.AudioTrigger>();
			audio.MountName = mount;
			audio.SoundName = entity.Get( "soundname" );
			audio.Threshold = entity.Number( "velocitythreshold" );
			audio.Delay = entity.Number( "delay" );
			return audio;
		}
	}
}
