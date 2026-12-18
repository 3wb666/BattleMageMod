using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Cards;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Relics;

/// <summary>Boss替换遗物：尼乌的战斗手套（11栏位，命中3次得无属性炫纹，进入第3阶段若无贝亚娜则补贝亚娜+使徒化身）</summary>
public class NiuBattleGloves : BattleMageRelic
{
    private int _hitCounter;

    public override RelicRarity Rarity => RelicRarity.Starter;
    public override bool ShowCounter => true;

    public override int DisplayAmount => _hitCounter;

    public override Task BeforeCombatStart()
    {
        BattleMageCombatTracker.Clear(Owner.Creature.CombatState);
        BattleMageChaserService.EnsureSlotCapacity(Owner, 11);
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner)
        {
            BattleMageCombatTracker.ResetTurn(Owner.Creature.CombatState);
            ApostleTransformationTracker.ResetTurnHits(Owner.Creature.CombatState);
        }
        return Task.CompletedTask;
    }

    // [R6 #11] 移除此处把《炫纹聚合》从抽牌堆/弃牌堆拉回手牌的硬编码。
    // 《炫纹聚合》改为在《炫纹发射》每打出2次时，由
    // BattleMageChaserService.HandleChaserLauncherPlayedAsync 放入手牌。

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (dealer != Owner.Creature || target.Side == Owner.Creature.Side)
            return;

        // 排除炫纹自身造成的伤害（Unpowered）以及《炫纹发射》本身
        if (!props.HasFlag(ValueProp.Move) || cardSource is ChaserLauncher)
            return;

        var stats = BattleMageCombatTracker.Get(Owner.Creature.CombatState);
        stats.TurnHitCount++;
        stats.CombatHitCount++;
        stats.ChaserLauncherReady = true;
        ApostleTransformationTracker.RecordHit(Owner.Creature.CombatState);

        _hitCounter++;
        InvokeDisplayAmountChanged();

        if (_hitCounter >= 3)
        {
            _hitCounter = 0;
            InvokeDisplayAmountChanged();
            Flash();
            await BattleMageChaserService.ChannelChaser<NeutralChaserOrb>(choiceContext, Owner);
        }
    }

    public override async Task AfterRoomEntered(AbstractRoom room)
    {
        // 进入第3阶段（CurrentActIndex == 2）时检查卡组
        if (Owner.RunState.CurrentActIndex == 2)
        {
            var bellatrixModel = ModelDb.AllCards.FirstOrDefault(c => c.Id.Entry == "BATTLEMAGEMOD_BELLATRIX_TRANSFORMATION");
            if (bellatrixModel != null)
            {
                bool hasBellatrix = Owner.Deck.Cards.Any(c => c.Id == bellatrixModel.Id);
                if (!hasBellatrix)
                {
                    Flash();
                    await CardPileCmd.Add(Owner.RunState.CreateCard(bellatrixModel, Owner), PileType.Deck);

                    var apostleModel = ModelDb.AllCards.FirstOrDefault(c => c.Id.Entry == "BATTLEMAGEMOD_APOSTLE_INCARNATION");
                    if (apostleModel != null)
                    {
                        await CardPileCmd.Add(Owner.RunState.CreateCard(apostleModel, Owner), PileType.Deck);
                    }
                }
            }
        }
    }
}