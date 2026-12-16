using System;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BattleMageMod.BattleMageModCode.Services;

public static class Batch2CombatTracker
{
    private sealed class CombatRecord
    {
        public CardPlay? LastProcessedCardPlay;
        public int ChasersLaunched;
        public int AttacksPlayedThisTurn;
        public int LastKnownStrength;
        public int TotalStrengthGained;
        public int ReforgeFocusGained;
        public int ReinforceStrengthGained;

        // [R6 #11] 《炫纹发射》在本场战斗中的打出次数
        public int ChaserLauncherPlays;
    }

    private static readonly ConditionalWeakTable<ICombatState, CombatRecord> Records = new();

    private static CombatRecord GetOrCreate(ICombatState? state)
    {
        if (state == null)
            return new CombatRecord();
        return Records.GetValue(state, _ => new CombatRecord());
    }

    public static void OnTurnStart(ICombatState? state, Player player)
    {
        var rec = GetOrCreate(state);
        rec.AttacksPlayedThisTurn = 0;
        SyncStrength(state, player);
    }

    public static void RecordCardPlayed(ICombatState? state, Player player, CardPlay cardPlay)
    {
        var rec = GetOrCreate(state);
        if (ReferenceEquals(rec.LastProcessedCardPlay, cardPlay))
            return;

        rec.LastProcessedCardPlay = cardPlay;
        if (cardPlay.Card.Type == CardType.Attack)
        {
            rec.AttacksPlayedThisTurn++;
        }
        SyncStrength(state, player);
    }

    public static void SyncStrength(ICombatState? state, Player player)
    {
        var rec = GetOrCreate(state);
        int current = (int)Math.Max(0m, player.Creature.GetPower<StrengthPower>()?.Amount ?? 0m);
        if (current > rec.LastKnownStrength)
        {
            rec.TotalStrengthGained += current - rec.LastKnownStrength;
        }
        rec.LastKnownStrength = current;
    }

    public static int GetAttacksPlayedThisTurn(ICombatState? state)
    {
        return GetOrCreate(state).AttacksPlayedThisTurn;
    }

    public static void RecordChaserLaunched(ICombatState? state)
    {
        GetOrCreate(state).ChasersLaunched++;
    }

    public static int GetChasersLaunched(ICombatState? state)
    {
        return GetOrCreate(state).ChasersLaunched;
    }

    public static int GetTotalStrengthGained(ICombatState? state, Player player)
    {
        SyncStrength(state, player);
        return GetOrCreate(state).TotalStrengthGained;
    }

    /// <summary>[R6 #11] 记录《炫纹发射》的打出次数，返回本场战斗累计打出次数</summary>
    public static int RecordChaserLauncherPlayed(ICombatState? state)
    {
        var rec = GetOrCreate(state);
        rec.ChaserLauncherPlays++;
        return rec.ChaserLauncherPlays;
    }

    public static int GetChaserLauncherPlays(ICombatState? state) => GetOrCreate(state).ChaserLauncherPlays;

    public static int GetReforgeFocus(ICombatState? state) => GetOrCreate(state).ReforgeFocusGained;
    public static void AddReforgeFocus(ICombatState? state, int amount) => GetOrCreate(state).ReforgeFocusGained += amount;
    public static void ResetReforgeFocus(ICombatState? state) => GetOrCreate(state).ReforgeFocusGained = 0;

    public static int GetReinforceStrength(ICombatState? state) => GetOrCreate(state).ReinforceStrengthGained;
    public static void AddReinforceStrength(ICombatState? state, int amount) => GetOrCreate(state).ReinforceStrengthGained += amount;
    public static void ResetReinforceStrength(ICombatState? state) => GetOrCreate(state).ReinforceStrengthGained = 0;
}