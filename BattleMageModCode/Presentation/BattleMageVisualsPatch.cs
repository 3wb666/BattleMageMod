using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// 战斗形态外观替换：把角色本体的 %Visuals 隐藏，换成战法的序列帧动画。
/// 目标判定基于角色模型（BattleMageTarget.IsTarget），因此不会影响原版其他角色。
/// </summary>
[HarmonyPatch(typeof(Creature), "CreateVisuals")]
public static class BattleMageVisualsPatch
{
	public static void Postfix(Creature __instance, NCreatureVisuals __result)
	{
		try
		{
			if (__result == null
				|| !GodotObject.IsInstanceValid(__result)
				|| !BattleMageTarget.IsTarget(__instance?.Player?.Character)
				|| __result.GetNodeOrNull<AnimatedSprite2D>("BattleMageVisuals") != null)
			{
				return;
			}
			SpriteFrames? spriteFrames = SpriteBank.GetOrBuildSpriteFrames();
			if (spriteFrames == null)
			{
				return;
			}
			CanvasItem? visuals = __result.GetNodeOrNull<CanvasItem>("%Visuals");
			if (visuals != null && GodotObject.IsInstanceValid(visuals))
			{
				visuals.Visible = false;
			}
			ModConfig config = Entry.Config;
			AnimatedSprite2D sprite = new AnimatedSprite2D
			{
				Name = "BattleMageVisuals",
				SpriteFrames = spriteFrames,
				Animation = new StringName("00_idle_loop"),
				Centered = false,
				Offset = SpriteBank.AnchorOffset,
				Position = new Vector2(config.OffsetX, config.OffsetY),
				Scale = new Vector2(config.Scale, config.Scale),
				TextureFilter = CanvasItem.TextureFilterEnum.NearestWithMipmaps
			};
			sprite.AnimationFinished += () =>
			{
				if (GodotObject.IsInstanceValid(sprite) && sprite.SpriteFrames != null)
				{
					StringName animation = sprite.Animation;
					if (animation != "die"
						&& !BattleMageAnim.IsFallen(sprite)
						&& !CombatMotionController.OnAnimationFinished(sprite)
						&& !sprite.SpriteFrames.GetAnimationLoop(animation))
					{
						BattleMageAnim.PlayIdle(sprite);
					}
				}
			};
			__result.AddChild(sprite, false, Node.InternalMode.Disabled);
			sprite.Play(new StringName("00_idle_loop"), 1f, false);
			GD.Print("[BattleMageMod] 战斗法师序列帧视觉已启用");
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 替换战斗法师视觉时发生异常: " + ex);
		}
	}
}
