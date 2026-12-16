using System;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// 卡牌拖尾特效替换。以拖尾跟随的卡牌归属角色（CardModel.Owner.Character）判定目标，
/// 不依赖节点名，因此不会误伤原版铁甲战士的拖尾。
/// </summary>
[HarmonyPatch(typeof(NCardTrailVfx), "_Ready")]
public static class CardTrailVfxPatch
{
	private static readonly FieldInfo? NodeToFollowField = AccessTools.Field(typeof(NCardTrailVfx), "_nodeToFollow");

	private static Gradient? _chaserStarRamp;

	private static Gradient? _starSparkRamp;

	private static Gradient GetChaserStarRamp()
	{
		if (_chaserStarRamp == null || !GodotObject.IsInstanceValid(_chaserStarRamp))
		{
			Gradient gradient = new Gradient();
			gradient.Offsets = new float[4] { 0f, 0.35f, 0.72f, 1f };
			gradient.Colors = new Color[4]
			{
				new Color(1f, 0.9f, 0.42f, 1f),
				new Color(1f, 0.28f, 0.62f, 0.85f),
				new Color(0.58f, 0.34f, 1f, 0.55f),
				new Color(0.45f, 0.72f, 1f, 0f)
			};
			_chaserStarRamp = gradient;
		}
		return _chaserStarRamp;
	}

	private static Gradient GetStarSparkRamp()
	{
		if (_starSparkRamp == null || !GodotObject.IsInstanceValid(_starSparkRamp))
		{
			Gradient gradient = new Gradient();
			gradient.Offsets = new float[3] { 0f, 0.45f, 1f };
			gradient.Colors = new Color[3]
			{
				new Color(1f, 0.98f, 0.88f, 1f),
				new Color(0.58f, 0.88f, 1f, 0.85f),
				new Color(0.85f, 0.45f, 1f, 0f)
			};
			_starSparkRamp = gradient;
		}
		return _starSparkRamp;
	}

	public static void Postfix(NCardTrailVfx __instance)
	{
		try
		{
			if (__instance == null || !GodotObject.IsInstanceValid(__instance))
			{
				return;
			}
			if (!BattleMageTarget.IsTarget(ResolveOwnerCharacter(__instance)))
			{
				return;
			}
			Node node = __instance;
			Line2D? outerTrail = node.GetNodeOrNull<Line2D>("Trails/OuterTrail");
			if (outerTrail != null && GodotObject.IsInstanceValid(outerTrail))
			{
				outerTrail.Modulate = new Color(1f, 0.16f, 0.52f, 0.84f);
			}
			Line2D? innerTrail = node.GetNodeOrNull<Line2D>("Trails/InnerTrail");
			if (innerTrail != null && GodotObject.IsInstanceValid(innerTrail))
			{
				innerTrail.Modulate = new Color(0.56f, 0.9f, 1f, 0.78f);
			}
			CpuParticles2D? bigSparks = node.GetNodeOrNull<CpuParticles2D>("Sprites/BigSparks");
			Texture2D? trailChaserStar = UiAssetBank.GetTrailChaserStar();
			if (bigSparks != null && GodotObject.IsInstanceValid(bigSparks))
			{
				if (trailChaserStar != null)
				{
					bigSparks.Texture = trailChaserStar;
					bigSparks.ScaleAmountMin = 0.18f;
					bigSparks.ScaleAmountMax = 0.48f;
				}
				bigSparks.ColorRamp = GetChaserStarRamp();
			}
			CpuParticles2D? littleSparks = node.GetNodeOrNull<CpuParticles2D>("Sprites/LittleSparks");
			Texture2D? trailStarSpark = UiAssetBank.GetTrailStarSpark();
			if (littleSparks != null && GodotObject.IsInstanceValid(littleSparks))
			{
				if (trailStarSpark != null)
				{
					littleSparks.Texture = trailStarSpark;
					littleSparks.ScaleAmountMin = 0.18f;
					littleSparks.ScaleAmountMax = 0.45f;
				}
				littleSparks.ColorRamp = GetStarSparkRamp();
			}
			Sprite2D? sprite2 = node.GetNodeOrNull<Sprite2D>("Sprites/Sprite2D2");
			if (sprite2 != null && GodotObject.IsInstanceValid(sprite2))
			{
				sprite2.Modulate = new Color(1f, 0.22f, 0.55f, 0.78f);
			}
			Sprite2D? sprite3 = node.GetNodeOrNull<Sprite2D>("Sprites/Sprite2D3");
			if (sprite3 != null && GodotObject.IsInstanceValid(sprite3))
			{
				sprite3.Modulate = new Color(1f, 0.84f, 0.36f, 0.58f);
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 替换卡牌拖尾特效异常: " + ex);
		}
	}

	private static CharacterModel? ResolveOwnerCharacter(NCardTrailVfx trail)
	{
		Control? card = NodeToFollowField?.GetValue(trail) as Control;
		if (card is not NCard nCard)
		{
			return null;
		}
		CardModel? model = nCard.Model;
		Player? owner = model?.Owner;
		return owner?.Character;
	}
}
