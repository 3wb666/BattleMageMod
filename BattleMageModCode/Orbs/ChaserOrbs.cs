using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using BattleMageMod.BattleMageModCode.Powers;
using STS2RitsuLib.Scaffolding.Content;

namespace BattleMageMod.BattleMageModCode.Orbs;

/// <summary>无属性炫纹：3伤害，抽1张牌</summary>
public class NeutralChaserOrb : BattleMageChaserOrb
{
    protected override decimal BaseEvokeDamage => 3m;
    public override Color DarkenedColor => Colors.LightGray;
    protected override string IconFileName => "glass_orb";
    public override string? CustomVisualsScenePath => "res://scenes/orbs/orb_visuals/glass_orb.tscn";

    public override async Task<IEnumerable<Creature>> Evoke(PlayerChoiceContext choiceContext)
    {
        var targets = await DealChaserSingleDamage(choiceContext);
        await CardPileCmd.Draw(choiceContext, 1m, Owner);
        return targets;
    }
}

/// <summary>冰属性炫纹：3伤害，获得3层覆甲（R6）</summary>
public class IceChaserOrb : BattleMageChaserOrb
{
    protected override decimal BaseEvokeDamage => 3m;
    public override Color DarkenedColor => Colors.DeepSkyBlue;
    protected override string IconFileName => "frost_orb";
    public override string? CustomVisualsScenePath => "res://scenes/orbs/orb_visuals/frost_orb.tscn";

    public override async Task<IEnumerable<Creature>> Evoke(PlayerChoiceContext choiceContext)
    {
        var targets = await DealChaserSingleDamage(choiceContext);

        // [R6 #1] 冰属性炫纹：3点单体伤害，获得 3 层覆甲（R6 将覆甲层数由 4 层下调为 3 层）
        await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, 3m, Owner.Creature, null);
        return targets;
    }
}

/// <summary>火属性炫纹：4点单体伤害，打出后本场战斗获得1点力量与1点集中，不可叠加（R6/R7）</summary>
public class FireChaserOrb : BattleMageChaserOrb
{
    // [R7 #3] 火属性炫纹：由纯增益恢复为造成 4 点单体伤害，炫纹伤害数值由 0 → 4
    protected override decimal BaseEvokeDamage => 4m;

    public override Color DarkenedColor => Colors.OrangeRed;
    protected override string IconFileName => "plasma_orb";
    public override string? CustomVisualsScenePath => "res://scenes/orbs/orb_visuals/plasma_orb.tscn";

    public override async Task<IEnumerable<Creature>> Evoke(PlayerChoiceContext choiceContext)
    {
        // [R7 #3] 火属性炫纹：打出时造成 4 点单体伤害（复用炫纹单体伤害管线：
        // 吃集中、不吃力量、不触发自动炫纹，并正确标记 BattleMageChaserService.IsDealingChaserDamage）。
        var targets = await DealChaserSingleDamage(choiceContext);

        // [R6 #24] 火属性炫纹：打出后本场战斗获得 1 点力量与 1 点集中，不可叠加。
        // 已拥有该能力时不再重复施加力量与集中；该能力在回合结束时不再移除，持续整场战斗。
        if (!Owner.Creature.HasPower<FireChaserBuffPower>())
        {
            await PowerCmd.Apply<FireChaserBuffPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
        }

        return targets;
    }
}

/// <summary>光属性炫纹：4伤害，获得1点能量</summary>
public class LightChaserOrb : BattleMageChaserOrb
{
    protected override decimal BaseEvokeDamage => 4m;
    public override Color DarkenedColor => Colors.Gold;
    protected override string IconFileName => "lightning_orb";
    public override string? CustomVisualsScenePath => "res://scenes/orbs/orb_visuals/lightning_orb.tscn";

    public override async Task<IEnumerable<Creature>> Evoke(PlayerChoiceContext choiceContext)
    {
        var targets = await DealChaserSingleDamage(choiceContext);
        await PlayerCmd.GainEnergy(1m, Owner);
        return targets;
    }
}

/// <summary>暗属性炫纹：6全体伤害，施加1层易伤</summary>
public class DarkChaserOrb : BattleMageChaserOrb
{
    protected override decimal BaseEvokeDamage => 6m;
    public override Color DarkenedColor => Colors.MediumPurple;
    protected override string IconFileName => "dark_orb";
    public override string? CustomVisualsScenePath => "res://scenes/orbs/orb_visuals/dark_orb.tscn";

    public override async Task<IEnumerable<Creature>> Evoke(PlayerChoiceContext choiceContext)
    {
        var targets = await DealChaserAoeDamage(choiceContext);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, targets, 1m, Owner.Creature, null);
        return targets;
    }
}