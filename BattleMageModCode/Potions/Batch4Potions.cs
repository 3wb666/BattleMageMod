using BattleMageMod.BattleMageModCode.Cards;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using System.Threading.Tasks;

namespace BattleMageMod.BattleMageModCode.Potions;

/// <summary>专属药水 1：炫纹补充（普通）：获得冰、火、光、暗、无属性炫纹各一个</summary>
public class ChaserRefillPotion : BattleMagePotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await OrbCmd.Channel<IceChaserOrb>(choiceContext, Owner);
        await OrbCmd.Channel<FireChaserOrb>(choiceContext, Owner);
        await OrbCmd.Channel<LightChaserOrb>(choiceContext, Owner);
        await OrbCmd.Channel<DarkChaserOrb>(choiceContext, Owner);
        await OrbCmd.Channel<NeutralChaserOrb>(choiceContext, Owner);
    }
}

/// <summary>专属药水 2：使徒能量（罕见）：将一张使徒化身放入手牌中，本回合可以无视前置条件免费打出</summary>
public class ApostleEnergyPotion : BattleMagePotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await PowerCmd.Apply<ApostleFreeCastPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);

        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
            return;

        var card = combatState.CreateCard<ApostleIncarnation>(Owner);
        card.EnergyCost.SetThisTurn(0);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
    }
}