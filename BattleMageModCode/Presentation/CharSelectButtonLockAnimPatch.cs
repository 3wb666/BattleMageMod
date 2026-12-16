using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NCharacterSelectButton), "LockForAnimation")]
public static class CharSelectButtonLockAnimPatch
{
	public static void Postfix(NCharacterSelectButton __instance)
	{
		CharSelectButtonHelper.Apply(__instance, forceLocked: true);
	}
}
