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

namespace BattleMageMod.BattleMageModCode.Powers;

/// <summary>B-03 龙花霸：使下一张天击、落花掌、碎霸费用减1，触发后消耗1层</summary>
public class DragonFangBuffPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        if (Amount > 0 && card.Owner.Creature == Owner &&
            (card is SkyAssault or PalmBlast or FullSwing) && originalCost >= 0m)
        {
            modifiedCost = originalCost > 0m ? originalCost - 1m : 0m;
            return true;
        }

        modifiedCost = originalCost;
        return false;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await base.AfterCardPlayed(choiceContext, cardPlay);
        if (cardPlay.Card.Owner.Creature == Owner &&
            cardPlay.Card is SkyAssault or PalmBlast or FullSwing)
        {
            if (Amount <= 1)
                await PowerCmd.Remove(this);
            else
                await PowerCmd.Decrement(this);
        }
    }
}

/// <summary>C-13 魔法书：接下来若干回合开始时获得1点能量</summary>
public class MagicBookPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner)
        {
            await PlayerCmd.GainEnergy(1m, player);
            if (Amount <= 1)
                await PowerCmd.Remove(this);
            else
                await PowerCmd.Decrement(this);
        }
    }
}

/// <summary>U-14 加速精灵：接下来若干回合开始时额外抽2张牌</summary>
public class HasteSpiritPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner)
        {
            await CardPileCmd.Draw(choiceContext, 2m, player);
            if (Amount <= 1)
                await PowerCmd.Remove(this);
            else
                await PowerCmd.Decrement(this);
        }
    }
}

/// <summary>R-09 临时力量削减恢复：回合结束时恢复等量力量并移除</summary>
public class TempStrengthLossPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEndLate(
            PlayerChoiceContext choiceContext,
            CombatSide side,
            IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEndLate(choiceContext, side, participants);
        if (side == Owner.Side)
        {
            decimal restore = Amount;
            await PowerCmd.Remove(this);
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, restore, Owner, null);
        }
    }
}

/// <summary>R-09 感电：持续3/5回合，每次受到攻击额外受到3/4点伤害</summary>
public class ShockedColliderPower : BattleMagePower
{
    private readonly List<(int RemainingTurns, int BonusDamage)> _entries = [];

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public void InitializeApplication(int turns, int bonusDamage)
    {
        _entries.Clear();
        _entries.Add((turns, bonusDamage));
    }

    public void AddApplication(int turns, int bonusDamage)
    {
        _entries.Add((turns, bonusDamage));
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

        // 仅响应有效攻击伤害（props 含 Move），自身额外电击使用 Unpowered 避免死循环
        if (target == Owner && result.UnblockedDamage > 0 && props.HasFlag(ValueProp.Move))
        {
            int totalBonus = _entries.Sum(e => e.BonusDamage);
            if (totalBonus > 0 && Owner.IsAlive)
            {
                await CreatureCmd.Damage(
                    choiceContext,
                    Owner,
                    totalBonus,
                    ValueProp.Unpowered,
                    dealer ?? Owner,
                    cardSource: null,
                    cardPlay: null);
            }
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
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                var (turns, dmg) = _entries[i];
                if (turns <= 1)
                    _entries.RemoveAt(i);
                else
                    _entries[i] = (turns - 1, dmg);
            }

            if (_entries.Count == 0)
            {
                await PowerCmd.Remove(this);
            }
            else if (Amount > 1)
            {
                await PowerCmd.Decrement(this);
            }
        }
    }
}
