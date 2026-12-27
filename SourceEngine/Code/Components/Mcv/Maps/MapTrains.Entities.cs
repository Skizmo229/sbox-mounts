namespace Source1;

// The entities of a map that move its scenery, as the loader stores them.
public sealed partial class MapTrains
{
	public enum TrainEntityKind
	{
		/// <summary>path_track</summary>
		PathPoint,
		/// <summary>func_tracktrain</summary>
		Train,
		/// <summary>math_counter</summary>
		Counter,
		/// <summary>logic_timer</summary>
		Timer,
		/// <summary>logic_relay</summary>
		Relay,
		/// <summary>logic_auto</summary>
		MapSpawn,
		/// <summary>ambient_generic</summary>
		Sound
	}

	/// <summary>The input that an output of an entity sends.</summary>
	public sealed class OutputConnection
	{
		public string Output { get; set; }
		public string Target { get; set; }
		public string Input { get; set; }
		/// <summary>If it is empty, the output's own value is sent.</summary>
		public string Parameter { get; set; }
		/// <summary>In seconds.</summary>
		public float Delay { get; set; }
		public bool FiresOnce { get; set; }
	}

	/// <summary>One of the map's entities. Which properties count depends on its kind.</summary>
	public sealed class TrainEntity
	{
		public TrainEntityKind Kind { get; set; }
		public string Name { get; set; }
		public Vector3 Position { get; set; }
		/// <summary>Name of the next point of the path, or of the point that a train starts at.</summary>
		public string NextPoint { get; set; }
		/// <summary>For counters, timers and relays.</summary>
		public bool StartsDisabled { get; set; }
		/// <summary>In inches per second.</summary>
		public float MaxSpeed { get; set; }
		public bool StartsMoving { get; set; }
		public float WheelBase { get; set; }
		public float HeightAbovePath { get; set; }
		/// <summary>Of a counter, which stays between <see cref="Min"/> and <see cref="Max"/> if they differ.</summary>
		public float InitialValue { get; set; }
		public float Min { get; set; }
		public float Max { get; set; }
		/// <summary>Seconds between a timer's outputs.</summary>
		public float Interval { get; set; }
		public string SoundPath { get; set; }
		public List<OutputConnection> Connections { get; set; } = [];
	}

	/// <summary>A prop that a train carries.</summary>
	public sealed class CarriedProp
	{
		public string Name { get; set; }
		/// <summary>The train that carries it at first.</summary>
		public string TrainName { get; set; }
		public Transform InitialTransform { get; set; }
	}
}
