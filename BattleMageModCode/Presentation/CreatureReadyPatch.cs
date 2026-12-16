using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NCreature), "_Ready")]
public static class CreatureReadyPatch
{
	public static void Postfix(NCreature __instance)
	{
		AnimatedSprite2D sprite = BattleMageAnim.GetSprite(__instance);
		if (sprite != null)
		{
			if (__instance.Entity != null && __instance.Entity.IsDead)
			{
				BattleMageAnim.PlayDeath(sprite, instant: true);
				return;
			}
			ActionSfxBank.Refresh();
			CombatMotionController.SnapHomeImmediate(sprite);
			BattleMageAnim.PlayIdle(sprite);
		}
	}
}
