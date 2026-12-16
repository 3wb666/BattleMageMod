using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(Hook), "AfterCardPlayed")]
public static class PowerCardFallbackCastPatch
{
	public static void Postfix(CardPlay cardPlay)
	{
		try
		{
			if (cardPlay?.Card == null || cardPlay.Card.Type != CardType.Power)
			{
				return;
			}
			Creature creature = cardPlay.Card.Owner?.Creature;
			if (BattleMageTarget.IsTarget(creature?.Player?.Character) && System.Environment.TickCount64 - BattleMageAnim.LastCastTriggerMs > 900)
			{
				AnimatedSprite2D sprite = BattleMageAnim.GetSprite(NCombatRoom.Instance?.GetCreatureNode(creature));
				if (sprite != null && !BattleMageAnim.IsFallen(sprite))
				{
					BattleMageAnim.PlayRandomCast(sprite, playVoice: true);
				}
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 能力牌补播施法动作异常: " + ex);
		}
	}
}
