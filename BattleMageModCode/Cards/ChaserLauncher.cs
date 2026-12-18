using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Cards;

public class ChaserLauncher() : BattleMageCard(0, CardType.Skill, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override bool IsPlayable
    {
        get
        {
            if (Owner?.Creature?.CombatState == null)
                return false;

            // [Fix] 改用 ChaserLauncherReady 判定是否可打出：TurnHitCount 本回合只增不减，
            // 直接用它会导致《炫纹发射》在本回合内可无限次打出。
            var stats = BattleMageCombatTracker.Get(Owner.Creature.CombatState);
            return stats.ChaserLauncherReady && Owner.PlayerCombatState.OrbQueue.Orbs.Count > 0;
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [Fix] 打出后立即消耗本次触发资格，需要再打出其他攻击牌命中敌人才能再次使用
        BattleMageCombatTracker.Get(Owner.Creature.CombatState!).ChaserLauncherReady = false;

        int launchCount = IsUpgraded ? 2 : 1;
        for (int i = 0; i < launchCount; i++)
        {
            bool launched = await BattleMageChaserService.LaunchNextChaser(choiceContext, Owner, cardPlay.Target);
            if (!launched)
                break;
        }
    }

    protected override CardLocation GetResultLocationForCardPlay()
    {
        CardLocation result = base.GetResultLocationForCardPlay();
        return result.pileType == PileType.Discard
            ? new CardLocation(result.player, PileType.Hand, result.position)
            : result;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player == Owner && Pile?.Type is PileType.Draw or PileType.Discard)
        {
            await CardPileCmd.Add(this, PileType.Hand);
        }
    }

    protected override void OnUpgrade()
    {
    }
}
