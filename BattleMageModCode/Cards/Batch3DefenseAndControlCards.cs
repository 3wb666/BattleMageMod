using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Cards;

/// <summary>C-11 魔法盾：获得8/12点护盾，回合结束时如果有剩余能量，受到的伤害减少25%。升级后：有剩余能量下回合+1能量（R6）</summary>
public class MagicShield() : BattleMageCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

        var existing = Owner.Creature.GetPower<MagicShieldPendingPower>();
        if (existing != null)
        {
            existing.MarkPlayed(IsUpgraded);
        }
        else
        {
            await PowerCmd.Apply<MagicShieldPendingPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
            Owner.Creature.GetPower<MagicShieldPendingPower>()?.MarkPlayed(IsUpgraded);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(4m);
    }
}

/// <summary>C-14 替身草人：保留，手牌中有此牌时受到攻击，弃掉此牌并将该次攻击无效化并抽1/2张牌</summary>
public class SubstituteGrassFigurine() : BattleMageCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private bool _interceptedCurrentHit;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicative(
            Creature? target,
            decimal amount,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            CardPlay? cardPlay)
    {
        if (!_interceptedCurrentHit &&
            Pile?.Type == PileType.Hand &&
            target == Owner.Creature &&
            dealer != null &&
            dealer != Owner.Creature &&
            props.HasFlag(ValueProp.Move) &&
            amount > 0m)
        {
            _interceptedCurrentHit = true;
            return 0m;
        }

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

        if (_interceptedCurrentHit && target == Owner.Creature)
        {
            _interceptedCurrentHit = false;
            if (Pile?.Type == PileType.Hand)
            {
                await CardPileCmd.Add(this, PileType.Discard);
                await CardPileCmd.Draw(choiceContext, IsUpgraded ? 2m : 1m, Owner);
            }
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>C-15 受身蹲伏：获得8/12点格挡，在下回合开始前受到生命值伤害后无效本回合内所有后续的伤害</summary>
public class QuickRebound() : BattleMageCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await PowerCmd.Apply<QuickReboundPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(4m);
    }
}

/// <summary>C-16 后跳：获得4/7点格挡，格挡值保留至下个回合</summary>
public class Backstep() : BattleMageCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(4m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await PowerCmd.Apply<BackstepBlurPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
    }
}

