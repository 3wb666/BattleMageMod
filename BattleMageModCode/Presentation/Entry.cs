using Godot;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class Entry
{
    internal static ModConfig Config { get; private set; } = new ModConfig();

    internal static void InitializePresentation()
    {
        // [R7 #VIS-10] 合规收口：配置读取自 ModStorage / res://config.json，写入统一走 ModStorage。
        Config = ModConfig.Load();
        // [R7 #VIS-1] 皮肤切换：按配置初始化当前配色。
        SpriteBank.Initialize(Config.Skin);
        Config.Skin = SpriteBank.ActiveSkin;
        // [R7 #VIS-1] 皮肤切换：注册 Mod 设置页（皮肤配色下拉）。
        SkinSettings.Register();
        // [R7 #VIS-15] 合规收口：ui/ sfx/ voices/ 全部改由 res:// 加载。
        UiAssetBank.StartPreload(Config);
        VoiceBank.Initialize();
        ActionSfxBank.Initialize();
    }
}