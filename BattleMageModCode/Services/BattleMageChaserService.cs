using System;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Orbs;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Cards;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Powers;

namespace BattleMageMod.BattleMageModCode.Services;

public static class BattleMageChaserService
{
    public static Func<PlayerChoiceContext, Player, OrbModel, Task>? OnChaserLaunched;

    /// <summary>
    /// 设置或扩充玩家的炫纹槽位上限（突破原版10槽上限，支持7/9/11槽）。
    /// </summary>
    public static void EnsureSlotCapacity(Player player, int targetCapacity)
    {
        if (CombatManager.Instance.IsOverOrEnding)
            return;

        OrbQueue orbQueue = player.PlayerCombatState.OrbQueue;
        int diff = targetCapacity - orbQueue.Capacity;
        if (diff > 0)
        {
            orbQueue.AddCapacity(diff);
            NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.OrbManager?.AddSlotAnim(diff);
        }
    }

    public static void AddSlotCapacity(Player player, int amount)
    {
        if (CombatManager.Instance.IsOverOrEnding || amount <= 0)
            return;

        OrbQueue orbQueue = player.PlayerCombatState.OrbQueue;
        orbQueue.AddCapacity(amount);
        NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.OrbManager?.AddSlotAnim(amount);
    }

    /// <summary>
    /// 收回玩家的炫纹槽位（解除使徒化身等临时扩充的槽位上限）。
    /// </summary>
    public static void RemoveSlotCapacity(Player player, int amount)
    {
        if (CombatManager.Instance.IsOverOrEnding || amount <= 0)
            return;

        OrbCmd.RemoveSlots(player, amount);
    }

    /// <summary>
    /// 生成一个炫纹。如果槽位已满，静默移除最早生成的炫纹（不触发打出/激发效果）。
    /// </summary>
    public static async Task ChannelChaser<T>(PlayerChoiceContext choiceContext, Player player) where T : OrbModel
    {
        if (CombatManager.Instance.IsOverOrEnding)
            return;

        OrbQueue orbQueue = player.PlayerCombatState.OrbQueue;
        if (orbQueue.Capacity <= 0)
            return;

        if (orbQueue.Orbs.Count >= orbQueue.Capacity)
        {
            OrbModel oldest = orbQueue.Orbs.First();
            if (orbQueue.Remove(oldest))
            {
                NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.OrbManager?.EvokeOrbAnim(oldest);
                oldest.RemoveInternal();
            }
        }

        await OrbCmd.Channel<T>(choiceContext, player);
    }

    /// <summary>
    /// 随机生成1个元素炫纹（冰、火、光、暗四选一）。
    /// </summary>
    public static Task ChannelRandomElementalChaser(PlayerChoiceContext choiceContext, Player player)
    {
        return Random.Shared.Next(4) switch
        {
            0 => ChannelChaser<IceChaserOrb>(choiceContext, player),
            1 => ChannelChaser<FireChaserOrb>(choiceContext, player),
            2 => ChannelChaser<LightChaserOrb>(choiceContext, player),
            _ => ChannelChaser<DarkChaserOrb>(choiceContext, player)
        };
    }

    /// <summary>
    /// 随机生成1个全种类炫纹（无、冰、火、光、暗五选一）。
    /// </summary>
    public static Task ChannelRandomAnyChaser(PlayerChoiceContext choiceContext, Player player)
    {
        return Random.Shared.Next(5) switch
        {
            0 => ChannelChaser<NeutralChaserOrb>(choiceContext, player),
            1 => ChannelChaser<IceChaserOrb>(choiceContext, player),
            2 => ChannelChaser<FireChaserOrb>(choiceContext, player),
            3 => ChannelChaser<LightChaserOrb>(choiceContext, player),
            _ => ChannelChaser<DarkChaserOrb>(choiceContext, player)
        };
    }

    /// <summary>
    /// 消耗最早生成的1个炫纹（不触发其默认打出效果），并返回被消耗的炫纹实例。
    /// </summary>
    public static OrbModel? ConsumeNextChaser(Player player)
    {
        if (CombatManager.Instance.IsOverOrEnding)
            return null;

        OrbQueue orbQueue = player.PlayerCombatState.OrbQueue;
        if (orbQueue.Orbs.Count == 0)
            return null;

        OrbModel oldest = orbQueue.Orbs.First();
        if (orbQueue.Remove(oldest))
        {
            NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.OrbManager?.EvokeOrbAnim(oldest);
            oldest.RemoveInternal();
            return oldest;
        }

        return null;
    }

