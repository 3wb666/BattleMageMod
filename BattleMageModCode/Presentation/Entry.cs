using System.IO;
using System.Reflection;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class Entry
{
    internal static string ModDir { get; private set; } = string.Empty;
    internal static ModConfig Config { get; private set; } = new ModConfig();

    internal static void InitializePresentation()
    {
        ModDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
        Config = ModConfig.Load(ModDir);
        SpriteBank.StartPreload(ModDir, Config);
        UiAssetBank.StartPreload(ModDir, Config);
        VoiceBank.Initialize(ModDir);
        ActionSfxBank.Initialize(ModDir);
    }
}