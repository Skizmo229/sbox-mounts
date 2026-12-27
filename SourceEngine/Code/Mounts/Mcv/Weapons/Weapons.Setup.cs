using System;

namespace Source1.Mcv;

/// <summary>What all weapon prefabs and viewmodels get, and how players' bodies hold them.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The prefabs of a weapon and its viewmodel.</summary>
	/// <param name="hold">The pose of the holder's body.</param>
	/// <param name="configure">Sets what is special about this weapon.</param>
	/// <param name="clips">The set of animations that the viewmodel uses.</param>
	IEnumerable<EntityDefinition> MakeSet<T>( Blueprint blueprint, WeaponBucket bucket, string hold, Action<T> configure,
		WeaponViewModel.ClipSets clips = default ) where T : Weapon, new()
	{
		var data = blueprint.Data;
		var parts = EntityPrefab.WeaponSet<T>( Ident, bucket, blueprint.Name, blueprint.Title, data.WorldModel, data.ViewModel, weapon =>
		{
			weapon.DisplayName = blueprint.Title;
			weapon.HoldType = hold;
			weapon.AddComponent<WeaponWeight>().ScriptWeight = data.Mass;
			weapon.AddComponent<WeaponOptions>();
			GetWeaponThumbnail( blueprint ).AddTo( weapon.GameObject );
			configure( weapon );
		}, view => ConfigureView( view, data, clips ) );
		return WithPreview( parts, WeaponPictureLoader.PathOf( blueprint.Name ) );
	}

	/// <summary>Sets the model that the spawn menu shows for a weapon.</summary>
	static IEnumerable<EntityDefinition> WithPreview( IEnumerable<EntityDefinition> parts, string model ) =>
		parts.Select( part => part.Kind == EntityKind.Weapon ? part with { PreviewModel = model } : part );

	static void ConfigureViewKick( Weapon weapon, WeaponScriptData data )
	{
		// Each shot slides the view (see Firearm.KickView) in place of the shared code's recoil. Only rifle grenades and blades also jolt
		// it.
		weapon.RecoilPitch = weapon.RecoilYaw = weapon.PunchRoll = Vector2.Zero;
		weapon.PunchResponse = Source1.Weapon.PunchResponses.AddImpulse;
		data.Shake.ApplyTo( weapon );
	}

	static void ConfigureView( ViewModel model, WeaponScriptData data, WeaponViewModel.ClipSets clips )
	{
		if ( model is not WeaponViewModel view ) return;
		view.WeaponClass = data.ClassName;
		view.UseEmptyReload = true;
		view.Parts = new( data.Parts );
		view.ClipSet = clips;
		// The models' first attachment is for the camera. "muzzle2" is the end of an underbarrel launcher or a silencer.
		var hasSilencer = data.Parts.GetValueOrDefault( "mk22_variants" ) > 0
			&& !data.ClassName.StartsWith( "weapon_dual_", StringComparison.OrdinalIgnoreCase );
		view.MuzzleAttachment = clips == WeaponViewModel.ClipSets.Underbarrel || hasSilencer ? "muzzle2" : "muzzle";
		view.ShellAttachment = "eject";
	}

	/// <summary>How soldiers use launchers and grenades: one shot at a time.</summary>
	static BaseCombatWeapon.NpcUsage ThrowNpcUsage( BaseCombatWeapon.NpcUsage use, float range ) =>
		use with { MinRange = 0, MaxRange = range, BurstMin = 1, BurstMax = 1 };

	/// <summary>The game's guns kill in two or three hits. Soldiers do less damage, as in Counter-Strike, so that fights last.</summary>
	internal override void ApplyWeaponDefaults( BaseCombatWeapon weapon, WeaponSetup setup, string worldModel )
	{
		base.ApplyWeaponDefaults( weapon, setup, worldModel );
		setup.NpcDamageScale = Css.Rules.NpcDamageScale;
	}

	internal override ViewModel AddWeaponViewModel( GameObject root ) => root.AddComponent<WeaponViewModel>();

	internal override string WeaponHoldName( string name, SourceModelWeaponData script ) =>
		HumanWeaponPose.FindHold( script?.PlayerAnimationExtension );

	/// <summary>The M1 Garand and the flamethrowers have a hand bone, but it is nowhere near the grip.</summary>
	internal override bool IgnoresHandBones => true;

	/// <summary>The bones that the poses for this game's weapons move.</summary>
	static readonly string[] ArmBones =
	[
		"spine_2", "clavicle_R", "arm_upper_R", "arm_lower_R", "hand_R", "hold_R", "arm_lower_L", "hand_L", "hold_L"
	];

	// The result for the last body, as this is asked often.
	Model _checkedBody;
	bool _bodyFits;

	/// <summary>The poses are made for the human's skeleton. They fit any body with the same arms.</summary>
	internal override bool SupportsWeaponHolds( Model body )
	{
		if ( body == _checkedBody ) return _bodyFits;
		_checkedBody = body;
		var human = Model.Load( "models/citizen_human/human.vmdl" );
		return _bodyFits = body is { IsError: false } && ArmBones.All( name => HaveSameBone( body, human, name ) );
	}

	internal override bool AnchorsWeaponHold( Model body ) => SupportsWeaponHolds( body );

	/// <summary>Whether two models have a bone in the same place relative to its parent.</summary>
	static bool HaveSameBone( Model one, Model other, string name )
	{
		if ( one.Bones.GetBone( name ) is not { } first || other.Bones.GetBone( name ) is not { } second ) return false;
		return first.LocalTransform.Position.Distance( second.LocalTransform.Position ) < 0.1f
			&& first.LocalTransform.Rotation.Distance( second.LocalTransform.Rotation ) < 1;
	}
}
