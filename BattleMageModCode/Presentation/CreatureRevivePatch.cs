using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NCreature), "StartReviveAnim")]
public static class CreatureRevivePatch
{
	public static void Postfix(NCreature __instance)
	{
		AnimatedSprite2D sprite = BattleMageAnim.GetSprite(__instance);
		if (sprite != null)
		{
			CombatMotionController.SnapHomeImmediate(sprite);
			BattleMageAnim.ClearFallen(sprite);
			BattleMageAnim.PlayIdle(sprite);
		}
	}
}
