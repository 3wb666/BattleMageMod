using System;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class VoiceState
{
	private static readonly FieldInfo SelectedButtonField = AccessTools.Field(typeof(NCharacterSelectScreen), "_selectedButton");

	private static WeakReference<NCharacterSelectScreen> _lastCharSelectScreen;

	internal static bool IsBattleMageSelectedOnCharSelect { get; set; }

	internal static void TrackCharSelect(NCharacterSelectScreen screen, bool isBattleMage)
	{
		IsBattleMageSelectedOnCharSelect = isBattleMage;
		if (screen != null && GodotObject.IsInstanceValid(screen))
		{
			_lastCharSelectScreen = new WeakReference<NCharacterSelectScreen>(screen);
		}
	}

	internal static bool IsBattleMageCurrentlySelectedOnCharSelect()
	{
		try
		{
			if (_lastCharSelectScreen != null
				&& _lastCharSelectScreen.TryGetTarget(out NCharacterSelectScreen? target)
				&& GodotObject.IsInstanceValid(target)
				&& SelectedButtonField != null
				&& SelectedButtonField.GetValue(target) is NCharacterSelectButton selectedButton
				&& GodotObject.IsInstanceValid(selectedButton))
			{
				return BattleMageTarget.IsTarget(selectedButton.Character);
			}
		}
		catch
		{
		}
		return IsBattleMageSelectedOnCharSelect;
	}
}
