using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Cards;

/// <summary>
/// U-23 炫纹集中（罕见 / 技能 / 0 费 / 自身 / 保留）：
/// 统计充能栏位中不同类型的炫纹种类数（无属性/光/暗/冰/火 共 5 种），
/// 本回合增加 种类数 × (1/2) 点集中；本回合结束时回收本次增加的集中。
/// </summary>
public class ChaserFocus() : BattleMageCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    // [R7 #10] U-23 炫纹集中：保留词条
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R7 #10] 统计充能栏位中不同类型的炫纹数量（无属性/冰/火/光/暗 共 5 种）
        int distinctCount = Owner.PlayerCombatState!.OrbQueue.Orbs
            .OfType<BattleMageChaserOrb>()
            .Select(orb => orb.GetType())
            .Distinct()
            .Count();

        if (distinctCount <= 0)
            return;

        // [R7 #10] 每种炫纹增加 1 点集中（升级后每种 2 点）
        int perType = IsUpgraded ? 2 : 1;
        int focusGain = distinctCount * perType;

        // [R7 #10] 增加本回合的集中，并用临时集中回收能力记录待回收量（本回合结束时回收）
        await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, focusGain, Owner.Creature, this);
        await PowerCmd.Apply<TempFocusDecayPower>(choiceContext, Owner.Creature, focusGain, Owner.Creature, this);
    }
}

/// <summary>
/// R-13 属性狂暴（稀有 / 技能 / 2 费，升级后 1 费 / 自身）：
/// 使之后所有炫纹打出时附加额外效果：
/// 无属性：目标本回合受到的炫纹伤害提高 50%；
/// 光属性：目标获得 1 回合感电（每次受到攻击额外受到 3/4 点伤害）；
/// 火属性：目标获得 1 层灼烧（下回合开始造成 5/7 点伤害后消耗）；
/// 冰属性：目标减少 1/2 点临时力量（持有者回合结束时恢复）；
/// 暗属性：目标获得 3/5 层灾厄。
/// </summary>
public class ElementalFrenzy() : BattleMageCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // [R7 #11] 记录数值档位：1 = 基础，2 = 强化（升级后）
        await PowerCmd.Apply<ElementalFrenzyPower>(
            choiceContext,
            Owner.Creature,
            IsUpgraded ? 2m : 1m,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        // [R7 #11] R-13 属性狂暴：基础费用 2 → 1
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>
/// C-26 额外连击（普通 / 攻击 / 0 费 / 单体）：
/// 造成 4/7 点伤害；《炫纹发射》每打出 3 次，将此牌从抽牌堆/弃牌堆移入手牌。
/// </summary>
public class ExtraCombo() : BattleMageCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        // [R7 #12] C-26 额外连击：基础伤害 4，升级 +3（4/7）
        [new DamageVar(4m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        // [R7 #12] C-26 额外连击：伤害 4 → 7
        DynamicVars.Damage.UpgradeValueBy(3m);
    }
}
