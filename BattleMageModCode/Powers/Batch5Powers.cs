using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BattleMageMod.BattleMageModCode.Powers;

/// <summary>
/// U-21 炫纹腐蚀（玩家能力）：炫纹每击中敌人 1 次，使目标受到的炫纹伤害增加 {Amount}%（1%/2%）。
/// </summary>
public class ChaserCorrosionPower : BattleMagePower
{
    public override PowerType Type => PowerType.Buff;

    // [R6 #9] 能力层数即为"每次命中增加的百分比"，不随重复施加而叠加
    public override PowerStackType StackType => PowerStackType.None;
}

/// <summary>
/// U-21 炫纹腐蚀（敌人负面状态）：受到的炫纹伤害增加 {Amount}%，
/// 层数即目标累计承受的炫纹易伤百分比。
/// </summary>
public class ChaserCorrosionDebuffPower : BattleMagePower
{
    public override PowerType Type => PowerType.Debuff;

    // [R6 #9] 每次炫纹命中都会累加百分比，因此使用可叠加的层数
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>
/// R-12 蓄力：使每回合打出的第一张攻击牌额外打出一次。
/// 通过 CardModel.GeneratePlayCount -> Hook.ModifyCardPlayCount 钩子实现，
/// 计数的是"本回合已开始的攻击牌打出次数"，并用 _grantedThisTurn 防止额外打出被无限递归。
/// </summary>
public class ChargeUpPower : BattleMagePower
{
    private bool _grantedThisTurn;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.None;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        // [R6 #20] 每回合只对打出的第一张攻击牌生效一次
        // 1) 本回合已经触发过则不再追加，避免"额外打出"递归触发自身；
        // 2) 必须是自身打出的攻击牌；
        // 3) 本回合尚未打出过任何攻击牌。
        if (_grantedThisTurn)
            return playCount;

        if (card.Owner.Creature != Owner || card.Type != CardType.Attack)
            return playCount;

        int attacksPlayedThisTurn = CombatManager.Instance.History.CardPlaysStarted.Count(e =>
            e.Actor == Owner &&
            e.CardPlay.IsFirstInSeries &&
            e.HappenedThisTurn(CombatState) &&
            e.CardPlay.Card.Type == CardType.Attack);

        if (attacksPlayedThisTurn >= 1)
            return playCount;

        _grantedThisTurn = true;
        return playCount + 1;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature == Owner)
        {
            // [R6 #20] 新回合开始时重置"已触发"标记，使每回合都能对第一张攻击牌生效
            _grantedThisTurn = false;
        }
    }
}
