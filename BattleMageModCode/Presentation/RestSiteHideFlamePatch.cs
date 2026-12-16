using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.RestSite;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NRestSiteCharacter), "HideFlameGlow")]
public static class RestSiteHideFlamePatch
{
	public static void Postfix(NRestSiteCharacter __instance)
	{
		try
		{
			Sprite2D val = ((__instance != null) ? ((Node)__instance).GetNodeOrNull<Sprite2D>("BattleMageRestVisual") : null);
			if (val == null || !GodotObject.IsInstanceValid(val))
			{
				return;
			}
			ulong instanceId = ((GodotObject)val).GetInstanceId();
			if (RestSiteReadyPatch.FlameTweens.TryGetValue(instanceId, out var value))
			{
				if (value != null && GodotObject.IsInstanceValid(value))
				{
					value.Kill();
				}
				RestSiteReadyPatch.FlameTweens.Remove(instanceId);
			}
			((Node)val).CreateTween().TweenProperty(val, "modulate", new Color(0.86f, 0.89f, 0.96f, 1f), 0.6);
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 营地熄火同步异常: " + ex);
		}
	}
}
