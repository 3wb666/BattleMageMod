using System;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class BattleMageAnim
{
	internal const string SpriteNodeName = "BattleMageVisuals";

	private static readonly StringName MetaFallen = new StringName("bm_fallen");

	private static readonly ActionDeck AttackDeck = new ActionDeck("19A_200", "19A_210", "19A_330");

	private static readonly ActionDeck MultiHitAttackDeck = new ActionDeck("19A_200", "19A_210");

	private static readonly ActionDeck HeavyAttackDeck = new ActionDeck("19A_320", "19A_540", "19A_550");

	private static readonly ActionDeck CastDeck = new ActionDeck("19A_220", "19A_501");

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

	internal static void PlayIdle(AnimatedSprite2D sprite, bool force = false)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite) || IsFallen(sprite))
		{
			return;
		}
		// [R7 #VIS-15] 形态变身动作（19A_500 / 19A_026）播放期间不回待机，避免打断变身演出；
		// force=true 用于动画自然播完后的强制回待机（此时动画已停止，不会被此处的保护挡住）。
		if (!force && VisualFormController.IsFormActionPlaying(sprite))
		{
			return;
		}
		// [R7 #VIS-2] 两级按需加载：开场动画被打断时切回 normal/ 帧集。
		VisualFormController.EnsureNormalFrames(sprite);
		SpriteFrames spriteFrames = sprite.SpriteFrames;
		if (spriteFrames != null && spriteFrames.HasAnimation("19A_000"))
		{
			StringName val = new StringName("19A_000");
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
			// [R7 #VIS-2] 两级按需加载：出牌或受击时立即中断开场动画。
			VisualFormController.EnsureNormalFrames(sprite);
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
		VisualFormController.EnsureNormalFrames(sprite);
        SpriteFrames spriteFrames = sprite.SpriteFrames;
		if (spriteFrames != null && spriteFrames.HasAnimation("19A_082"))
		{
			bool flag = IsFallen(sprite);
			((GodotObject)sprite).SetMeta(MetaFallen, true);
			StringName val = new StringName("19A_082");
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
		if (val == null || !val.HasAnimation("19A_082"))
		{
			return 0.85f;
		}
		StringName val2 = new StringName("19A_082");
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
		// [R7 #VIS-15] 形态变身动作（19A_500 / 19A_026）播放期间不补播施法动作：
		// 能力牌结算完毕后 Hook.AfterCardPlayed 会补播 19A_220/19A_501，若不拦截，
		// 《变身贝亚娜》《使徒化身》的变身动作会被立刻覆盖，19A_500 第 6 帧的特效也永远不会触发。
		if (VisualFormController.IsFormActionPlaying(sprite))
		{
			return;
		}
		VisualFormController.EnsureNormalFrames(sprite);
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
		VisualFormController.EnsureNormalFrames(sprite);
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
			// [R7 #VIS-15] 变身演出期间不播施法动作：否则《变身贝亚娜》《使徒化身》的变身动作会被立刻覆盖。
			if (VisualFormController.IsFormActionPlaying(sprite))
			{
				return;
			}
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
			// [R7 #VIS-15] 变身演出期间不补播能力牌施法动作。
			if (VisualFormController.IsFormActionPlaying(sprite))
			{
				return;
			}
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
			// [R7 #VIS-15] 变身演出期间不补播施法动作。
			if (VisualFormController.IsFormActionPlaying(sprite))
			{
				return;
			}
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
