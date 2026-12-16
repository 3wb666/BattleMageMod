using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NAudioManager), "SetSfxVol")]
public static class VoiceSyncSfxVolPatch
{
	public static void Postfix(float volume)
	{
		VoiceBank.UpdateSfxVolume(volume);
		ActionSfxBank.UpdateSfxVolume(volume);
	}
}
