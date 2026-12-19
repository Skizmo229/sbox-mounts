namespace Source1;

static class BulletRules
{
	/// <summary>
	/// The collision rules of a bullet from that game, and what else it goes through. A trace holds eight tags to leave out and
	/// drops any more without a word. The rules fill all eight once <see cref="MapClipRules"/> is on, so only tags given before
	/// them count. Most games give them after, as they always have.
	/// </summary>
	internal static SceneTrace WithBulletRules( this SceneTrace trace, string mount, params string[] passThrough ) =>
		mount is not null && Sandbox.Mounting.Directory.Get( mount ) is SourceGameMount { BulletsReachHitboxes: true }
			? trace.WithoutTags( passThrough ).WithCollisionRules( "bullet" )
			: trace.WithCollisionRules( "bullet" ).WithoutTags( passThrough );
}
