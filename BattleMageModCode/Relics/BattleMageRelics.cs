using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Relics;

/// <summary>炫纹大师徽章（罕见）：战斗开始时炫纹槽位+1；每发射5个炫纹，获得1点能量并抽1张牌</summary>
public class ChaserMasterEmblem : BattleMageRelic
{
    private int _launchCounter;
    private bool _slotGrantedThisCombat;

    public override RelicRarity Rarity => RelicRarity.Uncommon;

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner)
            return;

        if (!_slotGrantedThisCombat)
        {
            _slotGrantedThisCombat = true;
            _launchCounter = 0;
            Flash();
            BattleMageChaserService.AddSlotCapacity(Owner, 1);

            BattleMageChaserService.OnChaserLaunched -= HandleChaserLaunched;
            BattleMageChaserService.OnChaserLaunched += HandleChaserLaunched;
        }

        await Task.CompletedTask;
    }

    private async Task HandleChaserLaunched(PlayerChoiceContext choiceContext, Player player, OrbModel orb)
    {
        if (player != Owner)
            return;

        _launchCounter++;
        if (_launchCounter >= 5)
        {
            _launchCounter = 0;
            Flash();
            await PlayerCmd.GainEnergy(1m, Owner);
            await CardPileCmd.Draw(choiceContext, 1m, Owner);
        }
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _slotGrantedThisCombat = false;
        _launchCounter = 0;
        BattleMageChaserService.OnChaserLaunched -= HandleChaserLaunched;
        return Task.CompletedTask;
    }
}

/// <summary>使徒之矛（稀有）：每回合打出的第1张攻击牌后，获得1点力量并生成1个随机元素炫纹</summary>
public class ApostleSpear : BattleMageRelic
{
    private bool _triggeredThisTurn;

    public override RelicRarity Rarity => RelicRarity.Rare;

    public override Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner)
            _triggeredThisTurn = false;

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_triggeredThisTurn || cardPlay.Card.Owner != Owner || cardPlay.Card.Type != CardType.Attack)
            return;

        _triggeredThisTurn = true;
        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
        await BattleMageChaserService.ChannelRandomElementalChaser(choiceContext, Owner);
    }
}

/// <summary>元素谐振器（Boss）：战斗开始第1回合，依次生成冰、火、光、暗属性炫纹各1个</summary>
public class ElementalPendulum : BattleMageRelic
{
    private bool _triggeredThisCombat;

    public override RelicRarity Rarity => RelicRarity.Rare;

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || _triggeredThisCombat)
            return;

        _triggeredThisCombat = true;
        Flash();
        await BattleMageChaserService.ChannelChaser<IceChaserOrb>(choiceContext, Owner);
        await BattleMageChaserService.ChannelChaser<FireChaserOrb>(choiceContext, Owner);
        await BattleMageChaserService.ChannelChaser<LightChaserOrb>(choiceContext, Owner);
        await BattleMageChaserService.ChannelChaser<DarkChaserOrb>(choiceContext, Owner);
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _triggeredThisCombat = false;
        return Task.CompletedTask;
    }
}