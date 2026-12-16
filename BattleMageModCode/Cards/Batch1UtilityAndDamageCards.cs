using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Powers;

namespace BattleMageMod.BattleMageModCode.Cards;

/// <summary>C-01 魔法弹：造成8/10点伤害，打出后返回手牌</summary>
public class MagicMissile() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    // 与 ChaserLauncher（炫纹发射）保持一致的回手逻辑：若 ChaserLauncher 重写了
    // GetResultLocationForCardPlay 或 AfterCardPlayed，直接复用该 2 行实现即可
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await base.AfterCardPlayed(choiceContext, cardPlay);
        if (cardPlay.Card == this && Pile?.Type == PileType.Discard)
        {
            await CardPileCmd.Add(this, PileType.Hand);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
    }
}

/// <summary>C-05 鞭挞：单人模式下对自己造成1点伤害，获得2/3点力量与敏捷</summary>
public class Lash() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int buffAmount = IsUpgraded ? 3 : 2;

        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            1m,
            ValueProp.Unpowered,
            Owner.Creature,
            cardSource: this,
            cardPlay: cardPlay);

        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, buffAmount, Owner.Creature, this);
        await PowerCmd.Apply<DexterityPower>(choiceContext, Owner.Creature, buffAmount, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>C-06 双重锤击：造成两次6/8点伤害（R6）</summary>
public class DoubleHammer() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R6 #32] C-06 双重锤击：基础伤害 6，升级 +2（最终 6/8 × 2 次）
        [new DamageVar(6m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(2)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
    }
}

/// <summary>C-13 魔法书：回复1/2点能量，接下来2回合每回合获得1点额外能量</summary>
public class MagicBook() : BattleMageCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PlayerCmd.GainEnergy(IsUpgraded ? 2m : 1m, Owner);
        await PowerCmd.Apply<MagicBookPower>(choiceContext, Owner.Creature, 2m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>C-17 召唤舒露露：全体敌人获得2/3层易伤与虚弱</summary>
public class SummonShururu() : BattleMageCard(1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int stacks = IsUpgraded ? 3 : 2;
        var aliveTargets = CombatState!.Enemies.Where(e => e.IsAlive).ToList();
        if (aliveTargets.Count == 0)
            return;

        await PowerCmd.Apply<VulnerablePower>(choiceContext, aliveTargets, stacks, Owner.Creature, this);
        await PowerCmd.Apply<WeakPower>(choiceContext, aliveTargets, stacks, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>C-19 驱散：全体敌人去除所有力量/敏捷/覆甲加成与所有护盾，每去除1个BUFF获得1点力量与1点集中，升级后0费（R6）</summary>
public class Dispel() : BattleMageCard(1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int removedCount = 0;
        var aliveTargets = CombatState!.Enemies.Where(e => e.IsAlive).ToList();

        foreach (var enemy in aliveTargets)
        {
            // [R6 #23] 驱散：仅去除全体敌人的力量（StrengthPower）、敏捷（DexterityPower）、覆甲（PlatingPower）加成。
            // 不再清除其他增益 BUFF（如敌人自身的形态类能力）。
            var targetBuffs = enemy.Powers
                .Where(p => p is StrengthPower or DexterityPower or PlatingPower)
                .ToList();

            foreach (var buff in targetBuffs)
            {
                await PowerCmd.Remove(buff);
                removedCount++;
            }

            // [R6 #23] 驱散：去除所有护盾（护盾不计入 BUFF 计数，不提供力量/集中）
            if (enemy.Block > 0)
            {
                await CreatureCmd.LoseBlock(choiceContext, enemy, enemy.Block, Owner.Creature);
            }
        }

        if (removedCount > 0)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, removedCount, Owner.Creature, this);
            await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, removedCount, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>U-10 流星雷连击：对所有敌人造成5/7次3点伤害，每多一个敌人伤害增加50%</summary>
public class MeteorThunderCombo() : BattleMageCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(3m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int hits = IsUpgraded ? 7 : 5;
        int aliveCount = CombatState!.Enemies.Count(e => e.IsAlive);
        decimal multiplier = aliveCount > 1 ? 1m + 0.5m * (aliveCount - 1) : 1m;
        decimal scaledDamage = DynamicVars.Damage.BaseValue * multiplier;

        for (int i = 0; i < hits; i++)
        {
            if (!CombatState.Enemies.Any(e => e.IsAlive))
                break;

            await DamageCmd.Attack(scaledDamage)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-12 命运硬币：50%概率回复20/30生命，50%概率对自己造成20点伤害</summary>
public class FateCoin() : BattleMageCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool isHeads = Rng.Chaotic.NextFloat(0f, 1f) < 0.5f;
        if (isHeads)
        {
            await CreatureCmd.Heal(Owner.Creature, IsUpgraded ? 30m : 20m);
        }
        else
        {
            await CreatureCmd.Damage(
                choiceContext,
                Owner.Creature,
                20m,
                ValueProp.Unpowered,
                Owner.Creature,
                cardSource: this,
                cardPlay: cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-14 加速精灵：消耗，抽2/3张牌并在接下来2个回合每回合额外抽2张牌</summary>
public class HasteSpirit() : BattleMageCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, IsUpgraded ? 3m : 2m, Owner);
        await PowerCmd.Apply<HasteSpiritPower>(choiceContext, Owner.Creature, 2m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-15 恢复精灵：消耗，回复10/15点生命，获得1点能量</summary>
public class HealSpirit() : BattleMageCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Heal(Owner.Creature, IsUpgraded ? 15m : 10m);
        await PlayerCmd.GainEnergy(1m, Owner);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>R-09 魔道学者支援：电鳗碰撞机：消耗，本回合全体敌人-99力量，获得3/5回合感电（受击额外受3/4点伤害）</summary>
public class ElectricCollider() : BattleMageCard(0, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int duration = IsUpgraded ? 5 : 3;
        int bonusDamage = IsUpgraded ? 4 : 3;
        var aliveTargets = CombatState!.Enemies.Where(e => e.IsAlive).ToList();

        foreach (var enemy in aliveTargets)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, -99m, Owner.Creature, this);
            await PowerCmd.Apply<TempStrengthLossPower>(choiceContext, enemy, 99m, Owner.Creature, this);

            var existingShock = enemy.Powers.OfType<ShockedColliderPower>().FirstOrDefault();
            if (existingShock != null)
            {
                existingShock.AddApplication(duration, bonusDamage);
            }
            else
            {
                await PowerCmd.Apply<ShockedColliderPower>(choiceContext, enemy, duration, Owner.Creature, this);
                enemy.Powers.OfType<ShockedColliderPower>().FirstOrDefault()?.InitializeApplication(duration, bonusDamage);
            }
        }
    }

    protected override void OnUpgrade()
    {
    }
}