/// <summary>C-18 魔法秀：抽2/3张牌，在接下来的2个回合，每回合多抽1/2张牌</summary>
public class MagicFestival() : BattleMageCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, IsUpgraded ? 3m : 2m, Owner);

        int extraPerTurn = IsUpgraded ? 2 : 1;
        var existing = Owner.Creature.GetPower<MagicFestivalPower>();
        if (existing != null)
        {
            existing.AddApplication(2, extraPerTurn);
        }
        else
        {
            await PowerCmd.Apply<MagicFestivalPower>(choiceContext, Owner.Creature, 2m, Owner.Creature, this);
            Owner.Creature.GetPower<MagicFestivalPower>()?.InitializeApplication(2, extraPerTurn);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>C-20 跃翔：获得飞行BUFF，受到伤害减少50%，造成伤害增加50%，持续1回合，升级后费用减1</summary>
public class Leap() : BattleMageCard(2, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FlightLeapPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>U-08 炫纹魔法盾：消耗所有充能栏位中的炫纹，每消耗1个获得6/9点格挡（R6）</summary>
public class EnhancedMagicShield() : BattleMageCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R6 #3] 炫纹魔法盾（原《强化魔法盾》）：
        // 消耗充能栏位中的所有炫纹，每消耗 1 个获得 6 点格挡（升级后 9 点）。
        // 不再施加 50% 减伤（DamageReductionHalfPower），也不再施加 EnhancedMagicShieldPower。
        int blockPerChaser = IsUpgraded ? 9 : 6;
        int consumedCount = 0;

        while (BattleMageChaserService.ConsumeNextChaser(Owner) != null)
        {
            consumedCount++;

            // 安全上限，避免异常情况下出现死循环（充能栏位上限最大为 11）
            if (consumedCount >= 64)
                break;
        }

        if (consumedCount > 0)
        {
            await CreatureCmd.GainBlock(
                Owner.Creature,
                consumedCount * blockPerChaser,
                ValueProp.Unpowered,
                cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>U-11 破招：攻击敌人时，如果敌人意图为攻击，使造成的伤害提高50%（对炫纹无效），升级后费用减1（R6）</summary>
public class CounterStrike() : BattleMageCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<CounterStrikePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>U-16 武器精通：每次造成伤害时，额外造成一次30%（向上取整）伤害，不递归触发，对炫纹无效，升级后费用减1（R6）</summary>
public class PoleMastery() : BattleMageCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<PoleMasteryPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>U-20 战斗直觉：选择1/2张卡组中的能力牌放入手牌，并使其当回合费用减少1</summary>
public class BattleIntuition() : BattleMageCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var powerCards = Owner.PlayerCombatState!.DrawPile.Cards
            .Where(c => c.Type == CardType.Power)
            .ToList();

        if (powerCards.Count == 0)
            return;

        int maxSelect = Math.Min(IsUpgraded ? 2 : 1, powerCards.Count);
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, maxSelect);
        var selected = await CardSelectCmd.FromSimpleGrid(choiceContext, powerCards, Owner, prefs);

        foreach (var card in selected)
        {
            await CardPileCmd.Add(card, PileType.Hand);
            card.EnergyCost.AddThisTurn(-1);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>R-07 元素师支援：湮灭黑洞：消耗，全体附加3回合黑洞debuff，受伤+20%/40%，受单体伤害时等额传导给其他黑洞单位</summary>
public class OblivionBlackHole() : BattleMageCard(0, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int bonusPercent = IsUpgraded ? 40 : 20;
        var aliveTargets = CombatState!.Enemies.Where(e => e.IsAlive).ToList();

        foreach (var enemy in aliveTargets)
        {
            await PowerCmd.Apply<BlackHoleDebuffPower>(choiceContext, enemy, 3m, Owner.Creature, this);
            enemy.Powers.OfType<BlackHoleDebuffPower>().FirstOrDefault()?.Configure(bonusPercent);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>R-08 元素师支援：极冰盛宴：消耗，对所有敌人造成7次3点伤害，结束后施加2层虚弱与2层摧残（R6）</summary>
public class ArcticFeast() : BattleMageCard(0, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(3m, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R6 #34] 极冰盛宴：移除"每次伤害 20%/30% 概率眩晕"，
        // 改为 7 次 3 点群体伤害结束后，对所有存活敌人施加 2 层虚弱与 2 层摧残。
        for (int i = 0; i < 7; i++)
        {
            var aliveTargets = CombatState!.Enemies.Where(e => e.IsAlive).ToList();
            if (aliveTargets.Count == 0)
                break;

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }

        // [R6 #34] 7 次伤害结束后，对所有存活敌人施加 2 层虚弱（WeakPower）与 2 层摧残（DebilitatePower）
        var survivors = CombatState!.Enemies.Where(e => e.IsAlive).ToList();
        if (survivors.Count > 0)
        {
            await PowerCmd.Apply<WeakPower>(choiceContext, survivors, 2m, Owner.Creature, this);
            await PowerCmd.Apply<DebilitatePower>(choiceContext, survivors, 2m, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>R-10 魔道学者支援：反重力装置：消耗，本回合所有敌人眩晕1回合，受到的伤害减少50%，抽到此卡牌时自动打出，升级后1费（R6）</summary>
public class AntiGravityDevice() : BattleMageCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    // [R6 #33] 反重力装置：抽到此卡牌时自动打出
    public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        await base.AfterCardDrawn(choiceContext, card, fromHandDraw);

        if (card != this)
            return;

        await CardCmd.AutoPlay(choiceContext, this, null);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var aliveTargets = CombatState!.Enemies.Where(e => e.IsAlive).ToList();
        foreach (var enemy in aliveTargets)
        {
            await PowerCmd.Apply<StunnedThisTurnPower>(choiceContext, enemy, 1m, Owner.Creature, this);
            await CreatureCmd.Stun(enemy);
            await PowerCmd.Apply<DamageReductionHalfPower>(choiceContext, enemy, 1m, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}