    /// <summary>
    /// 主动发射最早生成的1个炫纹（触发其打出效果并消耗）。
    /// </summary>
    public static async Task<bool> LaunchNextChaser(
        PlayerChoiceContext choiceContext,
        Player player,
        Creature? preferredTarget = null,
        bool forceAoe = false)
    {
        if (CombatManager.Instance.IsOverOrEnding)
            return false;

        OrbQueue orbQueue = player.PlayerCombatState.OrbQueue;
        if (orbQueue.Orbs.Count == 0)
            return false;

        OrbModel orb = orbQueue.Orbs.First();
        if (orb is IBattleMageChaser chaser)
        {
            chaser.PreferredTarget = preferredTarget;
            chaser.ForceAoe = forceAoe;
        }

        var stats = BattleMageCombatTracker.Get(player.Creature.CombatState!);
        stats.ChasersLaunchedThisCombat++;
        stats.ElementalChasersLaunched.Add(orb.Id.Entry);

        await OrbCmd.EvokeNext(choiceContext, player, dequeue: true);
        if (OnChaserLaunched != null)
        {
            await OnChaserLaunched(choiceContext, player, orb);
        }
        return true;
    }

/// <summary>
/// [R6 #10] 当前是否正在结算炫纹伤害。
/// 武器精通（PoleMasteryPower）与破招（CounterStrikePower）通过该标记判断"此卡牌对炫纹无效"。
/// </summary>
public static bool IsDealingChaserDamage { get; private set; }

/// <summary>
/// [R6 #10 / #9] 炫纹易伤结算（向上取整）：
/// 1) 《炫纹爆弹》BUFF（ChaserBombDebuffPower）：受到的炫纹伤害提高 50%；
/// 2) 《炫纹腐蚀》BUFF（ChaserCorrosionDebuffPower）：受到的炫纹伤害提高 Amount%（层数即累计百分比）。
/// 两者倍率相乘，因此所有炫纹伤害以及《炫纹强压》造成的炫纹伤害都会自动吃到这些易伤。
/// </summary>
public static decimal ApplyChaserVulnerability(Creature target, decimal baseDamage)
{
    decimal multiplier = 1m;

    // [R6 #10] 炫纹爆弹：受到的炫纹伤害提高 50%
    if (target.HasPower<ChaserBombDebuffPower>())
        multiplier *= 1.5m;

    // [R6 #9] 炫纹腐蚀：每击中一次，目标受到的炫纹伤害增加 1%/2%（层数即累计百分比）
    var corrosion = target.GetPower<ChaserCorrosionDebuffPower>();
    if (corrosion != null)
        multiplier *= 1m + (corrosion.Amount / 100m);

    return Math.Ceiling(baseDamage * multiplier);
}

/// <summary>
/// [R6 #10] 统一的炫纹伤害结算入口。
/// 特性：
/// 1) 吃《炫纹爆弹》的 50% 炫纹易伤（由调用方先套用 ApplyChaserVulnerability）；
/// 2) 使用 ValueProp.Unpowered —— 不吃力量加成、不触发《自动炫纹》（AutoChaserPower 要求 props 含 Move）；
/// 3) 不触发《武器精通》（PoleMasteryPower）与《破招》（CounterStrikePower），二者均排除炫纹伤害。
/// </summary>
public static async Task DealChaserDamage(
    PlayerChoiceContext choiceContext,
    Creature target,
    decimal damage,
    Creature dealer,
    CardModel? cardSource = null,
    CardPlay? cardPlay = null)
{
    if (damage <= 0m || target == null || !target.IsAlive)
        return;

    bool previous = IsDealingChaserDamage;
    IsDealingChaserDamage = true;
    try
    {
        await CreatureCmd.Damage(
            choiceContext,
            target,
            damage,
            ValueProp.Unpowered,
            dealer,
            cardSource: cardSource,
            cardPlay: cardPlay);
    }
    finally
    {
        IsDealingChaserDamage = previous;
    }

    // [R6 #9] 炫纹腐蚀：炫纹每击中敌人 1 次，使目标受到的炫纹伤害增加 1%/2%
    if (dealer != null && target.Side != dealer.Side)
    {
        var corrosion = dealer.GetPower<ChaserCorrosionPower>();
        if (corrosion != null)
        {
            await PowerCmd.Apply<ChaserCorrosionDebuffPower>(
                choiceContext,
                target,
                corrosion.Amount,
                dealer,
                cardSource);
        }
    }
}

/// <summary>
/// [R6 #11] 《炫纹发射》每打出2次，将位于抽牌堆或弃牌堆中的《炫纹聚合》放入手牌。
/// 计数的是《炫纹发射》"卡牌"的打出次数（升级版一次打出仍只计1次）。
/// </summary>
public static async Task HandleChaserLauncherPlayedAsync(PlayerChoiceContext choiceContext, Player player)
{
    int plays = Batch2CombatTracker.RecordChaserLauncherPlayed(player.Creature.CombatState);

    // [R7 #12] C-26 额外连击：《炫纹发射》每打出 3 次，将《额外连击》从抽牌堆/弃牌堆移入手牌。
    // 只在抽牌堆/弃牌堆中查找，因此已经在手牌中的《额外连击》不会被重复移入（不会卡手）。
    if (plays % 3 == 0)
    {
        var extraCombo = player.PlayerCombatState!.DrawPile.Cards
            .Concat(player.PlayerCombatState.DiscardPile.Cards)
            .OfType<ExtraCombo>()
            .FirstOrDefault();

        if (extraCombo != null)
        {
            await CardPileCmd.Add(extraCombo, PileType.Hand);
        }
    }

    if (plays % 2 != 0)
        return;

    var convergence = player.PlayerCombatState!.DrawPile.Cards
        .Concat(player.PlayerCombatState.DiscardPile.Cards)
        .OfType<ChaserConvergence>()
        .FirstOrDefault();

    if (convergence != null)
    {
        await CardPileCmd.Add(convergence, PileType.Hand);
    }
}

}

public interface IBattleMageChaser
{
    Creature? PreferredTarget { get; set; }
    bool ForceAoe { get; set; }
}