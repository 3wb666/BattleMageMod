using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(AttackCommand), "Execute")]
public static class AttackCommandTargetPatch
{
	private static readonly FieldInfo SingleTargetField = AccessTools.Field(typeof(AttackCommand), "_singleTarget");

	private static readonly FieldInfo HitCountField = AccessTools.Field(typeof(AttackCommand), "_hitCount");

	private static readonly MethodInfo GetPossibleTargetsMethod = AccessTools.Method(typeof(AttackCommand), "GetPossibleTargets", (Type[])null, (Type[])null);

	public static void Prefix(AttackCommand __instance)
	{
		try
		{
			if (!BattleMageTarget.IsTarget(__instance?.Attacker?.Player?.Character))
			{
				return;
			}
			string cardClassName = __instance.ModelSource?.GetType().Name;
			bool isAllEnemies = __instance.IsMultiTargeted && !__instance.IsRandomlyTargeted;
			bool isMultiHit = ((!(HitCountField?.GetValue(__instance) is int num)) ? 1 : num) > 1 || __instance.IsRandomlyTargeted;
			if (!Entry.Config.EnableJumpAttack)
			{
				CombatMotionController.RecordAttackTarget(__instance.Attacker, null, isRandomMulti: false, isAllEnemies, isMultiHit, cardClassName);
			}
			else if (SingleTargetField?.GetValue(__instance) is Creature { IsAlive: not false } creature)
			{
				CombatMotionController.RecordAttackTarget(__instance.Attacker, creature, isRandomMulti: false, isAllEnemies: false, isMultiHit, cardClassName);
			}
			else
			{
				if (!(GetPossibleTargetsMethod?.Invoke(__instance, null) is IEnumerable<Creature> source))
				{
					return;
				}
				List<Creature> list = source.Where((Creature c) => c?.IsAlive ?? false).ToList();
				if (list.Count == 0)
				{
					CombatMotionController.RecordAttackTarget(__instance.Attacker, null, isRandomMulti: false, isAllEnemies, isMultiHit, cardClassName);
					return;
				}
				if (__instance.IsRandomlyTargeted && list.Count > 1)
				{
					CombatMotionController.RecordAttackTarget(__instance.Attacker, null, isRandomMulti: true, isAllEnemies: false, isMultiHit: true, cardClassName);
					return;
				}
				Creature target = list[0];
				NCreature nCreature = NCombatRoom.Instance?.GetCreatureNode(__instance.Attacker);
				AnimatedSprite2D sprite = BattleMageAnim.GetSprite(nCreature);
				float num2 = ((nCreature != null && GodotObject.IsInstanceValid(nCreature)) ? ((Control)nCreature).GlobalPosition.X : 0f);
				float facingSign = CombatMotionController.GetFacingSign(sprite);
				float num3 = float.MaxValue;
				foreach (Creature item in list)
				{
					NCreature nCreature2 = NCombatRoom.Instance?.GetCreatureNode(item);
					if (nCreature2 != null && GodotObject.IsInstanceValid(nCreature2))
					{
						float x;
						if (nCreature2.Hitbox == null || !GodotObject.IsInstanceValid(nCreature2.Hitbox))
						{
							x = ((Control)nCreature2).GlobalPosition.X;
						}
						else
						{
							Rect2 globalRect = nCreature2.Hitbox.GetGlobalRect();
							x = globalRect.GetCenter().X;
						}
						float num4 = x - num2;
						bool flag = (facingSign >= 0f && num4 >= 0f) || (facingSign < 0f && num4 <= 0f);
						float num5 = MathF.Abs(num4) + (flag ? 0f : 100000f);
						if (num5 < num3)
						{
							num3 = num5;
							target = item;
						}
					}
				}
				CombatMotionController.RecordAttackTarget(__instance.Attacker, target, isRandomMulti: false, isAllEnemies, isMultiHit, cardClassName);
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 捕获攻击目标异常: " + ex);
		}
	}
}
