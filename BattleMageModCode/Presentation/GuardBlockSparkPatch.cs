using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NBlockSparkVfx), "Create")]
public static class GuardBlockSparkPatch
{
	public static void Postfix(Creature target)
	{
		try
		{
			if (Entry.Config.EnableGuardBlockAnim && BattleMageTarget.IsTarget(target?.Player?.Character))
			{
				NCreature nCreature = NCombatRoom.Instance?.GetCreatureNode(target);
				if (nCreature != null && GodotObject.IsInstanceValid(nCreature))
				{
					CombatMotionController.PlayGuardBlock(nCreature);
				}
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 触发护甲格挡动作异常: " + ex);
		}
	}
}
