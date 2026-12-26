using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Services;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BattleMageMod.BattleMageModCode.Cards;

/// <summary>
/// R-04 使徒化身（稀有 / 能力 / 3费 / 保留）：
/// 获得此牌时若卡组中没有贝亚娜变身，将一张贝亚娜变身加入卡组。
/// 只能在打出贝亚娜变身之后打出；最大能量+2，充能球栏位+2，清除所有debuff并获得99层人工制品，
/// 受到的所有伤害减少20%（升级后30%），获得衍生牌《一骑当千碎霸》。本回合击中次数超过15时费用变为0。
/// </summary>
public class ApostleIncarnation() : BattleMageCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override bool IsPlayable
    {
        get
        {
            if (!base.IsPlayable || Owner?.Creature == null)
                return false;

            if (Owner.Creature.HasPower<ApostleFreeCastPower>())
                return true;

            return ApostleTransformationTracker.HasTransformedBellatrix(CombatState);
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player == Owner)
        {
            RefreshDynamicZeroCost();
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await base.AfterCardPlayed(choiceContext, cardPlay);
        if (cardPlay.Card.Owner == Owner)
        {
            RefreshDynamicZeroCost();
        }
    }

    private void RefreshDynamicZeroCost()
    {
        if (Owner?.Creature == null)
            return;

        if (Owner.Creature.HasPower<ApostleFreeCastPower>())
        {
            EnergyCost.SetThisTurn(0);
            return;
        }

        int hitsThisTurn = ApostleTransformationTracker.GetHitsThisTurn(CombatState);
        if (hitsThisTurn > 15)
        {
            EnergyCost.SetThisTurn(0);
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var freeCast = Owner.Creature.GetPower<ApostleFreeCastPower>();
        if (freeCast != null)
        {
            await PowerCmd.Remove(freeCast);
        }

        // 1. 清除自身所有 Debuff
        var debuffs = Owner.Creature.Powers
            .Where(p => p.Type == PowerType.Debuff)
            .ToList();
        foreach (var debuff in debuffs)
        {
            await PowerCmd.Remove(debuff);
        }

        // 2. 当回合回复2点能量（最大能量+2由 ApostleIncarnationPower.ModifyMaxEnergy 提供），充能球栏位+2，99层人工制品，全伤减免30%
        await PlayerCmd.GainEnergy(2m, Owner);
        BattleMageChaserService.AddSlotCapacity(Owner, 2);

        await PowerCmd.Apply<ArtifactPower>(choiceContext, Owner.Creature, 99m, Owner.Creature, this);
        // [R6 #15] 使徒化身：受到的所有伤害减少 20%（未升级）/ 30%（升级后），
        // 减伤百分比直接作为 ApostleIncarnationPower 的层数（Amount）记录。
        await PowerCmd.Apply<ApostleIncarnationPower>(choiceContext, Owner.Creature, IsUpgraded ? 30m : 20m, Owner.Creature, this);

        // 3. 将衍生牌《一骑当千碎霸》加入手牌
        var finisher = CombatState!.CreateCard<OneManArmyShatter>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(finisher, PileType.Hand, Owner);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>
/// T-04 一骑当千碎霸（衍生 / 攻击 / 0费 / 群体）：
/// 对所有敌人造成50点伤害与1回合眩晕。打出后解除使徒化身与贝亚娜变身增益，并将一张贝亚娜变身与一张使徒化身加入手牌。
/// </summary>
public class OneManArmyShatter() : BattleMageTokenCard(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    // [R7 #8] T-04 一骑当千碎霸：增加保留词条
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R6 #16] T-04 一骑当千碎霸：基础伤害由 100 改为 50
        [new DamageVar(50m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var aliveTargets = CombatState!.Enemies.Where(e => e.IsAlive).ToList();

        // [R6 #16 / T-06] 消耗战斗牌组（手牌、抽牌堆、弃牌堆）中的所有《不顾一切》
        // 每消耗 1 张：对自己造成 10 点伤害，并将本次对敌人的伤害提高 100%（未升级）/ 150%（升级后）
        var playerCombatState = Owner.PlayerCombatState!;
        var disregardAllCards = playerCombatState.Hand.Cards.OfType<DisregardAll>()
            .Concat(playerCombatState.DrawPile.Cards.OfType<DisregardAll>())
            .Concat(playerCombatState.DiscardPile.Cards.OfType<DisregardAll>())
            .ToList();

        foreach (var disregardAllCard in disregardAllCards)
        {
            await CardCmd.Exhaust(choiceContext, disregardAllCard);

            // [R6 #16] 每消耗 1 张《不顾一切》，对自己造成 10 点伤害
            await CreatureCmd.Damage(
                choiceContext,
                Owner.Creature,
                10m,
                ValueProp.Unpowered,
                Owner.Creature,
                cardSource: this,
                cardPlay: cardPlay);
        }

        // [R6 #16] 每消耗 1 张《不顾一切》，对敌人的伤害提高 100%（未升级）/ 150%（升级后）
        decimal damageMultiplier = 1m + disregardAllCards.Count * (IsUpgraded ? 1.5m : 1m);
        decimal damage = DynamicVars.Damage.BaseValue * damageMultiplier;

        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        foreach (var enemy in aliveTargets.Where(e => e.IsAlive))
        {
            await PowerCmd.Apply<StunnedThisTurnPower>(choiceContext, enemy, 1m, Owner.Creature, this);
            await CreatureCmd.Stun(enemy);
        }

        // 解除使徒化身与贝亚娜变身增益
        var apostlePower = Owner.Creature.GetPower<ApostleIncarnationPower>();
        if (apostlePower != null)
        {
            await PowerCmd.Remove(apostlePower);
        }

        // 同步扣回使徒化身施加的 99 层人工制品。
        // 多人模式下 ArtifactPower 会按人数缩放（99 + 人数-1），因此最多只扣 99 层，避免扣成负数。
        var artifactPower = Owner.Creature.GetPower<ArtifactPower>();
        if (artifactPower != null && artifactPower.Amount > 0)
        {
            int removeAmount = Math.Min((int)artifactPower.Amount, 99);
            if (artifactPower.Amount <= removeAmount)
            {
                await PowerCmd.Remove(artifactPower);
            }
            else
            {
                await PowerCmd.Apply<ArtifactPower>(
                    choiceContext, Owner.Creature, -removeAmount, Owner.Creature, this);
            }
        }

        // 同步收回使徒化身增加的 2 个充能球栏位
        BattleMageChaserService.RemoveSlotCapacity(Owner, 2);

        // [R6 #14] 《不顾一切》被消耗后，同步返还其占用的生命上限（每张 10 点）
        await DisregardAllService.SyncMaxHp(choiceContext, Owner);

        await ApostleTransformationTracker.ClearTransformations(CombatState, Owner);

        // 将一张贝亚娜变身与一张使徒化身加入手牌
        var bellatrix = CombatState.CreateCard<BellatrixTransformation>(Owner);
        var apostle = CombatState.CreateCard<ApostleIncarnation>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(bellatrix, PileType.Hand, Owner);
        await CardPileCmd.AddGeneratedCardToCombat(apostle, PileType.Hand, Owner);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>
/// U-13 复活药水（罕见 / 技能 / 0费 / 自身）：
/// 打出此牌后从卡组中移除，本场战斗阵亡时回复25%生命，回复1点能量并抽一张牌。
/// </summary>
public class ResurrectionPotionCard() : BattleMageCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.RemoveFromDeck(this);
        await PowerCmd.Apply<ResurrectionPotionPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>
/// U-19 刷深渊（罕见 / 技能 / 1费 / 单体 / 消耗）：
/// 选择一名敌人，使其最大血量翻倍并回满生命，力量+15。击杀后战斗结束按概率获得金币或遗物。
/// </summary>
public class AbyssGrind() : BattleMageCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target;
        if (target == null || !target.IsAlive)
            return;

        int doubledMaxHp = target.MaxHp * 2;
        await CreatureCmd.SetMaxHp(target, doubledMaxHp);
        await CreatureCmd.Heal(target, doubledMaxHp - target.CurrentHp);
        await PowerCmd.Apply<StrengthPower>(choiceContext, target, 15m, Owner.Creature, this);
        await PowerCmd.Apply<AbyssTargetPower>(choiceContext, target, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>
/// R-11 复活币（稀有 / 能力 / 0费 / 自身或友方）：
/// 给目标添加复活币BUFF，本场战斗死亡后复活并回复100%生命值、获得3点能量、抽5张牌，触发后从卡组中移除该卡牌。
/// </summary>
public class ResurrectionCoin() : BattleMageCard(0, CardType.Power, CardRarity.Rare, TargetType.AnyPlayer)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? Owner.Creature;
        var power = await PowerCmd.Apply<ResurrectionCoinPower>(choiceContext, target, 1m, Owner.Creature, this);
        power?.BindSourceCard(this, Owner);
    }

    protected override void OnUpgrade()
    {
    }
}