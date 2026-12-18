using System.Collections.Generic;
using MegaCrit.Sts2.Core.Combat;

namespace BattleMageMod.BattleMageModCode.Services;

public static class BattleMageCombatTracker
{
    public sealed class CombatStats
    {
        public int TurnHitCount { get; set; }
        public int CombatHitCount { get; set; }
        public int StarterRelicHitCounter { get; set; }
        public int AutoChaserHitCounter { get; set; }
        public int ChasersLaunchedThisCombat { get; set; }
        public int StrengthGainedThisCombat { get; set; }

        /// <summary>其他卡牌击中敌人后置为 true；打出《炫纹发射》后置为 false。</summary>
        public bool ChaserLauncherReady { get; set; }
        public HashSet<string> ElementalChasersLaunched { get; } = [];
    }

    private static readonly Dictionary<ICombatState, CombatStats> StatsByCombat = [];

    public static CombatStats Get(ICombatState combatState)
    {
        if (!StatsByCombat.TryGetValue(combatState, out var stats))
        {
            stats = new CombatStats();
            StatsByCombat[combatState] = stats;
        }
        return stats;
    }

    public static void ResetTurn(ICombatState combatState)
    {
        var stats = Get(combatState);
        stats.TurnHitCount = 0;
        stats.ChaserLauncherReady = false;
    }

    public static void Clear(ICombatState combatState)
    {
        StatsByCombat.Remove(combatState);
    }
}