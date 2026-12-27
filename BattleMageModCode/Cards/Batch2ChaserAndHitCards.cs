using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Cards;

/// <summary>C-07 炫纹爆弹：打出一个炫纹，造成1次1点伤害，给予敌人3/4回合受炫纹伤害+50%（R6）</summary>
public class ChaserBomb() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        await BattleMageChaserService.LaunchNextChaser(choiceContext, Owner, cardPlay.Target);

        // [R6 #25] C-07 炫纹爆弹：攻击次数由 3 次改为 1 次（1 次 1 点伤害）
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(1)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (cardPlay.Target.IsAlive)
        {
            await PowerCmd.Apply<ChaserBombDebuffPower>(
                choiceContext,
                cardPlay.Target,
                IsUpgraded ? 4m : 3m,
                Owner.Creature,
                this);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>C-10 炫纹强压：消耗所有炫纹与集中，触发效果并对全体造成 炫纹总伤害*(集中+1)，该卡牌造成的伤害为炫纹伤害，升级后获得保留词条（R6 / R7 修复）</summary>
public class ChaserHighPressure() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var chasers = Owner.PlayerCombatState!.OrbQueue.Orbs
            .OfType<BattleMageChaserOrb>()
            .ToList();

        decimal totalChaserDamage = chasers.Sum(c => c.EvokeVal);
        var focusPower = Owner.Creature.GetPower<FocusPower>();
        decimal focusStacks = Math.Max(0m, focusPower?.Amount ?? 0m);

        for (int i = 0; i < chasers.Count; i++)
        {
            await BattleMageChaserService.LaunchNextChaser(choiceContext, Owner);
        }

        if (focusPower != null && focusStacks > 0m)
        {
            await PowerCmd.Remove(focusPower);

            // [Fix] 若身上存在《斗神意志》，同步抵扣其待回收的临时集中额度，防止下回合结束重复倒扣集中
            Owner.Creature.GetPower<BattleWillPower>()?.ConsumeTrackedFocus((int)focusStacks);
        }

        decimal burstDamage = totalChaserDamage * (focusStacks + 1m);
        if (burstDamage > 0m)
        {
            var aliveTargets = CombatState!.Enemies.Where(e => e.IsAlive).ToList();
            foreach (var enemy in aliveTargets)
            {
                // [R6 #10] 炫纹强压：改走炫纹伤害管线，使本卡牌造成的伤害视为"炫纹伤害"。
                // 可吃《炫纹爆弹》的 50% 炫纹易伤；不吃力量、不触发自动炫纹、
                // 不触发《武器精通》与《破招》。
                decimal finalDamage = BattleMageChaserService.ApplyChaserVulnerability(enemy, burstDamage);
                await BattleMageChaserService.DealChaserDamage(choiceContext, enemy, finalDamage, Owner.Creature, this, cardPlay);
            }
        }

        // [R6 #9] 《炫纹腐蚀》的百分比增伤已接入 BattleMageChaserService.ApplyChaserVulnerability，
        // 与《炫纹爆弹》的 50% 易伤一并计入炫纹伤害倍率。
    }

    protected override void OnUpgrade()
    {
        // [R7 修复] C-10 炫纹强压：升级后获得保留词条。
        // 采用原版写法（原版 14 张「升级获得保留」的卡，如《独白》Monologue、《死神形态》ReaperForm，
        // 均是在 OnUpgrade() 中调用 AddKeyword(CardKeyword.Retain)）。
        //
        // 【为什么不能写成 CanonicalKeywords => IsUpgraded ? [CardKeyword.Retain] : []】
        // 1) 引擎的 LocalKeywords 是只求值一次、且永不失效的惰性缓存（CardModel.cs:485-497），
        //    全类中没有任何 _keywords = null / _keywords.Clear()；
        // 2) 升级流程 UpgradeInternal()（CardModel.cs:1888-1906）只调用 OnUpgrade() 与动态数值重算，
        //    不会刷新关键词集合；
        // 3) 卡牌实例化时 DeepCloneFields()（CardModel.cs:1045-1052）会直接拷贝原型的本地关键词集合，
        //    而原型永远处于未升级状态 → 条件分支永远取不到 true → 保留词条完全失效。
        // AddKeyword 会直接写入已缓存的集合并触发 KeywordsChanged（卡面即时刷新），
        // 且引擎在 _isUpgrading 为 true 时不会把它记入 _keywordsAddedFromOutside，降级路径也能自洽。
        AddKeyword(CardKeyword.Retain);
    }
}

