using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Cards;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Powers;

/// <summary>C-07 炫纹爆弹易伤：持续3/4回合，受到的炫纹伤害增加50%</summary>
public class ChaserBombDebuffPower : BattleMagePower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEndLate(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEndLate(choiceContext, side, participants);
        if (side == Owner.Side)
        {
            if (Amount <= 1)
                await PowerCmd.Remove(this);
            else
                await PowerCmd.Decrement(this);
        }
    }
}

/// <summary>C-21 元素精通：光/暗/冰/火四种炫纹每首次发射其中一种，获得1点力量与1点集中</summary>
public class ElementalMasteryPower : BattleMagePower
{
    private readonly HashSet<Type> _triggeredElements = [];

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public async Task OnChaserLaunchedAsync(PlayerChoiceContext choiceContext, Type orbType)
    {
        if (orbType == typeof(NeutralChaserOrb))
            return;

        if (_triggeredElements.Add(orbType))
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null);
            await PowerCmd.Apply<FocusPower>(choiceContext, Owner, Amount, Owner, null);
            Batch2CombatTracker.SyncStrength(CombatState, Owner.Player!);
        }
    }
}

/// <summary>U-03 / U-04 煌龙形态：本回合所有单体攻击变成群体攻击</summary>
public class SingleToAoeTurnPower : BattleMagePower
{
    private bool _isSplashing;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await base.AfterCardPlayed(choiceContext, cardPlay);

        if (_isSplashing ||
            cardPlay.Card.Owner.Creature != Owner ||
            cardPlay.Card.Type != CardType.Attack ||
            cardPlay.Card.TargetType != TargetType.AnyEnemy ||
            cardPlay.Target == null ||
            !cardPlay.Card.DynamicVars.ContainsKey("Damage"))
        {
            return;
        }

        var otherEnemies = CombatState.Enemies
            .Where(e => e.IsAlive && e != cardPlay.Target)
            .ToList();
        if (otherEnemies.Count == 0)
            return;

        int hitCount = cardPlay.Card switch
        {
            DoubleHammer => 2,
            AzureSkyAssault => 3,
            // [R6 #8] 流星闪影击攻击次数改为 5/7，溅射次数同步
            MeteorDash m => m.IsUpgraded ? 7 : 5,
            _ => 1
        };

        _isSplashing = true;
        try
        {
            decimal baseDamage = cardPlay.Card.DynamicVars.Damage.BaseValue;
            foreach (var enemy in otherEnemies)
            {
                if (!enemy.IsAlive)
                    continue;

                await DamageCmd.Attack(baseDamage)
                    .WithHitCount(hitCount)
                    .FromCard(cardPlay.Card, null)
                    .Targeting(enemy)
                    .WithHitFx("vfx/vfx_attack_slash")
                    .Execute(choiceContext);
            }
        }
        finally
        {
            _isSplashing = false;
        }
    }

    public override async Task AfterSideTurnEndLate(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEndLate(choiceContext, side, participants);
        if (side == Owner.Side)
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>U-06 炫纹守护：每打出一个炫纹，获得3/4点格挡</summary>
public class ChaserGuardPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>U-07 战斗狂：每击中敌人3次，获得3/4点格挡</summary>
public class BattleManiacPower : BattleMagePower
{
    private int _hitCounter;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature dealer,
        DamageResult result,
        ValueProp props,
        Creature? target,
        CardModel? cardSource)
    {
        await base.AfterDamageGiven(choiceContext, dealer, result, props, target, cardSource);

        if (dealer == Owner && target != null && target != Owner && props.HasFlag(ValueProp.Move))
        {
            _hitCounter++;
            if (_hitCounter >= 3)
            {
                _hitCounter -= 3;
                await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
            }
        }
    }
}

/// <summary>R-02 炫纹进化：所有炫纹伤害降低为20%（向上取整），攻击次数变成5</summary>
public class ChaserEvolutionPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;
}