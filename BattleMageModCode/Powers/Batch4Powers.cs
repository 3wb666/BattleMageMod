using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.ValueProps;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BattleMageMod.BattleMageModCode.Cards;
using BattleMageMod.BattleMageModCode.Presentation;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Powers;

/// <summary>追踪贝亚娜变身状态与本回合累计击中次数（供 R-04 使徒化身判定前置条件与15次零费）</summary>
public static class ApostleTransformationTracker
{
    private sealed class State
    {
        public bool BellatrixActive;
        public int HitsThisTurn;
    }

    private static readonly ConditionalWeakTable<ICombatState, State> Table = new();

    private static State Get(ICombatState? combat) =>
        combat == null ? new State() : Table.GetValue(combat, _ => new State());

    public static void MarkBellatrixTransformed(ICombatState? combat) =>
        Get(combat).BellatrixActive = true;

    public static bool HasTransformedBellatrix(ICombatState? combat) =>
        Get(combat).BellatrixActive;

    public static void RecordHit(ICombatState? combat) =>
        Get(combat).HitsThisTurn++;

    public static int GetHitsThisTurn(ICombatState? combat) =>
        Get(combat).HitsThisTurn;

    public static void ResetTurnHits(ICombatState? combat) =>
        Get(combat).HitsThisTurn = 0;

    public static async Task ClearTransformations(ICombatState? combat, Player player)
    {
        Get(combat).BellatrixActive = false;
        // 若存在贝亚娜形态持续能力，一并移除。
        // 必须 await：PowerCmd.Remove 内部的 CustomScaledWait 与 AfterRemoved 钩子在异步尾巴上执行，
        // 不等待会让异常变成未观测 TaskException，并在后续流程中与移除收尾交错。
        var bellatrixPowers = player.Creature.Powers
            .Where(p => p.GetType().Name.Contains("Bellatrix", StringComparison.OrdinalIgnoreCase))
            .ToList();
        foreach (var p in bellatrixPowers)
        {
            await PowerCmd.Remove(p);
        }
    }
}

/// <summary>R-04 使徒化身形态：最大能量+2，受到的所有伤害减少20%（升级后30%）（R6）</summary>
public class ApostleIncarnationPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        // [R7 #VIS-12] 三态互斥：使徒化身生效时立刻切到觉醒帧集（awakened/ 按需载入）。
        VisualFormController.NotifyFormChanged(Owner);
        return base.AfterApplied(applier, cardSource);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        // [R7 #VIS-12] 三态互斥：解除变身时回到普通形态并释放 awakened/。
        VisualFormController.NotifyFormChanged(oldOwner);
        return base.AfterRemoved(oldOwner);
    }

    public override decimal ModifyMaxEnergy(Player player, decimal amount)
    {
        if (player != Owner.Player)
            return amount;

        return amount + 2m;
    }

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        // [R6 #15] 使徒化身减伤由固定 30% 改为：未升级 20%（系数 0.8）/ 升级后 30%（系数 0.7）。
        // 减伤百分比由施加时的能力层数（Amount）带入，这里按百分比换算为乘区系数。
        if (target == Owner)
            return 1m - (Amount / 100m);
        return base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature != Owner)
            return;

        var owner = Owner.Player!;
        if (owner == null)
            return;

        // [R6 #14 / T-06] 使徒化身期间，每回合开始生成 1 张状态牌《不顾一切》并加入手牌
        var disregardAll = CombatState!.CreateCard<DisregardAll>(owner);
        await CardPileCmd.AddGeneratedCardToCombat(disregardAll, PileType.Hand, owner);

        // [R6 #14] 《不顾一切》进入战斗牌组后，同步扣减玩家最大生命值（每张 10 点）
        await DisregardAllService.SyncMaxHp(choiceContext, owner);
    }
}

/// <summary>专属药水2《使徒能量》：本回合使徒化身无视前置条件且费用为0</summary>
public class ApostleFreeCastPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override async Task AfterSideTurnEndLate(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEndLate(choiceContext, side, participants);
        if (side == Owner.Side)
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>U-13 复活药水：濒死时免死，回复25%最大生命值，获得1点能量并抽1张牌</summary>
public class ResurrectionPotionPower : BattleMagePower
{
    private bool _triggered;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override bool ShouldDie(Creature creature)
    {
        return creature != Owner || _triggered;
    }

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Owner || _triggered)
            return;

        _triggered = true;
        var player = Owner.Player;
        await PowerCmd.Remove(this);

        decimal healAmount = Math.Max(1m, Math.Ceiling(Owner.MaxHp * 0.25m));
        await CreatureCmd.Heal(Owner, healAmount);

        if (player != null)
        {
            await PlayerCmd.GainEnergy(1m, player);
            await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), 1m, player);
        }
    }
}

/// <summary>R-11 复活币：濒死时免死，回复100%最大生命值，获得3点能量并抽5张牌，并从打出者卡组移除该牌</summary>
public class ResurrectionCoinPower : BattleMagePower
{
    private bool _triggered;
    private CardModel? _sourceCard;
    private Player? _cardOwner;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public void BindSourceCard(CardModel card, Player cardOwner)
    {
        _sourceCard = card;
        _cardOwner = cardOwner;
    }

    public override bool ShouldDie(Creature creature)
    {
        return creature != Owner || _triggered;
    }

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Owner || _triggered)
            return;

        _triggered = true;
        var targetPlayer = Owner.Player;
        await PowerCmd.Remove(this);

        await CreatureCmd.Heal(Owner, Owner.MaxHp);

        if (targetPlayer != null)
        {
            await PlayerCmd.GainEnergy(3m, targetPlayer);
            await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), 5m, targetPlayer);
        }

        var deckOwner = _cardOwner ?? targetPlayer;
        if (_sourceCard != null && deckOwner != null)
        {
            var deckCopy = deckOwner.Deck.Cards
                .FirstOrDefault(c => c.Id == _sourceCard.Id);
            if (deckCopy != null)
            {
                await CardPileCmd.RemoveFromDeck(deckCopy);
            }
        }
    }
}

/// <summary>
/// U-19 刷深渊标记：击杀后战斗结束掉落判定：
/// 50%概率获得20金币，30%概率获得1个普通遗物，15%概率获得1个稀有遗物，5%概率获得500金币
/// </summary>
public class AbyssTargetPower : BattleMagePower
{
    private bool _rewardGranted;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.None;

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);

        if (_rewardGranted || target != Owner || Owner.IsAlive)
            return;

        _rewardGranted = true;

        var player = CombatState.Players.FirstOrDefault();
        if (player == null)
            return;

        float roll = Rng.Chaotic.NextFloat(0f, 1f);
        if (roll < 0.50f)
        {
            await PlayerCmd.GainGold(20, player);
        }
        else if (roll < 0.80f)
        {
            await RelicCmd.Obtain(RelicFactory.PullNextRelicFromFront(player, RelicRarity.Common).ToMutable(), player);
        }
        else if (roll < 0.95f)
        {
            await RelicCmd.Obtain(RelicFactory.PullNextRelicFromFront(player, RelicRarity.Rare).ToMutable(), player);
        }
        else
        {
            await PlayerCmd.GainGold(500, player);
        }
    }
}