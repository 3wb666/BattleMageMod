using BattleMageMod.BattleMageModCode.Services;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BattleMageMod.BattleMageModCode.Powers;

/// <summary>火炫纹增益：本场战斗获得1点力量与1点集中，不可叠加（R6）</summary>
public class FireChaserBuffPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;

    // [R6 #24] 火属性炫纹改为"不可叠加"：能力不再按层累计，固定为 1 层
    public override PowerStackType StackType => PowerStackType.None;

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        // [R6 #24] 火属性炫纹：打出后本场战斗获得 1 点力量与 1 点集中。
        // 1) 不可叠加：仅在首次获得该能力时施加；
        // 2) 不再在回合结束时移除（持续整场战斗），因此不再有"每层独立计时3回合"的逻辑。
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner, Amount, Owner, null, silent: true);
        await PowerCmd.Apply<FocusPower>(new ThrowingPlayerChoiceContext(), Owner, Amount, Owner, null, silent: true);
    }
}

/// <summary>自动炫纹能力：每击中敌人1次，随机生成1个元素炫纹（炫纹伤害不触发此效果）</summary>
public class AutoChaserPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (dealer != Owner || target.Side == Owner.Side)
            return;

        // 排除炫纹自身造成的 Unpowered 伤害
        if (!props.HasFlag(ValueProp.Move))
            return;

        Flash();
        for (int i = 0; i < Amount; i++)
        {
            await BattleMageChaserService.ChannelRandomElementalChaser(choiceContext, Owner.Player!);
        }
    }
}

/// <summary>贝亚娜斗神形态：增加最大能量，每回合额外抽牌</summary>
public class BellatrixFormPower : BattleMagePower
{
    private int _drawPerTurn;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _drawPerTurn++;
        return Task.CompletedTask;
    }

    public override decimal ModifyMaxEnergy(Player player, decimal amount)
    {
        if (player != Owner.Player)
            return amount;

        return amount + Amount;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
            return;

        Flash();
        if (_drawPerTurn > 0)
        {
            await CardPileCmd.Draw(choiceContext, _drawPerTurn, player);
        }
    }
}
/// <summary>斗神意志：每击中3次获得临时力量、敏捷与集中，下回合结束时消失</summary>
public class BattleWillPower : BattleMagePower
{
    private sealed class TempStatBatch(int bonus)
    {
        public int Bonus { get; } = bonus;
        public bool NextPlayerTurnStarted { get; set; }
    }

    private int _hitCounter;

    // [R6 #12] 斗神意志升级效果：每击中敌人6次抽1张牌
    private int _drawCounter;
    private bool _upgraded;

    private readonly List<TempStatBatch> _activeBatches = [];

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>[R6 #12] 由《斗神意志》卡牌在打出时传入升级状态</summary>
    public void SetUpgraded(bool upgraded) => _upgraded = upgraded;

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (dealer != Owner || target.Side == Owner.Side)
            return;

        if (!props.HasFlag(ValueProp.Move))
            return;

        _hitCounter++;

        // [R6 #12] 斗神意志升级效果：每击中敌人6次抽1张牌（未升级时不触发）
        if (_upgraded)
        {
            _drawCounter++;
            if (_drawCounter >= 6)
            {
                _drawCounter = 0;
                Flash();
                await CardPileCmd.Draw(choiceContext, 1m, Owner.Player!);
            }
        }

        if (_hitCounter >= 3)
        {
            _hitCounter = 0;
            int bonus = Amount;
            _activeBatches.Add(new TempStatBatch(bonus));
            Flash();

            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, bonus, Owner, null, silent: true);
            await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, bonus, Owner, null, silent: true);
            await PowerCmd.Apply<FocusPower>(choiceContext, Owner, bonus, Owner, null, silent: true);
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature != Owner)
            return;

        // A batch created during the current turn must survive this turn's end.
        // It becomes eligible to expire only after the following player turn starts.
        foreach (TempStatBatch batch in _activeBatches)
        {
            batch.NextPlayerTurnStarted = true;
        }
    }

    public override async Task AfterSideTurnEndLate(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEndLate(choiceContext, side, participants);
        if (side != Owner.Side || _activeBatches.Count == 0)
            return;

        int expiredBonus = 0;
        for (int i = _activeBatches.Count - 1; i >= 0; i--)
        {
            if (_activeBatches[i].NextPlayerTurnStarted)
            {
                expiredBonus += _activeBatches[i].Bonus;
                _activeBatches.RemoveAt(i);
            }
        }

        if (expiredBonus > 0)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, -expiredBonus, Owner, null, silent: true);
            await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, -expiredBonus, Owner, null, silent: true);
            await PowerCmd.Apply<FocusPower>(choiceContext, Owner, -expiredBonus, Owner, null, silent: true);
        }
    }
}
