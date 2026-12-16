using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Cards;

/// <summary>C-02 天击：造成8/10点伤害，获得1个光属性炫纹（R6）</summary>
public class SkyAssault() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R6 #29] C-02 天击：基础伤害 8，升级 +2（最终 8/10）
        [new DamageVar(8m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await BattleMageChaserService.ChannelChaser<LightChaserOrb>(choiceContext, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
    }
}

/// <summary>C-03 圆舞棍：对所有敌人造成6/8点伤害，获得1个暗属性炫纹</summary>
public class PuntoWave() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await BattleMageChaserService.ChannelChaser<DarkChaserOrb>(choiceContext, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
    }
}

/// <summary>C-04 落花掌：造成8/10点伤害，获得1个火属性炫纹（R6）</summary>
public class PalmBlast() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R6 #30] C-04 落花掌：基础伤害 8，升级 +2（最终 8/10）
        [new DamageVar(8m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        await BattleMageChaserService.ChannelChaser<FireChaserOrb>(choiceContext, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
    }
}

/// <summary>C-08 炫纹融合：发射最早生成的2个炫纹，额外造成2点伤害，获得1点集中（R6）</summary>
public class ChaserFusion() : BattleMageCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(2m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        for (int i = 0; i < 2; i++)
        {
            bool launched = await BattleMageChaserService.LaunchNextChaser(choiceContext, Owner, cardPlay.Target);
            if (!launched)
                break;
        }

        // [R6 #26] C-08 炫纹融合：攻击次数由 3 次改为 1 次（固定额外造成 2 点伤害）
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(1)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        // [R6 #26] C-08 炫纹融合：升级不再增加额外伤害（固定为 2 点伤害）
    }
}

/// <summary>C-09 碎霸：对所有敌人造成14/18点伤害（R6）</summary>
public class FullSwing() : BattleMageCard(2, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R6 #31] C-09 碎霸：基础伤害 14，升级 +4（最终 14/18）
        [new DamageVar(14m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        // [R6 #31] C-09 碎霸：升级增量由 +8 改为 +4（最终 14/18）
        DynamicVars.Damage.UpgradeValueBy(4m);
    }
}

/// <summary>C-22 自动炫纹：固有。每击中敌人1次，随机生成1个元素炫纹。升级后费用减1</summary>
public class AutoChaser() : BattleMageCard(1, CardType.Power, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<AutoChaserPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>
/// U-09 炫纹碎霸：对敌方全体造成22/30点伤害。消耗1个最早生成的炫纹并触发对应属性效果
/// </summary>
public class ChaserPress() : BattleMageCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(22m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var consumedOrb = BattleMageChaserService.ConsumeNextChaser(Owner);
        decimal damage = DynamicVars.Damage.BaseValue;
        if (consumedOrb is NeutralChaserOrb)
        {
            damage *= 1.5m;
        }

        var aliveBefore = CombatState.Enemies.Where(e => e.IsAlive).ToList();

        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        switch (consumedOrb)
        {
            case LightChaserOrb:
                await PlayerCmd.GainEnergy(2m, Owner);
                await CardPileCmd.Draw(choiceContext, 2m, Owner);
                break;

            case DarkChaserOrb:
                int killedCount = aliveBefore.Count(e => !e.IsAlive);
                if (killedCount > 0)
                {
                    decimal healPerKill = Math.Round(Owner.Creature.MaxHp * 0.20m, MidpointRounding.AwayFromZero);
                    await CreatureCmd.Heal(Owner.Creature, healPerKill * killedCount);
                }
                break;

            case IceChaserOrb:
                {
                    var hitTargets = aliveBefore.Where(e => e.IsAlive).ToList();
                    if (hitTargets.Count > 0)
                    {
                        await PowerCmd.Apply<WeakPower>(choiceContext, hitTargets, 2m, Owner.Creature, this);
                        await PowerCmd.Apply<DebilitatePower>(choiceContext, hitTargets, 2m, Owner.Creature, this);
                    }
                    break;
                }

            case FireChaserOrb:
                {
                    var hitTargets = aliveBefore.Where(e => e.IsAlive).ToList();
                    if (hitTargets.Count > 0)
                    {
                        await PowerCmd.Apply<VulnerablePower>(choiceContext, hitTargets, 2m, Owner.Creature, this);
                        await PowerCmd.Apply<DebilitatePower>(choiceContext, hitTargets, 2m, Owner.Creature, this);
                    }
                    break;
                }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(8m);
    }
}