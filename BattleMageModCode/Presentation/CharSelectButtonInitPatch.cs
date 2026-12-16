using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NCharacterSelectButton), "Init")]
public static class CharSelectButtonInitPatch
{
	public static void Postfix(NCharacterSelectButton __instance)
	{
		CharSelectButtonHelper.Apply(__instance);
	}
}
