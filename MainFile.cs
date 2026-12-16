using System.Reflection;
using Godot;
//using Godot.Bridge;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using BattleMageMod.BattleMageModCode.Registration;

namespace BattleMageMod;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "BattleMageMod";
    public const string PublicPrefix = "BATTLEMAGEMOD_";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        var assembly = typeof(MainFile).Assembly;

        RitsuLibFramework.CreateContentPack(ModId);
        BattleMageContentRegistration.Register(assembly);
        BattleMageMod.BattleMageModCode.Presentation.Entry.InitializePresentation();
        //ScriptManagerBridge.LookupScriptsInAssembly(assembly);

        Harmony harmony = new(ModId);
        ApplyPatchesIsolated(harmony);
    }

    private static void ApplyPatchesIsolated(Harmony harmony)
    {
        var assembly = typeof(MainFile).Assembly;
        var patchTypes = assembly.GetTypes().Where(t =>
            t.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Length > 0 ||
            t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
             .Any(m => m.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Length > 0));

        foreach (var type in patchTypes)
        {
            try
            {
                harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception ex)
            {
                Logger.Error($"[{ModId}] 补丁注入失败，已跳过 {type.FullName}: {ex.GetBaseException().Message}");
            }
        }
    }
}