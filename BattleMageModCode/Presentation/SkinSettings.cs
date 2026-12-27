using System;
using Godot;
using STS2RitsuLib;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils.Persistence;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// [R7 #VIS-1] 皮肤切换：STS2-RitsuLib Mod Settings UI 的皮肤配色下拉。
/// 切换后立即释放旧皮肤缓存并加载新皮肤，确保运行中永不驻留两套 normal/。
/// </summary>
internal static class SkinSettings
{
	private const string SettingsPageId = "battlemage-visuals";

	internal static void Register()
	{
		try
		{
			RitsuLibFramework.RegisterModSettings(
				MainFile.ModId,
				page =>
				{
					page
						.WithTitle(ModSettingsText.Literal("战斗法师 · 表现层"))
						.WithModDisplayName(ModSettingsText.Literal("BattleMageMod"))
						.WithDescription(ModSettingsText.Literal("战斗法师表现层设置：皮肤配色与图集资源管理。"));

					page.AddSection("appearance", section =>
					{
						section.WithTitle(ModSettingsText.Literal("外观"));
						section.AddChoice(
							"skin_color",
							ModSettingsText.Literal("皮肤配色"),
							SkinBinding(),
							new[]
							{
								new ModSettingsChoiceOption<string>(SpriteBank.SkinColor01, ModSettingsText.Literal("color01（红发原皮）")),
								new ModSettingsChoiceOption<string>(SpriteBank.SkinColor02, ModSettingsText.Literal("color02（官方换色 2）")),
								new ModSettingsChoiceOption<string>(SpriteBank.SkinColor06, ModSettingsText.Literal("color06（官方换色 6）"))
							},
							ModSettingsText.Literal("切换配色后会立即释放旧皮肤缓存并载入新皮肤；awakened 帧集在《使徒化身》触发时才按需载入。"),
							ModSettingsChoicePresentation.Dropdown);
					});
				},
				SettingsPageId);
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 注册 Mod 设置页失败: " + ex.Message);
		}
	}

	private static IModSettingsValueBinding<string> SkinBinding()
	{
		return ModSettingsBindings.Callback(
			MainFile.ModId,
			"skin_color",
			() => Entry.Config.Skin,
			value => ApplySkin(value),
			() => Entry.Config.Save(),
			SaveScope.Global);
	}

	private static void ApplySkin(string skinId)
	{
		string normalized = SpriteBank.NormalizeSkin(skinId);
		if (string.Equals(Entry.Config.Skin, normalized, StringComparison.Ordinal))
		{
			return;
		}
		Entry.Config.Skin = normalized;
		// [R7 #VIS-1] 皮肤切换：立即释放旧皮肤缓存，再由战斗中的表现层重新载入新皮肤。
		SpriteBank.SwitchSkin(normalized);
		VisualFormController.ResyncAll();
		Entry.Config.Save();
		GD.Print("[BattleMageMod] 皮肤切换为 " + normalized);
	}
}