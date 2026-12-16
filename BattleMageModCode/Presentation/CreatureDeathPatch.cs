using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NCreature), "StartDeathAnim")]
public static class CreatureDeathPatch
{
	public static void Postfix(NCreature __instance, ref float __result)
	{
		AnimatedSprite2D sprite = BattleMageAnim.GetSprite(__instance);
		if (sprite != null)
		{
			BattleMageAnim.PlayDeath(sprite, instant: false);
			if (__result <= 0f)
			{
				__result = BattleMageAnim.GetDeathDuration(sprite);
			}
		}
	}
}
