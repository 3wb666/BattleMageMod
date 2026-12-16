using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.RestSite;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NRestSiteCharacter), "FlipX")]
public static class RestSiteFlipPatch
{
	public static void Postfix(NRestSiteCharacter __instance)
	{
		try
		{
			Sprite2D val = ((__instance != null) ? ((Node)__instance).GetNodeOrNull<Sprite2D>("BattleMageRestVisual") : null);
			if (val != null && GodotObject.IsInstanceValid(val))
			{
				val.FlipH = !val.FlipH;
				((Node2D)val).Position = new Vector2(0f - ((Node2D)val).Position.X, ((Node2D)val).Position.Y);
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 营地角色 FlipX 同步异常: " + ex);
		}
	}
}
