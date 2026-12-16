using System;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NEnergyCounter), "_Ready")]
public static class EnergyCounterPatch
{
	private static readonly FieldInfo PlayerField = AccessTools.Field(typeof(NEnergyCounter), "_player");

	public static void Postfix(NEnergyCounter __instance)
	{
		try
		{
			if (__instance == null || !GodotObject.IsInstanceValid(__instance) || (!BattleMageTarget.IsTarget((PlayerField?.GetValue(__instance) as Player)?.Character) && !BattleMageTarget.MatchesName(((object)((Node)__instance).Name).ToString())))
			{
				return;
			}
			Texture2D[] orbLayers = UiAssetBank.GetOrbLayers();
			if (orbLayers == null || orbLayers.Length < 5)
			{
				return;
			}
			Control val = ((Node)__instance).GetNodeOrNull<Control>("%Layers") ?? ((Node)__instance).GetNodeOrNull<Control>("Layers");
			if (val != null && GodotObject.IsInstanceValid(val))
			{
				Control val2 = ((Node)val).GetNodeOrNull<Control>("RotationLayers") ?? ((Node)__instance).GetNodeOrNull<Control>("%RotationLayers");
				SetLayerTex(((Node)val).GetNodeOrNull<TextureRect>("Layer1"), orbLayers[0]);
				if (val2 != null && GodotObject.IsInstanceValid(val2))
				{
					SetLayerTex(((Node)val2).GetNodeOrNull<TextureRect>("Layer2"), orbLayers[1]);
					SetLayerTex(((Node)val2).GetNodeOrNull<TextureRect>("Layer3"), orbLayers[2]);
				}
				SetLayerTex(((Node)val).GetNodeOrNull<TextureRect>("Layer4"), orbLayers[3]);
				SetLayerTex(((Node)val).GetNodeOrNull<TextureRect>("Layer5"), orbLayers[4]);
				GD.Print("[BattleMageMod] 战斗能量球 5 层贴图已替换为战法星辰炫纹球");
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 替换能量球贴图异常: " + ex);
		}
	}

	private static void SetLayerTex(TextureRect rect, Texture2D tex)
	{
		if (rect != null && GodotObject.IsInstanceValid(rect) && tex != null)
		{
			rect.Texture = tex;
		}
	}
}
