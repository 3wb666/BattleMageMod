using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Cards;

/// <summary>
/// C-23 炫纹燃烧（普通 / 技能 / 1费 / 自身）：
/// 消耗至多 3 个炫纹；每消耗 1 个，可选择手牌中至多 1 张牌消耗，每消耗 1 张手牌抽 1 张牌。
/// 升级：1费 → 0费。
/// </summary>
public class ChaserBurn() : BattleMageCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R6 #5] C-23 炫纹燃烧：消耗至多 3 个炫纹（优先消耗最早生成的炫纹）
        int consumedChasers = 0;
        for (int i = 0; i < 3; i++)
        {
            if (BattleMageChaserService.ConsumeNextChaser(Owner) == null)
                break;

            consumedChasers++;
        }

        if (consumedChasers <= 0)
            return;

        // [R6 #5] 每消耗 1 个炫纹可选择手牌中 1 张牌消耗，最多选 consumedChasers 张（允许少选或 0 张）
        var handCards = Owner.PlayerCombatState!.Hand.Cards.ToList();
        if (handCards.Count == 0)
            return;

        int maxSelect = Math.Min(consumedChasers, handCards.Count);
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 0, maxSelect);
        var selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, handCards, Owner, prefs)).ToList();

        // [R6 #5] 对选中的每张手牌执行消耗
        int exhaustedCount = 0;
        foreach (var card in selected)
        {
            await CardCmd.Exhaust(choiceContext, card);
            exhaustedCount++;
        }

        // [R6 #5] 每消耗 1 张手牌抽 1 张牌（按实际消耗数量）
        if (exhaustedCount > 0)
        {
            await CardPileCmd.Draw(choiceContext, exhaustedCount, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        // [R6 #5] C-23 炫纹燃烧：升级后费用减 1（1 → 0）
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>
/// C-24 炫纹连击（普通 / 攻击 / 1费 / 单体）：
/// 充能栏位中每有 1 种类型的炫纹，就造成 1 次 5/7 点伤害；如果有 5 种，则将攻击次数变为 10 次。
/// </summary>
public class ChaserCombo() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R6 #6] C-24 炫纹连击：基础伤害 5，升级 +2（5/7）
        [new DamageVar(5m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        // [R6 #6] 统计充能栏位中不同类型的炫纹数量（无属性/冰/火/光/暗 共 5 种）
        int distinctCount = Owner.PlayerCombatState!.OrbQueue.Orbs
            .OfType<BattleMageChaserOrb>()
            .Select(orb => orb.GetType())
            .Distinct()
            .Count();

        // [R6 #6] 没有炫纹时安全跳过，不造成伤害
        if (distinctCount <= 0)
            return;

        // [R6 #6] 有 5 种类型时，攻击次数变为 10 次；否则攻击 distinctCount 次
        int hits = distinctCount >= 5 ? 10 : distinctCount;

        for (int i = 0; i < hits; i++)
        {
            if (!cardPlay.Target.IsAlive)
                break;

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        // [R6 #6] C-24 炫纹连击：升级后伤害 +2（5 → 7）
        DynamicVars.Damage.UpgradeValueBy(2m);
    }
}

/// <summary>
/// C-25 炫纹续航（普通 / 技能 / 2费 / 自身）：
/// 选择抽牌堆、弃牌堆中各 1 张卡牌放入手牌中。升级后：选择的卡牌本回合费用减 1。
/// </summary>
public class ChaserSustain() : BattleMageCard(2, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var playerCombatState = Owner.PlayerCombatState!;
        var selected = new List<CardModel>();

        // [R6 #22] 从抽牌堆选择 1 张卡牌（抽牌堆为空则跳过本次选择）
        if (playerCombatState.DrawPile.Cards.Count > 0)
        {
            var drawPrefs = new CardSelectorPrefs(SelectionScreenPrompt, 1);
            var fromDrawPile = await CardSelectCmd.FromCombatPile(
                choiceContext, playerCombatState.DrawPile, Owner, drawPrefs);
            selected.AddRange(fromDrawPile);
        }

        // [R6 #22] 从弃牌堆选择 1 张卡牌（弃牌堆为空则跳过本次选择）
        if (playerCombatState.DiscardPile.Cards.Count > 0)
        {
            var discardPrefs = new CardSelectorPrefs(SelectionScreenPrompt, 1);
            var fromDiscardPile = await CardSelectCmd.FromCombatPile(
                choiceContext, playerCombatState.DiscardPile, Owner, discardPrefs);
            selected.AddRange(fromDiscardPile);
        }

        foreach (var card in selected)
        {
            await CardPileCmd.Add(card, PileType.Hand);

            // [R6 #22] 升级后：被移入手牌的卡牌本回合费用减 1
            // （CardEnergyCost 内部会把费用钳制到 0，不会出现负费用）
            if (IsUpgraded)
            {
                card.EnergyCost.AddThisTurn(-1);
            }
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>
/// U-21 炫纹腐蚀（罕见 / 能力 / 1费 / 自身）：
/// 炫纹每击中敌人 1 次，使目标受到的炫纹伤害增加 1%/2%。
/// </summary>
public class ChaserCorrosion() : BattleMageCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R6 #9] U-21 炫纹腐蚀：每次炫纹命中使目标受到的炫纹伤害增加 1%（升级后 2%）
        await PowerCmd.Apply<ChaserCorrosionPower>(
            choiceContext,
            Owner.Creature,
            IsUpgraded ? 2m : 1m,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>
/// U-22 战斗预知（罕见 / 技能 / 0费 / 自身）：
/// 将抽牌堆中最多 3 张牌变化为衍生牌《炫纹能量》。
/// </summary>
public class BattleForesight() : BattleMageCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var drawPile = Owner.PlayerCombatState!.DrawPile;
        if (drawPile.Cards.Count == 0)
            return;

        // [R6 #17] U-22 战斗预知：从抽牌堆中选择至多 3 张牌（可少选或 0 张）
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 0, 3);
        var selected = (await CardSelectCmd.FromCombatPile(choiceContext, drawPile, Owner, prefs)).ToList();

        // [R6 #17] 将选中的牌变化为衍生牌《炫纹能量》（卡牌变形 API）
        foreach (var card in selected)
        {
            await CardCmd.TransformTo<ChaserEnergy>(card);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>
/// R-12 蓄力（稀有 / 能力 / 2费 / 自身）：
/// 使每回合打出的第一张攻击牌额外打出一次。升级：2费 → 1费。
/// </summary>
public class ChargeUp() : BattleMageCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R6 #20] R-12 蓄力：使每回合打出的第一张攻击牌额外打出一次
        await PowerCmd.Apply<ChargeUpPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        // [R6 #20] R-12 蓄力：升级后费用减 1（2 → 1）
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>
/// R-12 力量狂暴（稀有 / 技能 / 1费 / 自身）：
/// 编号说明：R6/R7 蓝图中《力量狂暴》与《蓄力》同标为 R-12（蓝图笔误，重复编号），
/// 此处按蓝图保持 R-12；R-13 为 R7 新增的《属性狂暴》。
/// 自身每拥有 1 种增益 BUFF，对自己造成 5 点伤害，增加 1 点力量。升级：1费 → 0费。
/// </summary>
public class StrengthFrenzy() : BattleMageCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R6 #21] R-12 力量狂暴：统计自身增益 BUFF 的"种类数"（按能力类型去重，而非层数总和）
        int buffCount = Owner.Creature.Powers
            .Where(p => p.Type == PowerType.Buff)
            .Select(p => p.GetType())
            .Distinct()
            .Count();

        if (buffCount <= 0)
            return;

        // [R6 #21] 每拥有 1 种增益 BUFF，对自身造成 5 点伤害
        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            5m * buffCount,
            ValueProp.Unpowered,
            Owner.Creature,
            cardSource: this,
            cardPlay: cardPlay);

        // [R6 #21] 每拥有 1 种增益 BUFF，增加 1 点力量
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, buffCount, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        // [R6 #21] R-12 力量狂暴：升级后费用减 1（1 → 0）
        EnergyCost.UpgradeBy(-1);
    }
}
