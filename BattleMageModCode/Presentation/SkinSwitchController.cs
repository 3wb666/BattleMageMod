using System;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class SkinSwitchController
{
    private static bool _isSwitchingSkin;
    // RunManager.State and NPlayerHand.HasDraggedHolder are non-public in STS2 108.
    private static readonly System.Reflection.PropertyInfo? RunStateProperty = AccessTools.Property(typeof(RunManager), "State");
    private static readonly System.Reflection.PropertyInfo? DraggedProperty = AccessTools.Property(typeof(NPlayerHand), "HasDraggedHolder");

    internal static bool IsBattleMageRun()
    {
        var run = RunManager.Instance;
        if (run == null || !run.IsInProgress || LocalContext.NetId is not ulong id) return false;
        return RunStateProperty?.GetValue(run) is RunState state && state.Players.Any(p => p.NetId == id && BattleMageTarget.IsTarget(p));
    }

    internal static bool CanSwitchSkinNow(out string reason)
    {
        reason = "";
        if (_isSwitchingSkin) { reason = "正在加载皮肤"; return false; }
        var run = RunManager.Instance;
        if (run == null || !run.IsInProgress) return true;
        if (run.IsChangingRooms || run.IsGameOver || run.HasRunEnded) { reason = "正在切换场景或结束对局"; return false; }
        var combat = CombatManager.Instance;
        if (combat == null || !combat.IsInProgress) return true;
        if (combat.IsOverOrEnding || combat.IsStarting || combat.IsAboutToLose || combat.PlayerActionsDisabled || combat.IsEnemyTurnStarted)
        { reason = "战斗行动中暂不可切换"; return false; }
        if (run.ActionExecutor == null || run.ActionQueueSet == null || run.ActionExecutor.IsRunning || !run.ActionQueueSet.IsEmpty)
        { reason = "行动结算中暂不可切换"; return false; }
        var hand = NPlayerHand.Instance;
        if (hand == null || DraggedProperty == null || hand.InCardPlay || hand.IsInCardSelection
            || (bool)(DraggedProperty.GetValue(hand) ?? true) || NTargetManager.Instance?.IsInSelection == true)
        { reason = "出牌或选择目标时暂不可切换"; return false; }
        if (IsBattleMageRun() && !VisualFormController.HasLiveSprites) { reason = "角色素材正在加载"; return false; }
        return VisualFormController.CanReplaceSkin(out reason);
    }

    internal static bool TrySwitch(string skinId, bool playIntro)
    {
        if (!CanSwitchSkinNow(out var reason)) { GD.Print("[BattleMageMod] 换色已忽略：" + reason); return false; }
        string skin = SpriteBank.NormalizeSkin(skinId);
        if (!SpriteBank.HasSet(skin, SpriteBank.FormNormal))
        {
            GD.PrintErr("[BattleMageMod] 缺少常态图集：" + skin);
            return false;
        }
        if (skin == SpriteBank.ActiveSkin) return true;
        _isSwitchingSkin = true;
        try
        {
            bool live = VisualFormController.HasLiveSprites;
            bool combat = CombatManager.Instance?.IsInProgress == true;
            if (!live || !combat)
            {
                SpriteBank.Install(skin, null, null, null);
            }
            else
            {
                var normal = SpriteBank.Prepare(skin, SpriteBank.FormNormal);
                // Preload awakened only when the current visual form uses it.
                bool needsAwakened = VisualFormController.NeedsAwakened;
                var awakened = needsAwakened ? SpriteBank.Prepare(skin, SpriteBank.FormAwakened) : null;
                bool needsIntro = playIntro && !needsAwakened && SpriteBank.HasSet(skin, SpriteBank.FormIntro);
                var intro = needsIntro ? SpriteBank.Prepare(skin, SpriteBank.FormIntro) : null;
                if (normal == null || (needsAwakened && awakened == null) || (needsIntro && intro == null))
                { GD.PrintErr("[BattleMageMod] 目标皮肤加载失败，保留当前皮肤"); return false; }
                VisualFormController.ReplaceSkin(skin, normal, awakened, intro, playIntro);
            }
            Entry.Config.Skin = skin;
            Entry.Config.Save();
            return true;
        }
        catch (Exception ex) { GD.PrintErr("[BattleMageMod] 换色失败：" + ex.Message); return false; }
        finally { _isSwitchingSkin = false; }
    }
}
