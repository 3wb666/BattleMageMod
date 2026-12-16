using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using BattleMageMod.BattleMageModCode.Cards;

namespace BattleMageMod.BattleMageModCode.Registration;

/// <summary>
/// 使徒化身卡进入卡组时，自动补发一张贝亚娜变身卡。
/// </summary>
[HarmonyPatch]
internal static class ApostleBellatrixObtainPatch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods()
    {
        return typeof(CardPileCmd)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(m => m.Name == nameof(CardPileCmd.Add)
                && m.GetParameters().Length >= 2
                && m.GetParameters()[0].ParameterType == typeof(CardModel)
                && m.GetParameters()[1].ParameterType == typeof(PileType));
    }

    [HarmonyPostfix]
    private static void EnsureBellatrixOnApostleAdded(
        [HarmonyArgument(0)] CardModel card,
        [HarmonyArgument(1)] PileType pileType)
    {
        if (pileType != PileType.Deck || card is not ApostleIncarnation apostle || apostle.Owner == null)
            return;

        bool hasBellatrix = apostle.Owner.Deck.Cards.Any(c => c is BellatrixTransformation);
        if (!hasBellatrix)
        {
            var bellatrixCard = apostle.Owner.RunState.CreateCard(ModelDb.Card<BellatrixTransformation>(), apostle.Owner);
            AddToDeckAsync(bellatrixCard);
        }
    }

    /// <summary>
    /// Harmony Postfix 无法安全地 await 异步方法，这里改为启动一个"永不 fault"的内部任务：
    /// 内部已捕获异常并写日志，因此外层的 fire-and-forget 不会产生未观测 TaskException。
    /// </summary>
    private static void AddToDeckAsync(CardModel card)
    {
        _ = AddToDeckInternalAsync(card);
    }

    private static async Task AddToDeckInternalAsync(CardModel card)
    {
        try
        {
            await CardPileCmd.Add(card, PileType.Deck);
        }
        catch (Exception ex)
        {
            GD.PrintErr("[BattleMageMod] 自动添加贝亚娜变身卡失败: " + ex);
        }
    }
}
