using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// 商店立绘替换。仅作用于"战法"角色对应的 NMerchantCharacter 节点，
/// 通过 NMerchantRoom 内 _players 与 PlayerVisuals 的同序配对取得真实角色模型判定，
/// 不依赖节点名，因此不会误伤原版铁甲战士。
/// </summary>
[HarmonyPatch(typeof(NMerchantRoom), "AfterRoomIsLoaded")]
public static class MerchantReadyPatch
{
	private const string VisualNodeName = "BattleMageMerchantVisual";

	private static readonly FieldInfo? PlayersField = AccessTools.Field(typeof(NMerchantRoom), "_players");

	public static void Postfix(NMerchantRoom __instance)
	{
		try
		{
			if (__instance == null || !GodotObject.IsInstanceValid(__instance))
			{
				return;
			}
			List<Player>? players = PlayersField?.GetValue(__instance) as List<Player>;
			if (players == null)
			{
				return;
			}
			IReadOnlyList<NMerchantCharacter> visuals = __instance.PlayerVisuals;
			for (int i = 0; i < visuals.Count && i < players.Count; i++)
			{
				if (!BattleMageTarget.IsTarget(players[i].Character))
				{
					continue;
				}
				ApplyMerchantVisual(visuals[i]);
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 替换商店角色异常: " + ex);
		}
	}

	private static void ApplyMerchantVisual(NMerchantCharacter? merchantCharacter)
	{
		if (merchantCharacter == null || !GodotObject.IsInstanceValid(merchantCharacter))
		{
			return;
		}
		Node node = merchantCharacter;
		if (node.GetNodeOrNull<AnimatedSprite2D>(VisualNodeName) != null)
		{
			return;
		}
		SpriteFrames? merchantFrames = UiAssetBank.GetOrBuildMerchantFrames();
		if (merchantFrames == null)
		{
			return;
		}
		CanvasItem? spineSprite = node.GetNodeOrNull<CanvasItem>("SpineSprite");
		if (spineSprite != null && GodotObject.IsInstanceValid(spineSprite))
		{
			spineSprite.Visible = false;
		}
		ModConfig config = Entry.Config;
		bool hasIntro = merchantFrames.HasAnimation(UiAssetBank.MerchantAnimIntro);
		bool hasLoop = merchantFrames.HasAnimation(UiAssetBank.MerchantAnimLoop);
		string animation = hasIntro ? UiAssetBank.MerchantAnimIntro : UiAssetBank.MerchantAnimLoop;
		AnimatedSprite2D sprite = new AnimatedSprite2D
		{
			Name = VisualNodeName,
			SpriteFrames = merchantFrames,
			Animation = new StringName(animation),
			Centered = false,
			Offset = UiAssetBank.MerchantAnchorOffset,
			Position = new Vector2(config.MerchantOffsetX, -25f + config.MerchantOffsetY),
			Scale = new Vector2(config.MerchantScale, config.MerchantScale),
			TextureFilter = CanvasItem.TextureFilterEnum.NearestWithMipmaps
		};
		if (hasIntro && hasLoop)
		{
			sprite.AnimationFinished += () =>
			{
				if (GodotObject.IsInstanceValid(sprite) && sprite.Animation == UiAssetBank.MerchantAnimIntro)
				{
					sprite.Play(new StringName(UiAssetBank.MerchantAnimLoop), 1f, false);
				}
			};
		}
		node.AddChild(sprite, false, Node.InternalMode.Disabled);
		sprite.Play(new StringName(animation), 1f, false);
		GD.Print("[BattleMageMod] 商店角色已替换为战法抛矛扛肩动态立绘");
	}
}
