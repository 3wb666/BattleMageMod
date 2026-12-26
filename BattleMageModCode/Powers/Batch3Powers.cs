using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Powers;

/// <summary>C-11 魔法盾（回合末检测剩余能量）</summary>
public class MagicShieldPendingPower : BattleMagePower
{
    private bool _grantNextTurnEnergy;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public void MarkPlayed(bool upgraded)
    {
        if (upgraded)
            _grantNextTurnEnergy = true;
    }

    public override async Task AfterSideTurnEndLate(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEndLate(choiceContext, side, participants);
        if (side == Owner.Side)
        {
            int remainingEnergy = Owner.Player?.PlayerCombatState?.Energy ?? 0;
            bool giveEnergy = _grantNextTurnEnergy;
            await PowerCmd.Remove(this);

            if (remainingEnergy > 0)
            {
                // [R6 #2] C-11 魔法盾：回合结束若有剩余能量，减伤由 50% 改为 25%
                // （使用独立的 DamageReductionQuarterPower，R-10 反重力装置仍使用 50% 减伤）
                await PowerCmd.Apply<DamageReductionQuarterPower>(choiceContext, Owner, 1m, Owner, null);
                if (giveEnergy)
                {
                    await PowerCmd.Apply<NextTurnEnergyBonusPower>(choiceContext, Owner, 1m, Owner, null);
                }
            }
        }
    }
}

/// <summary>C-11 魔法盾：受到伤害减少25%（直到下回合开始）（R6）</summary>
public class DamageReductionQuarterPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override decimal ModifyDamageMultiplicative(
            Creature? target,
            decimal amount,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            CardPlay? cardPlay)
    {
        // [R6 #2] 魔法盾减伤效果由 50% 改为 25%（乘 0.75）
        if (target == Owner)
            return 0.75m;
        return base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner || Owner.Side == CombatSide.Enemy)
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>C-11 / U-08 / R-10 受到伤害减少50%（直到下回合开始）</summary>
public class DamageReductionHalfPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override decimal ModifyDamageMultiplicative(
            Creature? target,
            decimal amount,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            CardPlay? cardPlay)
    {
        if (target == Owner)
            return 0.5m;
        return base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
    }
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner || Owner.Side == CombatSide.Enemy)
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>C-11 升级追加：下回合开始获得1点能量</summary>
public class NextTurnEnergyBonusPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner)
        {
            decimal gain = Amount;
            await PowerCmd.Remove(this);
            await PlayerCmd.GainEnergy(gain, player);
        }
    }
}

/// <summary>C-15 受身蹲伏：受生命值伤害后无效本回合后续所有伤害</summary>
public class QuickReboundPower : BattleMagePower
{
    private bool _invulnerableTriggered;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override decimal ModifyDamageMultiplicative(
            Creature? target,
            decimal amount,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            CardPlay? cardPlay)
    {
        if (_invulnerableTriggered && target == Owner)
            return 0m;
        return base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
    }
    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);
        if (target == Owner && result.UnblockedDamage > 0)
        {
            _invulnerableTriggered = true;
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner)
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>C-16 后跳：格挡值保留至下个回合</summary>
public class BackstepBlurPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override bool ShouldClearBlock(Creature creature)
    {
        if (creature == Owner)
            return false;
        return base.ShouldClearBlock(creature);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner)
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>C-18 魔法秀：接下来2个回合，每回合额外抽1/2张牌</summary>
public class MagicFestivalPower : BattleMagePower
{
    private readonly List<(int RemainingTurns, int ExtraDraw)> _entries = [];

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public void InitializeApplication(int turns, int extraDraw)
    {
        _entries.Clear();
        _entries.Add((turns, extraDraw));
    }

    public void AddApplication(int turns, int extraDraw)
    {
        _entries.Add((turns, extraDraw));
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner)
        {
            int totalDraw = _entries.Sum(e => e.ExtraDraw);
            if (totalDraw > 0)
            {
                await CardPileCmd.Draw(choiceContext, totalDraw, player);
            }

            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                var (turns, draw) = _entries[i];
                if (turns <= 1)
                    _entries.RemoveAt(i);
                else
                    _entries[i] = (turns - 1, draw);
            }

            if (_entries.Count == 0)
                await PowerCmd.Remove(this);
            else if (Amount > 1)
                await PowerCmd.Decrement(this);
        }
    }
}

