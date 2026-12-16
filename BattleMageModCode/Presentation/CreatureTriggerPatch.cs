using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NCreature), "SetAnimationTrigger")]
public static class CreatureTriggerPatch
{
	public static void Postfix(NCreature __instance, string trigger)
	{
		AnimatedSprite2D sprite = BattleMageAnim.GetSprite(__instance);
		if (sprite != null)
		{
			BattleMageAnim.HandleTrigger(__instance, sprite, trigger);
		}
	}
}
