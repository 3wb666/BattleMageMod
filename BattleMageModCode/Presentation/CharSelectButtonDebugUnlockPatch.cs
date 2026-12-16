using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NCharacterSelectButton), "DebugUnlock")]
public static class CharSelectButtonDebugUnlockPatch
{
	public static void Postfix(NCharacterSelectButton __instance)
	{
		CharSelectButtonHelper.Apply(__instance);
	}
}
