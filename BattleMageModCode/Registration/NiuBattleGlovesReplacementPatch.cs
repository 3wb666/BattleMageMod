using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using BattleMageMod.BattleMageModCode.Relics;

namespace BattleMageMod.BattleMageModCode.Registration;

[HarmonyPatch(typeof(TouchOfOrobas), nameof(TouchOfOrobas.GetUpgradedStarterRelic))]
internal static class NiuBattleGlovesReplacementPatch
{
    [HarmonyPostfix]
    private static void ReplaceBattleGlovesWithNiu(
        RelicModel starterRelic,
        ref RelicModel __result)
    {
        if (starterRelic is BattleGloves)
        {
            __result = ModelDb.Relic<NiuBattleGloves>().ToMutable();
        }
    }
}
