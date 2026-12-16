using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(SurroundedPower), "FlipScale", new Type[] { typeof(Node2D) })]
public static class SurroundedFlipScalePatch
{
	public static void Postfix(SurroundedPower __instance, Node2D body)
	{
		try
		{
			AnimatedSprite2D val = null;
			if (body != null && GodotObject.IsInstanceValid(body) && ((Node)body).GetParent() is NCreatureVisuals nCreatureVisuals && GodotObject.IsInstanceValid(nCreatureVisuals))
			{
				val = ((Node)nCreatureVisuals).GetNodeOrNull<AnimatedSprite2D>("BattleMageVisuals");
			}
			if (val == null && BattleMageTarget.IsTarget(__instance?.Owner?.Player?.Character))
			{
				val = BattleMageAnim.GetSprite(NCombatRoom.Instance?.GetCreatureNode(__instance.Owner));
			}
			if (val != null && GodotObject.IsInstanceValid(val))
			{
				CombatMotionController.SyncFacing(val);
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 同步夹击转向朝向异常: " + ex);
		}
	}
}
