using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BattleMageMod.BattleMageModCode.Powers;

/// <summary>
/// [R7 #10] U-23 炫纹集中的临时集中回收：
/// 本回合结束时回收本次增加的集中；
/// 回收前核对玩家当前的实际集中层数，避免集中被倒扣成负数。
/// </summary>
public class TempFocusDecayPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    // [R7 #10] 内部追踪用能力，不在界面上显示
    protected override bool IsVisibleInternal => false;

    public override async Task AfterSideTurnEndLate(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEndLate(choiceContext, side, participants);
        if (side != Owner.Side)
            return;

        // [R7 #10] 防倒扣保护：实际扣除不超过玩家当前的集中层数
        int currentFocus = (int)Math.Max(0m, Owner.GetPower<FocusPower>()?.Amount ?? 0m);
        int actualDeduct = Math.Min((int)Amount, currentFocus);

        await PowerCmd.Remove(this);

        if (actualDeduct > 0)
        {
            await PowerCmd.Apply<FocusPower>(choiceContext, Owner, -actualDeduct, Owner, null, silent: true);
        }
    }
}

/// <summary>
/// [R7 #11] R-13 属性狂暴：记录数值档位（1 = 基础，2 = 强化）。
/// 之后所有炫纹打出并命中存活目标时，附加对应的额外效果。
/// </summary>
public class ElementalFrenzyPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    /// <summary>[R7 #11] 是否为强化档位（升级后）</summary>
    public bool IsUpgradedTier => Amount >= 2m;
}

/// <summary>
/// [R7 #11] 灼烧：持有者下回合开始时受到层数对应的伤害，随后消耗该 BUFF。
/// （原版没有通用的灼烧状态，这里按 R7 规则新建实现）
/// </summary>
public class ChaserBurnStackPower : BattleMagePower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        await base.BeforeSideTurnStart(choiceContext, side, participants, combatState);

        // [R7 修正] 移除 _armed 延迟标记，保证玩家回合施加后于紧接着的敌方回合开始立即结算伤害并移除
        // Owner 是灼烧的持有者（敌人）：其回合开始时 side == Owner.Side，
        // 因此玩家本回合挂上的灼烧会在紧接着的下一个敌方回合开始时立刻炸血并移除该 BUFF。
        if (side != Owner.Side || Amount <= 0m || !Owner.IsAlive)
            return;

        await CreatureCmd.Damage(
            choiceContext,
            Owner,
            Amount,
            ValueProp.Unpowered,
            Owner,
            cardSource: null,
            cardPlay: null);

        await PowerCmd.Remove(this);
    }
}
