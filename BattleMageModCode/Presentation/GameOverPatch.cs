using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NGameOverScreen), "MoveCreaturesToDifferentLayerAndDisableUi")]
public static class GameOverPatch
{
	public static void Postfix(NGameOverScreen __instance)
	{
		if (__instance != null && GodotObject.IsInstanceValid(__instance))
		{
			KeepDeadPoseRecursive(__instance);
		}
	}

	private static void KeepDeadPoseRecursive(Node node)
	{
		foreach (Node child in node.GetChildren(false))
		{
			if (child is NCreature nCreature)
			{
				AnimatedSprite2D sprite = BattleMageAnim.GetSprite(nCreature);
				if (sprite != null)
				{
					Creature entity = nCreature.Entity;
					if (entity != null && entity.IsDead)
					{
						BattleMageAnim.PlayDeath(sprite, instant: true);
					}
				}
			}
			KeepDeadPoseRecursive(child);
		}
	}
}
