using System;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class CharSelectButtonHelper
{
	private static readonly FieldInfo IconField = AccessTools.Field(typeof(NCharacterSelectButton), "_icon");

	private static readonly FieldInfo IconAddField = AccessTools.Field(typeof(NCharacterSelectButton), "_iconAdd");

	internal static void Apply(NCharacterSelectButton btn, bool forceLocked = false)
	{
		try
		{
			if (btn == null || !GodotObject.IsInstanceValid(btn) || !BattleMageTarget.IsTarget(btn.Character))
			{
				return;
			}
			Texture2D val = ((forceLocked || btn.IsLocked) ? UiAssetBank.GetCharSelectLockedIcon() : UiAssetBank.GetCharSelectIcon());
			if (val != null)
			{
				object? obj = IconField?.GetValue(btn);
				TextureRect val2 = (TextureRect)(((obj is TextureRect) ? obj : null) ?? ((Node)btn).GetNodeOrNull<TextureRect>("%Icon"));
				object? obj2 = IconAddField?.GetValue(btn);
				TextureRect val3 = (TextureRect)(((obj2 is TextureRect) ? obj2 : null) ?? ((Node)btn).GetNodeOrNull<TextureRect>("%IconAdd"));
				if (val2 != null && GodotObject.IsInstanceValid(val2))
				{
					val2.Texture = val;
				}
				if (val3 != null && GodotObject.IsInstanceValid(val3))
				{
					val3.Texture = val;
				}
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 替换选人头像按钮贴图异常: " + ex);
		}
	}
}
