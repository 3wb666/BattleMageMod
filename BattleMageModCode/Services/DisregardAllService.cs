using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using BattleMageMod.BattleMageModCode.Cards;

namespace BattleMageMod.BattleMageModCode.Services;

/// <summary>
/// [R6 #14] T-06《不顾一切》生命上限联动服务。
///
/// 规则：卡组中每有 1 张《不顾一切》，使生命上限减少 10 点。
///
/// 实现逻辑：
/// 1) 以"战斗牌组（手牌 / 抽牌堆 / 弃牌堆）中《不顾一切》的数量 × 10"作为目标扣减值；
/// 2) 记录已经实际扣减的生命上限量（AppliedReduction）；
/// 3) 每次《不顾一切》进出牌堆时重新计算差额：
///    差额为正则补扣（CreatureCmd.LoseMaxHp），差额为负则返还（CreatureCmd.SetMaxHp）；
/// 4) 因此每张《不顾一切》恰好对应 10 点生命上限，被消耗 / 移出战斗牌组后立即返还；
/// 5) 战斗结束时临时牌堆会被销毁，其中的《不顾一切》一并消失，
///    因此在战斗结束回调里把尚未返还的 AppliedReduction 一次性补回，避免生命上限损失残留到后续战斗。
/// </summary>
public static class DisregardAllService
{
    private sealed class State
    {
        /// <summary>当前已经实际扣减的生命上限点数</summary>
        public int AppliedReduction;

        /// <summary>扣减所属的战斗状态，用于识别是否已经进入了新的一场战斗</summary>
        public ICombatState? Combat;
    }

    // 以玩家为维度记录状态：战斗结束回调中玩家可能已无法通过 Creature.CombatState 取到战斗状态
    private static readonly ConditionalWeakTable<Player, State> Table = new();

    private static State Get(Player player) => Table.GetValue(player, _ => new State());

    /// <summary>[R6 #14] 统计玩家战斗牌组（手牌/抽牌堆/弃牌堆）中《不顾一切》的数量</summary>
    public static int CountInCombatPiles(Player player)
    {
        var playerCombatState = player.PlayerCombatState;
        if (playerCombatState == null)
            return 0;

        return playerCombatState.Hand.Cards.Count(c => c is DisregardAll)
             + playerCombatState.DrawPile.Cards.Count(c => c is DisregardAll)
             + playerCombatState.DiscardPile.Cards.Count(c => c is DisregardAll);
    }

    /// <summary>[R6 #14] 重新计算并同步"每张《不顾一切》扣除 10 点生命上限"的联动效果</summary>
    public static async Task SyncMaxHp(PlayerChoiceContext choiceContext, Player player)
    {
        if (CombatManager.Instance.IsOverOrEnding)
            return;

        var combatState = player.Creature.CombatState;
        if (combatState == null)
            return;

        var state = Get(player);

        // 进入新的一场战斗时，上一场战斗若仍有未返还的扣减，先兜底返还
        if (state.Combat != combatState)
        {
            if (state.AppliedReduction > 0)
                await RestoreAsync(player, state);

            state.Combat = combatState;
        }

        int desiredReduction = CountInCombatPiles(player) * 10;
        int delta = desiredReduction - state.AppliedReduction;
        if (delta == 0)
            return;

        if (delta > 0)
        {
            // 补扣生命上限。cardSource 传 null：生命上限损失不计入攻击命中次数
            await CreatureCmd.LoseMaxHp(choiceContext, player.Creature, delta, null);
        }
        else
        {
            // 返还多扣的生命上限。这里用 SetMaxHp 而不是 GainMaxHp，避免额外回血
            await CreatureCmd.SetMaxHp(player.Creature, player.Creature.MaxHp + (-delta));
        }

        state.AppliedReduction = desiredReduction;
    }

    /// <summary>
    /// [R6 #14] 战斗结束时自动返还《不顾一切》临时扣减的生命上限（仅在牌组持有期间生效）。
    /// 注意：战斗结束回调触发时 CombatManager.Instance.IsOverOrEnding 通常已为 true，因此这里不做该判断。
    /// </summary>
    public static async Task RestoreOnCombatEnd(Player player)
    {
        var state = Get(player);
        if (state.AppliedReduction <= 0)
            return;

        await RestoreAsync(player, state);
    }

    /// <summary>[R6 #14] 返还已扣减的生命上限并清零记录（用 SetMaxHp，避免额外回血）</summary>
    private static async Task RestoreAsync(Player player, State state)
    {
        int restoreAmount = state.AppliedReduction;
        state.AppliedReduction = 0;

        await CreatureCmd.SetMaxHp(player.Creature, player.Creature.MaxHp + restoreAmount);
    }
}
