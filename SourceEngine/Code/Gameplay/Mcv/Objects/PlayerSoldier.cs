using System;

namespace Source1.Mcv;

/// <summary>
/// A player who is dressed as one of the game's soldiers. Their own body stays, unseen, to hold weapons, sit in seats, be hit and fall,
/// and the soldier takes its pose. On the player's object from the first time they dress up, and <see cref="Side"/> is null when they
/// have their own clothes on.
/// </summary>
[Title( "MCV Player Soldier" ), Category( "Military Conflict: Vietnam" ), Icon( "military_tech" )]
public sealed class PlayerSoldier : Component, IUniform, ITeamMember
{
	/// <summary>The army whose soldier they are, by its name in <see cref="Mcv.Army"/>, or null for none.</summary>
	[Sync( SyncFlags.FromHost )] public string Side { get; private set; }
	/// <summary>The soldier's model.</summary>
	[Sync( SyncFlags.FromHost )] public string Face { get; private set; }
	/// <summary>What they have on, as an <see cref="Outfit"/>.</summary>
	[Sync( SyncFlags.FromHost )] public string Clothes { get; private set; }

	internal Army Army => Side is null ? null : Army.Of( Side );
	/// <summary>The soldier that is seen in place of the player's body, once it's there.</summary>
	public SkinnedModelRenderer Body { get; private set; }

	bool IUniform.IsWorn => Army is not null;
	Color IUniform.Dye => _dress.Dye;
	Teams.FlagSide? ITeamMember.Team => Army?.Flag;

	const string Name = "mcv soldier";
	/// <summary>Seconds after which the engine may have to get a soldier ready to draw again, when nobody has seen them for that long.</summary>
	const float Forgotten = 20;
	readonly SoldierDress _dress = new();
	readonly SoldierReadiness _readiness = new();
	string _face;
	SoldierBody _pose;
	bool _drawn;
	RealTimeSince _viewed;

	/// <summary>The one a player is dressed as, or null.</summary>
	internal static PlayerSoldier Of( GameObject player ) => player?.GetComponent<PlayerSoldier>() is { Army: not null } soldier ? soldier : null;

	/// <summary>Dresses a player as a soldier of an army, as far as the game lets one look like that. Runs on the host.</summary>
	internal static void PutOn( PlayerController player, Army army, Look look )
	{
		if ( Wardrobe.Of( army ) is not { } wardrobe ) return;
		var (face, clothes) = wardrobe.Fit( look );
		Set( player, army.Id, face, Json.Serialize( clothes ) );
	}

	/// <summary>Gives a player their own body back. Runs on the host.</summary>
	internal static void TakeOff( PlayerController player ) => Set( player, null, null, null );

	internal static void Set( PlayerController player, string side, string face, string clothes )
	{
		var soldier = player.GetComponent<PlayerSoldier>();
		var fresh = !soldier.IsValid();
		if ( fresh ) soldier = player.AddComponent<PlayerSoldier>();
		(soldier.Side, soldier.Face, soldier.Clothes) = (side, face, clothes);
		if ( fresh ) player.Network.Refresh( soldier );
		PlayerSoldiers.Current?.Remember( player, soldier );
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var player = GetComponent<PlayerController>();
		if ( Army is not { } army || Face is null || !player.IsValid() || !player.Renderer.IsValid() )
		{
			Leave();
			return;
		}
		// Changing the player's own clothes in the menu sweeps away everything that hangs on their body.
		if ( !Body.IsValid() || _face != Face || Body.GameObject.Parent != player.Renderer.GameObject )
		{
			Leave();
			_face = Face;
			Make( player.Renderer );
		}
		_dress.Update( Body, army, Clothes, GasMask.WornBy( GameObject )?.WornModel, merges: false );
	}

