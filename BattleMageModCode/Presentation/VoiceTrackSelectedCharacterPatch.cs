using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NCharacterSelectScreen), "SelectCharacter")]
public static class VoiceTrackSelectedCharacterPatch
{
	public static void Postfix(NCharacterSelectScreen __instance, object[] __args)
	{
		bool flag = BattleMageTarget.IsTarget(CharSelectBgPatch.ExtractCharacterModel(__args));
		VoiceState.TrackCharSelect(__instance, flag);
		if (flag)
		{
			if (Entry.Config.VoiceEnabled)
			{
				VoiceBank.RefreshPacks();
			}
			if (Entry.Config.ActionSfxEnabled)
			{
				ActionSfxBank.Refresh();
			}
		}
	}
}
