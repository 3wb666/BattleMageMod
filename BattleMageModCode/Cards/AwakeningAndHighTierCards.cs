using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Cards;

/// <summary>U-01 流星闪影击：对敌人造成5/6次2点伤害，每击中一次自动打出1个最早生成的炫纹（R6/R7）</summary>
public class MeteorDash() : BattleMageCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R6 #8] U-01 流星闪影击：基础伤害 3 → 2
        [new DamageVar(2m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        // [R6 #8] U-01 流星闪影击：攻击次数由 7/9 改为 5/7
        // [R7 #4] U-01 流星闪影击：攻击次数由 5/7 改为 5/6
        int hits = IsUpgraded ? 6 : 5;
        for (int i = 0; i < hits; i++)
        {
            if (!cardPlay.Target.IsAlive)
                break;

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);

            await BattleMageChaserService.LaunchNextChaser(choiceContext, Owner, cardPlay.Target);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-02 强袭流星打：对所有敌人造成8点伤害，本回合每击中敌人一次，伤害增加20%/40%（R6/R7）</summary>
public class MeteorAssault() : BattleMageCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R6 #7] U-02 强袭流星打：基础伤害 15 → 20
        // [R7 #5] U-02 强袭流星打：基础伤害由 20 改为 8
        [new DamageVar(8m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var stats = BattleMageCombatTracker.Get(CombatState);
        // [R6 #7] U-02 强袭流星打：伤害增幅由 10%/20% 改为 20%/40%
        decimal bonusRate = IsUpgraded ? 0.40m : 0.20m;
        decimal totalDamage = DynamicVars.Damage.BaseValue * (1m + stats.TurnHitCount * bonusRate);

        await DamageCmd.Attack(totalDamage)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-05 贝亚娜变身：清除所有负面状态，获得1/2点最大能量与每回合抽牌+1，将衍生牌加入手牌</summary>
public class BellatrixTransformation() : BattleMageCard(3, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> AdditionalHoverTips
    {
        get
        {
            foreach (var tip in base.AdditionalHoverTips)
                yield return tip;

            yield return HoverTipFactory.FromCard<BattleWill>();
            yield return HoverTipFactory.FromCard<QuasarExplosion>();
            yield return HoverTipFactory.FromCard<AzureSkyAssault>();
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int energyBonus = IsUpgraded ? 2 : 1;

        var debuffs = Owner.Creature.Powers
            .Where(p => p.Type == PowerType.Debuff)
            .ToList();
        foreach (var debuff in debuffs)
        {
            await PowerCmd.Remove(debuff);
        }

        await PlayerCmd.GainEnergy(energyBonus, Owner);
        await PowerCmd.Apply<BellatrixFormPower>(choiceContext, Owner.Creature, energyBonus, Owner.Creature, this);
        ApostleTransformationTracker.MarkBellatrixTransformed(CombatState);

        await CardPileCmd.AddGeneratedCardToCombat(
            CombatState!.CreateCard<BattleWill>(Owner),
            PileType.Hand,
            Owner);
        await CardPileCmd.AddGeneratedCardToCombat(
            CombatState!.CreateCard<QuasarExplosion>(Owner),
            PileType.Hand,
            Owner);
        await CardPileCmd.AddGeneratedCardToCombat(
            CombatState!.CreateCard<AzureSkyAssault>(Owner),
            PileType.Hand,
            Owner); 
    }
    protected override void OnUpgrade()
    {
    }
}

/// <summary>R-03 炫纹聚合：对目标打出2/3个最早生成的炫纹，《炫纹发射》每打出2次将此牌从卡组放入手牌（R6）</summary>
public class ChaserConvergence() : BattleMageCard(0, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        int launchCount = IsUpgraded ? 3 : 2;
        for (int i = 0; i < launchCount; i++)
        {
            bool launched = await BattleMageChaserService.LaunchNextChaser(choiceContext, Owner, cardPlay.Target);
            if (!launched)
                break;
        }
    }

    // [R6 #11] 炫纹聚合：移除每回合开始时回手的逻辑。
    // 改为《炫纹发射》每打出2次，将位于抽牌堆或弃牌堆中的此牌放入手牌
    // （计数逻辑见 BattleMageChaserService.HandleChaserLauncherPlayedAsync）。

    protected override void OnUpgrade()
    {
    }
}

/// <summary>R-06 炫纹簇：将现有的炫纹对所有敌人打出，同时随机生成所有种类的炫纹直到充能栏位上限，费用2/1（R6）</summary>
// [R6 #19] R-06 炫纹簇：基础费用 3 → 2，升级后 2/1
public class ChaserCluster() : BattleMageCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var orbQueue = Owner.PlayerCombatState.OrbQueue;
        int existingCount = orbQueue.Orbs.Count;

        for (int i = 0; i < existingCount; i++)
        {
            bool launched = await BattleMageChaserService.LaunchNextChaser(choiceContext, Owner, null, forceAoe: true);
            if (!launched)
                break;
        }

        while (orbQueue.Orbs.Count < orbQueue.Capacity)
        {
            await BattleMageChaserService.ChannelRandomAnyChaser(choiceContext, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>T-01 斗神意志（衍生）：每击中3次获得1点临时力量、敏捷与集中（下回合开始时消失）；升级后每击中6次抽1张牌（R6）</summary>
public class BattleWill() : BattleMageTokenCard(0, CardType.Power, CardRarity.Token, TargetType.Self)
{
    
protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<BattleWillPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        // [R6 #12] 斗神意志：升级后每击中敌人6次抽1张牌（由 BattleWillPower 记录升级状态）
        power?.SetUpgraded(IsUpgraded);
    }

    protected override void OnUpgrade()
    {
        // [R6 #12] 斗神意志：升级效果为每击中敌人6次抽1张牌，
        // 由 BattleWillPower.SetUpgraded 传入，升级本身不改变牌面数值。
    }
}

/// <summary>T-02 天地碎霸（衍生）：保留，消耗。对所有敌人造成5点伤害并施加3/4层摧残</summary>
public class QuasarExplosion() : BattleMageTokenCard(1, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R7 T-02] 天地碎霸：按蓝图移除伤害升级（固定 5），升级改为摧残 3 → 4 层
        [new DamageVar(5m, ValueProp.Move)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        var aliveTargets = CombatState!.Enemies.Where(e => e.IsAlive).ToList();
        if (aliveTargets.Count > 0)
        {
            // [R7 T-02] 天地碎霸：按蓝图移除伤害升级（固定 5），升级改为摧残 3 → 4 层
            decimal debilitateAmount = IsUpgraded ? 4m : 3m;
            await PowerCmd.Apply<DebilitatePower>(choiceContext, aliveTargets, debilitateAmount, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        // [R7 T-02] 天地碎霸：升级不再提升伤害（固定 5 点），升级效果体现在摧残层数 3 → 4
    }
}

/// <summary>T-03 苍天击（衍生）：保留。对单体敌人造成3点伤害3/4次，生成1个光属性炫纹</summary>
public class AzureSkyAssault() : BattleMageTokenCard(1, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R7 T-03] 苍天击：按蓝图移除伤害升级（固定 3），升级改为攻击次数 3 → 4 次
        [new DamageVar(3m, ValueProp.Move)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        // [R7 T-03] 苍天击：按蓝图移除伤害升级（固定 3），升级改为攻击次数 3 → 4 次
        int hits = IsUpgraded ? 4 : 3;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(hits)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await BattleMageChaserService.ChannelChaser<LightChaserOrb>(choiceContext, Owner);
    }

    protected override void OnUpgrade()
    {
        // [R7 T-03] 苍天击：升级不再提升伤害（固定 3 点），升级效果体现在攻击次数 3 → 4
    }
}