	void Make( SkinnedModelRenderer own )
	{
		var go = new GameObject( own.GameObject, false, Name ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		// The Sandbox game gives a ragdoll what the player had on, going by this.
		go.Tags.Add( "clothing" );
		Body = go.AddComponent<SkinnedModelRenderer>();
		Body.UseAnimGraph = false;
		var mounted = go.AddComponent<MountedModel>();
		(mounted.MountName, mounted.ModelPath, mounted.Renderer) = ("mcv", Face, Body);
		go.Enabled = true;
		_drawn = false;
		_readiness.Reset();
	}

	/// <summary>
	/// Moves the soldier along with the player's body. That body is still the one to see until all of the soldier can be drawn, and for good
	/// when it isn't built like a person's.
	/// </summary>
	internal void Pose()
	{
		// Someone who changes a part of what they wear goes on being seen.
		if ( _pose is null && !_dress.IsReady || !Body.IsValid() || GetComponent<PlayerController>() is not { Renderer: { IsValid: true } own } || SoldierPose.Of( own.Model, Body.Model ) is null || !IsDrawn( own ) )
		{
			_pose?.Restore();
			_pose = null;
			if ( Body.IsValid() && Body.SceneModel is { } early ) early.RenderingEnabled = false;
			foreach ( var worn in _dress.Worn )
				if ( worn.IsValid() && worn.SceneModel is { } model ) model.RenderingEnabled = false;
			return;
		}
		if ( _pose?.Own != own || _pose.Soldier != Body )
		{
			_pose?.Restore();
			_pose = new( own, Body );
		}
		_pose.Update( _dress.Worn );
	}

	/// <summary>Whether the engine has the soldier and their clothes ready to draw. Until then there would be a hat and no one under it.</summary>
	bool IsDrawn( SkinnedModelRenderer own )
	{
		if ( InView( own ) )
		{
			if ( _viewed > Forgotten )
			{
				_drawn = false;
				_readiness.Reset();
			}
			_viewed = 0;
		}
		return _drawn || (_drawn = _readiness.Check( Body, _dress.Worn ));
	}

	bool InView( SkinnedModelRenderer own ) => own.SceneModel is { } model && Scene.Camera is { IsValid: true } camera
		&& (IsProxy || GetComponent<PlayerController>().ThirdPerson) && camera.GetFrustum().IsInside( model.Bounds, true );

	void Leave()
	{
		_pose?.Restore();
		_pose = null;
		if ( Body.IsValid() ) Body.GameObject.Destroy();
		Body = null;
		_dress.Clear();
	}

	protected override void OnDisabled() => Leave();

	/// <summary>The soldier on a ragdoll that the Sandbox game made of a player, or null for any other.</summary>
	internal static SoldierBody OfRagdoll( ModelPhysics ragdoll )
	{
		if ( ragdoll.GetComponent<SkinnedModelRenderer>() is not { } own ) return null;
		var parts = ragdoll.GameObject.Children.Select( child => child.GetComponent<SkinnedModelRenderer>() ).Where( part => part.IsValid() ).ToArray();
		var soldier = parts.FirstOrDefault( part => part.GameObject.Name == Name );
		if ( soldier is null ) return null;
		// Whatever has bones by the game's names came off the soldier, and the rest was hidden under them.
		var rest = parts.Where( part => part != soldier ).ToLookup( part => SoldierBody.Fits( part.Model ) );
		return new( own, soldier ) { Worn = [.. rest[true]], Under = [.. rest[false]] };
	}
}

/// <summary>A soldier who is seen in place of another body, alive or as a ragdoll, and takes its pose.</summary>
internal sealed class SoldierBody( SkinnedModelRenderer own, SkinnedModelRenderer soldier )
{
	internal SkinnedModelRenderer Own => own;
	internal SkinnedModelRenderer Soldier => soldier;
	/// <summary>What a ragdoll's soldier has on, and what the body underneath does. The living can change either.</summary>
	internal SkinnedModelRenderer[] Worn { get; init; }
	internal SkinnedModelRenderer[] Under { get; init; }

	readonly Dictionary<SkinnedModelRenderer, ModelRenderer.ShadowRenderType> _hidden = [];
	Transform[] _from = [], _to = [], _part = [];

	/// <summary>Whether a model goes by the bones of the game's soldiers.</summary>
	internal static bool Fits( Model model ) => model?.Bones.AllBones.Any( bone => bone.Name.StartsWith( "ValveBiped.", StringComparison.OrdinalIgnoreCase ) ) == true;

	internal void Update() => Update( Worn );

	internal void Update( IReadOnlyList<SkinnedModelRenderer> worn )
	{
		if ( own.SceneModel is not { } body || !body.IsValid() || soldier.SceneModel is not { } shown || !shown.IsValid() || SoldierPose.Of( own.Model, soldier.Model ) is not { } pose ) return;
		Hide();
		Fit( ref _from, own.Model.Bones.AllBones.Count );
		Fit( ref _to, soldier.Model.Bones.AllBones.Count );
		for ( var i = 0; i < _from.Length; i++ ) _from[i] = body.GetBoneWorldTransform( i );
		pose.Solve( _from, own.WorldScale.x, _to );
		for ( var i = 0; i < _to.Length; i++ ) shown.SetBoneWorldTransform( i, _to[i] );
		// The engine works these out from the bones it posed itself, and would stop drawing a soldier who is somewhere else.
		var bounds = body.Bounds.Grow( 12 );
		shown.Bounds = bounds;
		shown.RenderingEnabled = true;

		foreach ( var item in worn )
		{
			if ( !item.IsValid() || item.SceneModel is not { } model || !model.IsValid() ) continue;
			var bones = item.Model.Bones.AllBones;
			Fit( ref _part, bones.Count );
			foreach ( var bone in bones )
			{
				// A strap or a brim has bones of its own, which hang from the head's.
				var hang = bone.Parent is { } parent ? _part[parent.Index] : _to[0];
				_part[bone.Index] = soldier.Model.Bones.GetBone( bone.Name ) is { } same ? _to[same.Index]
					: hang.ToWorld( bone.Parent is { } from ? from.LocalTransform.ToLocal( bone.LocalTransform ) : bone.LocalTransform );
			}
			for ( var i = 0; i < _part.Length; i++ ) model.SetBoneWorldTransform( i, _part[i] );
			model.Bounds = bounds;
			model.RenderingEnabled = true;
		}

		static void Fit( ref Transform[] poses, int count )
		{
			if ( poses.Length != count ) poses = new Transform[count];
		}
	}

