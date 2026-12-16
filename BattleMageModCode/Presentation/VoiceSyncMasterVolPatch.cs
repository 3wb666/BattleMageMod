using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NAudioManager), "SetMasterVol")]
public static class VoiceSyncMasterVolPatch
{
	public static void Postfix(float volume)
	{
		VoiceBank.UpdateMasterVolume(volume);
		ActionSfxBank.UpdateMasterVolume(volume);
	}
}
