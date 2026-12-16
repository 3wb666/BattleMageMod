using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NMapMarker), "Initialize")]
public static class MapMarkerInitPatch
{
	public static void Postfix(NMapMarker __instance, Player player)
	{
		try
		{
			if (__instance == null || !GodotObject.IsInstanceValid(__instance) || !BattleMageTarget.IsTarget(player?.Character))
			{
				return;
			}
			Texture2D mapMarker = UiAssetBank.GetMapMarker();
			if (mapMarker != null)
			{
				if (__instance != null)
				{
					((TextureRect)__instance).Texture = mapMarker;
				}
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 替换地图标记贴图异常: " + ex);
		}
	}
}
