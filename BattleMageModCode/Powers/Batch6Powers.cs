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

    // [R7 #11] 记录是否已经历过一次持有者回合开始，用于实现“下回合开始才触发”
    private bool _armed;

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        await base.BeforeSideTurnStart(choiceContext, side, participants, combatState);

        if (side != Owner.Side || !Owner.IsAlive)
            return;

        // [R7 #11] 施加后紧接着的这一次持有者回合开始不触发，下一次（目标的下回合）才触发灼烧
        if (!_armed)
        {
            _armed = true;
            return;
        }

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
