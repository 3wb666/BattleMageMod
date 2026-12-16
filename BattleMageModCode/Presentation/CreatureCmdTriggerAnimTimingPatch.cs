using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(CreatureCmd), "TriggerAnim")]
public static class CreatureCmdTriggerAnimTimingPatch
{
	public static void Prefix(Creature creature, string triggerName, ref float waitTime)
	{
		try
		{
			CombatMotionController.PrepareAttackTiming(creature, triggerName, ref waitTime);
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 同步跳脸攻击时序异常: " + ex);
		}
	}
}