	/// <summary>Everything that belongs to the body underneath goes on working out of sight. What it holds isn't part of it.</summary>
	void Hide()
	{
		Conceal( own );
		foreach ( var part in Under ?? [] )
			if ( part.IsValid() ) Conceal( part );
		if ( Under is not null ) return;
		foreach ( var child in own.GameObject.Children )
			if ( child != soldier.GameObject && child.Tags.Has( "clothing" ) && child.GetComponent<SkinnedModelRenderer>() is { } clothing ) Conceal( clothing );
	}

	void Conceal( SkinnedModelRenderer renderer )
	{
		// It would still cast a shadow, by a copy that the player's own view keeps for that.
		if ( _hidden.TryAdd( renderer, renderer.RenderType ) || renderer.RenderType != ModelRenderer.ShadowRenderType.Off ) renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		if ( renderer.SceneModel is { RenderingEnabled: true } model ) model.RenderingEnabled = false;
	}

	internal void Restore()
	{
		foreach ( var (renderer, shadows) in _hidden )
		{
			if ( !renderer.IsValid() ) continue;
			renderer.RenderType = shadows;
			if ( renderer.SceneModel is { } model ) model.RenderingEnabled = true;
		}
		_hidden.Clear();
	}
}

/// <summary>Moves the soldiers that players are dressed as, those who fell among them, and dresses who comes back from the dead as they were.</summary>
public sealed class PlayerSoldiers : GameObjectSystem<PlayerSoldiers>
{
	readonly Dictionary<Guid, (string Side, string Face, string Clothes)> _dressed = [];
	readonly Dictionary<ModelPhysics, SoldierBody> _ragdolls = [];
	/// <summary>What each of them had on and where they were last. Someone who falls is gone before their ragdoll is seen.</summary>
	readonly Dictionary<PlayerSoldier, (Model Body, Army Army, string Clothes, Vector3 Position, RealTimeSince Since)> _lately = [];
	/// <summary>In seconds.</summary>
	const float Lately = 3;

	// After the engine has posed the bodies, and before anything is drawn.
	public PlayerSoldiers( Scene scene ) : base( scene )
	{
		Listen( Stage.StartUpdate, 0, Return, nameof( PlayerSoldiers ) );
		Listen( Stage.FinishUpdate, 50, Pose, nameof( PlayerSoldiers ) );
	}

	/// <summary>The soldier on a ragdoll, with the face paint and the colour of the uniform that a ragdoll is made without.</summary>
	SoldierBody Fallen( ModelPhysics ragdoll )
	{
		if ( PlayerSoldier.OfRagdoll( ragdoll ) is not { } fallen ) return null;
		var alike = _lately.Values.Where( last => last.Body == fallen.Soldier.Model ).OrderBy( last => last.Position.DistanceSquared( ragdoll.WorldPosition ) ).ToArray();
		if ( alike.Length > 0 ) SoldierDress.Paint( fallen.Soldier, alike[0].Army, alike[0].Clothes );
		return fallen;
	}

	static Guid Key( PlayerController player ) => player.Network.Owner?.Id ?? Guid.Empty;

	internal void Remember( PlayerController player, PlayerSoldier soldier )
	{
		if ( soldier.Side is null ) _dressed.Remove( Key( player ) );
		else _dressed[Key( player )] = (soldier.Side, soldier.Face, soldier.Clothes);
	}

	void Return()
	{
		if ( !Networking.IsHost || !Game.IsPlaying || _dressed.Count == 0 ) return;
		foreach ( var player in Scene.GetAll<PlayerController>().ToArray() )
			if ( !player.GetComponent<PlayerSoldier>( true ).IsValid() && _dressed.TryGetValue( Key( player ), out var worn ) )
				PlayerSoldier.Set( player, worn.Side, worn.Face, worn.Clothes );
	}

	void Pose()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		foreach ( var soldier in Scene.GetAll<PlayerSoldier>() )
		{
			soldier.Pose();
			if ( soldier.Army is { } army && soldier.Clothes is not null && soldier.Body is { IsValid: true, Model: { } body } ) _lately[soldier] = (body, army, soldier.Clothes, soldier.WorldPosition, 0);
		}
		foreach ( var (soldier, last) in _lately )
			if ( last.Since > Lately ) _lately.Remove( soldier );

		foreach ( var fallen in Scene.GetAll<ModelPhysics>() )
			if ( !_ragdolls.ContainsKey( fallen ) ) _ragdolls[fallen] = fallen.Tags.Has( "ragdoll" ) ? Fallen( fallen ) : null;
		foreach ( var (fallen, soldier) in _ragdolls )
		{
			if ( !fallen.IsValid() ) _ragdolls.Remove( fallen );
			else soldier?.Update();
		}
	}
}
