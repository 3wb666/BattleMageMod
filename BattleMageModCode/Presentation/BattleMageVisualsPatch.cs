using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// 战斗形态外观替换：把角色本体的 %Visuals 隐藏，换成 Godot 4 图集驱动的序列帧动画。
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
			SpriteFrames? spriteFrames = SpriteBank.GetNormalFrames();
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
				Animation = new StringName(SpriteBank.AnimIdle),
				Centered = false,
				// [R7 #VIS-5] 显示偏移：直接取自 atlas_meta.json 的 offset_centered_false。
				Offset = SpriteBank.AnchorOffset,
				Position = new Vector2(config.OffsetX, config.OffsetY),
				// [R7 #VIS-8] 皮肤切换：显示比例严格 1.0（图集已按参考图等比缩放）。
				Scale = new Vector2(config.Scale, config.Scale),
				// [R7 #VIS-13] 图集页关闭 Mipmap；严禁开启 Repeat UV，防止描边 Shader 采样串色。
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				TextureRepeat = CanvasItem.TextureRepeatEnum.Disabled
			};
			sprite.AnimationFinished += () =>
			{
				if (GodotObject.IsInstanceValid(sprite) && sprite.SpriteFrames != null)
				{
					if (VisualFormController.FinishIntro(sprite)) return;
                StringName animation = sprite.Animation;
					if (animation != SpriteBank.AnimDie
						&& !BattleMageAnim.IsFallen(sprite)
						&& !CombatMotionController.OnAnimationFinished(sprite)
						&& !sprite.SpriteFrames.GetAnimationLoop(animation))
					{
						// [R7 #VIS-15] 动画播完后强制回待机（force 绕过变身动作保护，避免卡在末帧）。
						BattleMageAnim.PlayIdle(sprite, force: true);
					}
				}
			};
			__result.AddChild(sprite, false, Node.InternalMode.Disabled);
			sprite.Play(new StringName(SpriteBank.AnimIdle), 1f, false);
			// [R7 #VIS-12] 三态互斥：绑定帧变化监听并按当前能力同步形态。
			VisualFormController.Attach(sprite);
			VisualFormController.SyncVisualForm(sprite);
			// [R7 #VIS-2] 开场动画：仅 color01 提供，战斗开始播放一次。
			Callable.From(() => VisualFormController.TryPlayIntro(sprite)).CallDeferred();
			GD.Print("[BattleMageMod] 战斗法师序列帧视觉已启用");
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 替换战斗法师视觉时发生异常: " + ex);
		}
	}
}