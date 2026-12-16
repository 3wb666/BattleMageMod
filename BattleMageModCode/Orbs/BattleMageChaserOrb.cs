using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;
using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Services;

namespace BattleMageMod.BattleMageModCode.Orbs;

public abstract class BattleMageChaserOrb : ModOrbTemplate, IBattleMageChaser
{
    public Creature? PreferredTarget { get; set; }
    public bool ForceAoe { get; set; }

    public override string? CustomVisualsScenePath => "res://scenes/orbs/orb_visuals/plasma_orb.tscn";

    /// <summary>
    /// 炫纹图标。MOD 暂无自己的素材，先复用故障机器人的原版图标占位，
    /// 后续替换为 res://BattleMageMod/images/orbs/ 下的自制素材。
    /// </summary>
    public override string? CustomIconPath => $"res://images/orbs/{IconFileName}.png";

    /// <summary>占位图标文件名（不含扩展名），对应原版 res://images/orbs/ 下的资源。</summary>
    protected virtual string IconFileName => "plasma_orb";

    protected abstract decimal BaseEvokeDamage { get; }

    public override decimal PassiveVal => 0m;

    public override decimal EvokeVal => Owner == null ? BaseEvokeDamage : ModifyOrbValue(BaseEvokeDamage);

    public override ModOrbValueDisplayMode ValueDisplayMode => ModOrbValueDisplayMode.SingleEvoke;

    protected Creature? ResolveSingleTarget()
    {
        if (PreferredTarget != null && PreferredTarget.IsAlive)
            return PreferredTarget;

        var aliveEnemies = CombatState.Enemies.Where(e => e.IsAlive).ToList();
        if (aliveEnemies.Count == 0)
            return null;

        return Rng.Chaotic.NextItem(aliveEnemies);
    }

    private async Task NotifyChaserLaunchedAsync(PlayerChoiceContext choiceContext)
    {
        Batch2CombatTracker.RecordChaserLaunched(CombatState);

        var guard = Owner.Creature.GetPower<ChaserGuardPower>();
        if (guard != null && guard.Amount > 0)
        {
            await CreatureCmd.GainBlock(Owner.Creature, guard.Amount, ValueProp.Unpowered, null);
        }

        foreach (var mastery in Owner.Creature.Powers.OfType<ElementalMasteryPower>().ToList())
        {
            await mastery.OnChaserLaunchedAsync(choiceContext, GetType());
        }
    }

    private (decimal DamagePerHit, int HitCount) GetEvolutionAdjustedStats()
    {
        bool hasEvolution = Owner.Creature.HasPower<ChaserEvolutionPower>();
        if (!hasEvolution)
            return (EvokeVal, 1);

        decimal reduced = Math.Ceiling(EvokeVal * 0.2m);
        return (Math.Max(1m, reduced), 5);
    }

    protected async Task<IEnumerable<Creature>> DealChaserSingleDamage(PlayerChoiceContext choiceContext, string vfxPath = "vfx/vfx_attack_slash")
    {
        if (ForceAoe)
        {
            ForceAoe = false;
            return await DealChaserAoeDamage(choiceContext);
        }

        await NotifyChaserLaunchedAsync(choiceContext);

        Creature? target = ResolveSingleTarget();
        PreferredTarget = null;
        if (target == null)
            return Array.Empty<Creature>();

        var (damagePerHit, hitCount) = GetEvolutionAdjustedStats();
        for (int i = 0; i < hitCount; i++)
        {
            if (!target.IsAlive)
                break;

            // [R6 #10] 炫纹伤害统一走 BattleMageChaserService.DealChaserDamage：
            // 可吃《炫纹爆弹》的50%炫纹易伤，且不触发自动炫纹/武器精通/破招。
            decimal finalDmg = BattleMageChaserService.ApplyChaserVulnerability(target, damagePerHit);
            await BattleMageChaserService.DealChaserDamage(choiceContext, target, finalDmg, Owner.Creature);
        }

        return [target];
    }

    protected async Task<IEnumerable<Creature>> DealChaserAoeDamage(PlayerChoiceContext choiceContext)
    {
        PreferredTarget = null;
        ForceAoe = false;

        await NotifyChaserLaunchedAsync(choiceContext);

        var targets = CombatState.Enemies.Where(e => e.IsAlive).ToList();
        if (targets.Count == 0)
            return Array.Empty<Creature>();

        var (damagePerHit, hitCount) = GetEvolutionAdjustedStats();
        for (int i = 0; i < hitCount; i++)
        {
            foreach (var enemy in targets.Where(e => e.IsAlive))
            {
                // [R6 #10] 炫纹伤害统一走 BattleMageChaserService.DealChaserDamage
                decimal finalDmg = BattleMageChaserService.ApplyChaserVulnerability(enemy, damagePerHit);
                await BattleMageChaserService.DealChaserDamage(choiceContext, enemy, finalDmg, Owner.Creature);
            }
        }

        return targets;
    }
}