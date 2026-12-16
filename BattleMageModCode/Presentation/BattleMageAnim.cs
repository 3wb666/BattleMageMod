using System;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class BattleMageAnim
{
	internal const string SpriteNodeName = "BattleMageVisuals";

	private static readonly StringName MetaFallen = new StringName("bm_fallen");

	private static readonly ActionDeck AttackDeck = new ActionDeck("10_attack_a_thrust", "11_attack_b_sweep", "12_attack_palm_burst", "29_mp_chaser_shot", "30_skill_upper_arc");

	private static readonly ActionDeck MultiHitAttackDeck = new ActionDeck("10_attack_a_thrust", "11_attack_b_sweep", "12_attack_palm_burst", "30_skill_upper_arc");

	private static readonly ActionDeck HeavyAttackDeck = new ActionDeck("17_jump_attack_dive", "18_jump_attack_slam", "21_crouch_attack_c", "28_mp_thunder_spear", "31_mp_chaser_nova");

	private static readonly ActionDeck CastDeck = new ActionDeck("13_cast_chaser_summon", "15_cast_chaser_burst");

	internal static long LastCastTriggerMs { get; private set; }

	internal static AnimatedSprite2D GetSprite(NCreature creature)
	{
		if (creature == null || !GodotObject.IsInstanceValid(creature))
		{
			return null;
		}
		NCreatureVisuals visuals = creature.Visuals;
		if (visuals == null || !GodotObject.IsInstanceValid(visuals))
		{
			return null;
		}
		AnimatedSprite2D nodeOrNull = ((Node)visuals).GetNodeOrNull<AnimatedSprite2D>("BattleMageVisuals");
		if (nodeOrNull == null || !GodotObject.IsInstanceValid(nodeOrNull) || nodeOrNull.SpriteFrames == null)
		{
			return null;
		}
		return nodeOrNull;
	}

	internal static bool IsFallen(AnimatedSprite2D sprite)
	{
		if (sprite != null && GodotObject.IsInstanceValid(sprite))
		{
			return ((GodotObject)sprite).HasMeta(MetaFallen);
		}
		return false;
	}

	internal static void ClearFallen(AnimatedSprite2D sprite)
	{
		if (IsFallen(sprite))
		{
			((GodotObject)sprite).RemoveMeta(MetaFallen);
		}
	}

	internal static void PlayIdle(AnimatedSprite2D sprite)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite) || IsFallen(sprite))
		{
			return;
		}
		SpriteFrames spriteFrames = sprite.SpriteFrames;
		if (spriteFrames != null && spriteFrames.HasAnimation("00_idle_loop"))
		{
			StringName val = new StringName("00_idle_loop");
			if (!(sprite.Animation == val) || !sprite.IsPlaying())
			{
				sprite.Play(val, 1f, false);
			}
		}
	}

	internal static void PlayOneShot(AnimatedSprite2D sprite, string animName)
	{
		PlayOneShotFromFrame(sprite, animName, 0);
	}

	internal static void PlayOneShotFromFrame(AnimatedSprite2D sprite, string animName, int startFrame)
	{
		if (sprite != null && GodotObject.IsInstanceValid(sprite) && !IsFallen(sprite))
		{
			SpriteFrames spriteFrames = sprite.SpriteFrames;
			if (spriteFrames == null || string.IsNullOrEmpty(animName) || !spriteFrames.HasAnimation(animName))
			{
				PlayIdle(sprite);
				return;
			}
			StringName val = new StringName(animName);
			int num = Math.Max(1, spriteFrames.GetFrameCount(val));
			int frame = Math.Clamp(startFrame, 0, num - 1);
			sprite.Stop();
			sprite.Animation = val;
			sprite.Frame = frame;
			sprite.FrameProgress = 0f;
			sprite.Play(val, 1f, false);
		}
	}

	internal static void PlayDeath(AnimatedSprite2D sprite, bool instant)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite))
		{
			return;
		}
		SpriteFrames spriteFrames = sprite.SpriteFrames;
		if (spriteFrames != null && spriteFrames.HasAnimation("die"))
		{
			bool flag = IsFallen(sprite);
			((GodotObject)sprite).SetMeta(MetaFallen, true);
			StringName val = new StringName("die");
			CombatMotionController.SnapHomeImmediate(sprite);
			if (instant)
			{
				sprite.Animation = val;
				sprite.Frame = Math.Max(0, spriteFrames.GetFrameCount(val) - 1);
				sprite.Pause();
			}
			else if (!flag)
			{
				sprite.Stop();
				sprite.Frame = 0;
				sprite.FrameProgress = 0f;
				sprite.Play(val, 1f, false);
			}
		}
	}

	internal static float GetDeathDuration(AnimatedSprite2D sprite)
	{
		SpriteFrames val = ((sprite != null) ? sprite.SpriteFrames : null);
		if (val == null || !val.HasAnimation("die"))
		{
			return 0.85f;
		}
		StringName val2 = new StringName("die");
		double animationSpeed = val.GetAnimationSpeed(val2);
		int frameCount = val.GetFrameCount(val2);
		return Mathf.Clamp((animationSpeed > 0.01) ? ((float)((double)frameCount / animationSpeed)) : 0.85f, 0.35f, 3f);
	}

	internal static string PickAttackAnimation(SpriteFrames frames, bool isHeavy, bool allowRanged29 = true)
	{
		bool randomizeActionVariants = Entry.Config.RandomizeActionVariants;
		if (isHeavy)
		{
			return HeavyAttackDeck.Next(frames, randomizeActionVariants);
		}
		if (!allowRanged29)
		{
			return MultiHitAttackDeck.Next(frames, randomizeActionVariants);
		}
		return AttackDeck.Next(frames, randomizeActionVariants);
	}

	internal static void PlayRandomCast(AnimatedSprite2D sprite, bool playVoice = false)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite) || IsFallen(sprite))
		{
			return;
		}
		SpriteFrames spriteFrames = sprite.SpriteFrames;
		if (spriteFrames != null)
		{
			CombatMotionController.SnapHomeImmediate(sprite);
			string animName = CastDeck.Next(spriteFrames, Entry.Config.RandomizeActionVariants);
			PlayOneShot(sprite, animName);
			ActionSfxBank.TryPlayForAnim(animName, isHeavy: false, isCast: true);
			LastCastTriggerMs = System.Environment.TickCount64;
			if (playVoice)
			{
				VoiceBank.TryPlay("cast");
			}
		}
	}

	internal static void HandleTrigger(NCreature creatureNode, AnimatedSprite2D sprite, string trigger)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite))
		{
			return;
		}
		SpriteFrames spriteFrames = sprite.SpriteFrames;
		if (spriteFrames == null)
		{
			return;
		}
		string text = trigger ?? string.Empty;
		bool randomizeActionVariants = Entry.Config.RandomizeActionVariants;
		switch (text)
		{
		case "Dead":
			PlayDeath(sprite, instant: false);
			VoiceBank.TryPlay("die", 1f, highPriority: true);
			return;
		case "Revive":
			CombatMotionController.SnapHomeImmediate(sprite);
			ClearFallen(sprite);
			PlayIdle(sprite);
			return;
		case "Idle":
		case "Relaxed":
			CombatMotionController.SnapHomeImmediate(sprite);
			PlayIdle(sprite);
			return;
		case "Hit":
			CombatMotionController.PlayTrueHurt(sprite);
			return;
		case "Attack":
			CombatMotionController.HandleAttackTrigger(creatureNode, sprite, text, isHeavy: false);
			return;
		case "heavyAttack":
			CombatMotionController.HandleAttackTrigger(creatureNode, sprite, text, isHeavy: true);
			return;
		case "Cast":
		{
			string text2 = CombatMotionController.TryResolveCardOverrideForCreature(creatureNode?.Entity, spriteFrames);
			if (!string.IsNullOrEmpty(text2) && CombatMotionController.IsSpecialAttackOverrideAnim(text2))
			{
				CombatMotionController.HandleAttackTrigger(creatureNode, sprite, text, isHeavy: false);
				return;
			}
			CombatMotionController.SnapHomeImmediate(sprite);
			string animName = text2 ?? CastDeck.Next(spriteFrames, randomizeActionVariants);
			PlayOneShot(sprite, animName);
			ActionSfxBank.TryPlayForAnim(animName, isHeavy: false, isCast: true);
			LastCastTriggerMs = System.Environment.TickCount64;
			return;
		}
		case "PowerUp":
			PlayRandomCast(sprite, playVoice: true);
			return;
		}
		if (text.IndexOf("heavy", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			CombatMotionController.HandleAttackTrigger(creatureNode, sprite, text, isHeavy: true);
		}
		else if (text.IndexOf("attack", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			CombatMotionController.HandleAttackTrigger(creatureNode, sprite, text, isHeavy: false);
		}
		else if (text.IndexOf("cast", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("power", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			PlayRandomCast(sprite, text.IndexOf("power", StringComparison.OrdinalIgnoreCase) >= 0);
		}
		else if (text.IndexOf("hit", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("hurt", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			CombatMotionController.PlayTrueHurt(sprite);
		}
		else if (text.IndexOf("dead", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("die", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			PlayDeath(sprite, instant: false);
			VoiceBank.TryPlay("die", 1f, highPriority: true);
		}
		else
		{
			CombatMotionController.SnapHomeImmediate(sprite);
			PlayIdle(sprite);
		}
	}

	static BattleMageAnim()
	{
	}
}