/// <summary>C-20 跃翔：持续1回合，受伤-50%，造成伤害+50%</summary>
public class FlightLeapPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override decimal ModifyDamageMultiplicative(
            Creature? target,
            decimal amount,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            CardPlay? cardPlay)
    {
        decimal mult = 1m;
        if (dealer == Owner)
            mult *= 1.5m;
        if (target == Owner)
            mult *= 0.5m;
        return mult != 1m ? mult : base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
    }
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner)
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>U-11 破招：攻击意图为攻击的敌人时，造成的伤害提高30%</summary>
public class CounterStrikePower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override decimal ModifyDamageMultiplicative(
            Creature? target,
            decimal amount,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            CardPlay? cardPlay)
    {
        // [R6 #28] 破招的伤害加成对炫纹无效：
        // 1) 炫纹伤害使用 ValueProp.Unpowered（不含 Move 标记），本加成本就不会生效；
        // 2) 再显式排除炫纹伤害结算标记，双重保险。
        if (BattleMageChaserService.IsDealingChaserDamage)
            return base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);

        if (dealer == Owner && target != null && target != Owner && props.HasFlag(ValueProp.Move))
        {
            bool isAttacking = target.Monster?.NextMove.Intents.Any(i => i is AttackIntent) ?? false;
            if (isAttacking)
            {
                // [R7 #7] U-11 破招：伤害倍率由 1.5（+50%）改为 1.3（+30%）
                return 1.3m;
            }
        }
        return base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
    }
}

/// <summary>U-16 武器精通：每次造成伤害时，额外造成20%（向上取整）伤害，不递归触发，对炫纹无效（R6/R7）</summary>
public class PoleMasteryPower : BattleMagePower
{
    private bool _isTriggeringExtraHit;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature dealer,
        DamageResult result,
        ValueProp props,
        Creature? target,
        CardModel? cardSource)
    {
        await base.AfterDamageGiven(choiceContext, dealer, result, props, target, cardSource);

        if (_isTriggeringExtraHit || dealer != Owner || target == null || target == Owner || !target.IsAlive)
            return;

        // [R6 #4] 武器精通仅对非炫纹伤害生效：
        // 1) 必须是攻击类伤害（props 含 Move）；
        // 2) 排除炫纹伤害（BattleMageChaserService.IsDealingChaserDamage 标记）。
        if (!props.HasFlag(ValueProp.Move))
            return;
        if (BattleMageChaserService.IsDealingChaserDamage)
            return;

        decimal rawDamage = result.UnblockedDamage + result.BlockedDamage;
        if (rawDamage <= 0m)
            return;

        // [R7 #6] U-16 武器精通：额外伤害比例由 30% 改为 20%
        decimal extraDamage = Math.Ceiling(rawDamage * 0.20m) * Amount;
        if (extraDamage <= 0m)
            return;

        _isTriggeringExtraHit = true;
        try
        {
            // [R6 #4] 额外伤害使用 ValueProp.Unpowered：
            // 不会触发《自动炫纹》（AutoChaserPower 要求 props 含 Move），也不会吃力量加成。
            await CreatureCmd.Damage(
                choiceContext,
                target,
                extraDamage,
                ValueProp.Unpowered,
                Owner,
                cardSource: null,
                cardPlay: null);
        }
        finally
        {
            _isTriggeringExtraHit = false;
        }
    }
}

/// <summary>R-07 湮灭黑洞：受伤+20%/40%，受单体伤害时等额传导给其他有黑洞debuff的单位</summary>
public class BlackHoleDebuffPower : BattleMagePower
{
    private static bool _isPropagating;
    private int _bonusPercent = 20;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public void Configure(int bonusPercent)
    {
        _bonusPercent = Math.Max(_bonusPercent, bonusPercent);
    }

    public override decimal ModifyDamageMultiplicative(
            Creature? target,
            decimal amount,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            CardPlay? cardPlay)
    {
        if (target == Owner)
            return 1m + (_bonusPercent / 100m);
        return base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
    }
    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);

        bool isSingleTarget = cardSource == null ||
            cardSource.TargetType is TargetType.AnyEnemy or TargetType.RandomEnemy;

        if (_isPropagating || target != Owner || !isSingleTarget)
            return;

        decimal dealt = result.UnblockedDamage + result.BlockedDamage;
        if (dealt <= 0m)
            return;

        var otherBlackHoleEnemies = CombatState.Enemies
            .Where(e => e.IsAlive && e != Owner && e.HasPower<BlackHoleDebuffPower>())
            .ToList();

        if (otherBlackHoleEnemies.Count == 0)
            return;

        _isPropagating = true;
        try
        {
            await CreatureCmd.Damage(
                choiceContext,
                otherBlackHoleEnemies,
                dealt,
                ValueProp.Unpowered,
                dealer ?? Owner,
                cardSource: null,
                cardPlay: null);
        }
        finally
        {
            _isPropagating = false;
        }
    }

    public override async Task AfterSideTurnEndLate(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEndLate(choiceContext, side, participants);
        if (side == Owner.Side)
        {
            if (Amount <= 1)
                await PowerCmd.Remove(this);
            else
                await PowerCmd.Decrement(this);
        }
    }
}

/// <summary>R-08 / R-10 眩晕状态标记（回合结束清除）</summary>
public class StunnedThisTurnPower : BattleMagePower
{
    public override PowerType Type => PowerType.Debuff;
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