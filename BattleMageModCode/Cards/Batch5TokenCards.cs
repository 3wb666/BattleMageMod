using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Cards;

/// <summary>
/// T-05 炫纹能量（衍生 / 技能 / 0费 / 自身 / 保留）：
/// 消耗 2/1 个充能栏位中的炫纹，回复 1 点能量，抽 1 张牌。
/// </summary>
public class ChaserEnergy() : BattleMageTokenCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    // [R6 #13] T-05 炫纹能量：此牌带有"保留"词条
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override bool IsPlayable
    {
        get
        {
            var owner = Owner;
            if (!base.IsPlayable || owner is null || owner.Creature is null)
                return false;

            // [R6 #13] 仅在充能栏位中的炫纹数量足够时才可以打出（未升级需要2个，升级后1个）
            int required = IsUpgraded ? 1 : 2;
            // PlayerCombatState 为可空属性（战斗外为 null），此处按 0 处理避免空引用
            int orbCount = owner.PlayerCombatState?.OrbQueue.Orbs.Count ?? 0;
            return orbCount >= required;
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R6 #13] T-05 炫纹能量：消耗 2/1 个充能栏位中的炫纹
        int consumeCount = IsUpgraded ? 1 : 2;
        for (int i = 0; i < consumeCount; i++)
        {
            if (BattleMageChaserService.ConsumeNextChaser(Owner) == null)
                break;
        }

        // [R6 #13] T-05 炫纹能量：回复 1 点能量并抽 1 张牌
        await PlayerCmd.GainEnergy(1m, Owner);
        await CardPileCmd.Draw(choiceContext, 1m, Owner);
    }

    protected override void OnUpgrade()
    {
    }
}

/// <summary>
/// T-06 不顾一切（衍生 / 状态 / -2费 / 不可打出）：
/// 卡组中每有 1 张《不顾一切》，使生命上限减少 10 点。
///
/// 生命上限联动实现（见 DisregardAllService）：
/// 以"战斗牌组（手牌/抽牌堆/弃牌堆）中《不顾一切》的数量 × 10"作为目标扣减值，
/// 记录已扣减量并按差额补扣/返还，因此每张《不顾一切》恰好对应 10 点生命上限，
/// 当它被消耗或移出战斗牌组时会立即返还对应的生命上限。
/// </summary>
public class DisregardAll() : BattleMageTokenCard(-2, CardType.Status, CardRarity.Token, TargetType.Self)
{
    // [R6 #14] T-06 不顾一切：状态牌且不可打出（-2 费）
    // [R7 #9] T-06 不顾一切：增加保留词条
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable, CardKeyword.Retain];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        return Task.CompletedTask;
    }

    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        await base.AfterCardChangedPiles(card, oldPileType, clonedBy);

        // [R6 #14] 《不顾一切》在手牌/抽牌堆/弃牌堆之间移动、或被消耗移出战斗牌组时，
        // 重新同步"每张扣除 10 点生命上限"的联动效果。
        if (card is DisregardAll)
        {
            await DisregardAllService.SyncMaxHp(new BlockingPlayerChoiceContext(), Owner);
        }
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        // [R6 #14] 战斗结束时自动返还《不顾一切》临时扣减的生命上限。
        // 战斗结束时临时牌堆会被销毁、其中的《不顾一切》随之消失，因此必须在此补回尚未返还的扣减值，
        // 否则这部分生命上限损失会残留到后续战斗。这里不依赖遗物是否在场，只要存在《不顾一切》即可兜底。
        await DisregardAllService.RestoreOnCombatEnd(Owner);
    }

    protected override void OnUpgrade()
    {
    }
}
