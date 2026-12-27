namespace Source1;

// Volumes that make a sound when a player moves through them, such as bushes.
partial class MapLoader
{
	private sealed class AudioTriggerLoader( string mount ) : PlayerTriggerLoader( PlayerTrigger.Actors.Players )
	{
		protected override PlayerTrigger Create( GameObject trigger, MapEntity entity )
		{
			var audio = trigger.AddComponent<Mcv.AudioTrigger>();
			audio.MountName = mount;
			audio.SoundName = entity.Get( "soundname" );
			audio.MinSpeed = entity.Number( "velocitythreshold" );
			audio.Cooldown = entity.Number( "delay" );
			return audio;
		}
	}
}