/// <summary>C-21 元素精通：光/暗/冰/火四种属性炫纹每首次发射其中一种，获得1点力量与1点集中，升级0费</summary>
public class ElementalMastery() : BattleMageCard(1, CardType.Power, CardRarity.Common, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ElementalMasteryPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>U-03 煌龙偃月：本回合单体攻击变群体，造成10点全体伤害并自动打出5/7个最早炫纹</summary>
public class BrilliantDragonCrescent() : BattleMageCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<SingleToAoeTurnPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        int launchCount = IsUpgraded ? 7 : 5;
        for (int i = 0; i < launchCount; i++)
        {
            if (!Owner.PlayerCombatState!.OrbQueue.Orbs.OfType<BattleMageChaserOrb>().Any())
                break;

            await BattleMageChaserService.LaunchNextChaser(choiceContext, Owner);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-04 煌龙乱舞：本回合单体攻击变群体，造成10点全体伤害，本回合每攻击过1次攻击次数+1</summary>
public class BrilliantDragonDance() : BattleMageCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<SingleToAoeTurnPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        int hitCount = 1 + Batch2CombatTracker.GetAttacksPlayedThisTurn(CombatState);
        for (int i = 0; i < hitCount; i++)
        {
            if (!CombatState!.Enemies.Any(e => e.IsAlive))
                break;

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-06 炫纹守护：每打出一个炫纹，获得3/4点格挡</summary>
public class ChaserGuard() : BattleMageCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ChaserGuardPower>(
            choiceContext,
            Owner.Creature,
            IsUpgraded ? 4m : 3m,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-07 战斗狂：每击中敌人3次，获得3/4点格挡</summary>
public class BattleManiac() : BattleMageCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BattleManiacPower>(
            choiceContext,
            Owner.Creature,
            IsUpgraded ? 4m : 3m,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-17 固伤锻造：打出后返回手牌，70%/80%概率获得1/2点集中，20%/10%概率失去本卡之前获得的集中</summary>
public class FixedDamageReforge() : BattleMageCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        float roll = Rng.Chaotic.NextFloat(0f, 1f);
        float successChance = IsUpgraded ? 0.80f : 0.70f;

        if (roll < successChance)
        {
            int gain = IsUpgraded ? 2 : 1;
            await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, gain, Owner.Creature, this);
            Batch2CombatTracker.AddReforgeFocus(CombatState, gain);
        }
        else if (roll < 0.90f)
        {
            int lost = Batch2CombatTracker.GetReforgeFocus(CombatState);
            if (lost > 0)
            {
                await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, -lost, Owner.Creature, this);
                Batch2CombatTracker.ResetReforgeFocus(CombatState);
            }
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await base.AfterCardPlayed(choiceContext, cardPlay);
    }

    protected override CardLocation GetResultLocationForCardPlay()
    {
        return new CardLocation(Owner, PileType.Hand, CardPilePosition.Bottom);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-18 武器强化：打出后返回手牌，70%/80%概率获得1/2点力量，20%/10%概率失去本卡之前获得的力量</summary>
public class WeaponReinforce() : BattleMageCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        float roll = Rng.Chaotic.NextFloat(0f, 1f);
        float successChance = IsUpgraded ? 0.80f : 0.70f;

        if (roll < successChance)
        {
            int gain = IsUpgraded ? 2 : 1;
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, gain, Owner.Creature, this);
            Batch2CombatTracker.AddReinforceStrength(CombatState, gain);
            Batch2CombatTracker.SyncStrength(CombatState, Owner);
        }
        else if (roll < 0.90f)
        {
            int lost = Batch2CombatTracker.GetReinforceStrength(CombatState);
            if (lost > 0)
            {
                await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, -lost, Owner.Creature, this);
                Batch2CombatTracker.ResetReinforceStrength(CombatState);
                Batch2CombatTracker.SyncStrength(CombatState, Owner);
            }
        }
    }

    protected override CardLocation GetResultLocationForCardPlay()
    {
        CardLocation result = base.GetResultLocationForCardPlay();
        return result.pileType == PileType.Discard
            ? new CardLocation(result.player, PileType.Hand, result.position)
            : result;
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>R-01 星纹陨爆：造成1次5/10点全体伤害，本场战斗每打出过1次炫纹伤害次数+1（R6）</summary>
// [R6 #27] R-01 星纹陨爆：由攻击牌改为技能牌
public class StarChaserMeteor() : BattleMageCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R6 #27] R-01 星纹陨爆：基础伤害 5，升级 +5（最终 5/10）
        [new DamageVar(5m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int hits = 1 + Batch2CombatTracker.GetChasersLaunched(CombatState);
        for (int i = 0; i < hits; i++)
        {
            if (!CombatState!.Enemies.Any(e => e.IsAlive))
                break;

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        // [R6 #27] R-01 星纹陨爆：升级增量由 +10 改为 +5（最终 5/10）
        DynamicVars.Damage.UpgradeValueBy(5m);
    }
}

/// <summary>R-02 炫纹进化：所有炫纹伤害降低为20%（向上取整），攻击次数变成5，升级后1费</summary>
public class ChaserEvolution() : BattleMageCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ChaserEvolutionPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>R-05 使徒之舞：对所有敌人造成5次7点伤害，本场每获得过2点临时力量或力量伤害次数+1，费用2/1（R6）</summary>
// [R6 #18] R-05 使徒之舞：基础费用 3 → 2，升级后 2/1
public class ApostleDance() : BattleMageCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R6 #18] 使徒之舞：每获得 2 点临时力量或力量，伤害次数 +1
        int hits = 5 + Batch2CombatTracker.GetTotalStrengthGained(CombatState, Owner) / 2;
        for (int i = 0; i < hits; i++)
        {
            if (!CombatState!.Enemies.Any(e => e.IsAlive))
                break;

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        // [R6 #18] 使徒之舞：升级后费用减 1（最终 2/1）
        EnergyCost.UpgradeBy(-1);
    }
}
