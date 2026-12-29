using System;
using System.Linq;
using Godot;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static partial class VisualFormController
{
    internal static bool HasLiveSprites => States.Values.Any(s => s.Sprite != null && GodotObject.IsInstanceValid(s.Sprite) && s.Sprite.IsInsideTree());
    internal static bool NeedsAwakened => States.Values.Any(s => s.Form == BattleMageVisualForm.Apostle && s.Sprite != null && GodotObject.IsInstanceValid(s.Sprite) && s.Sprite.IsInsideTree());

    internal static bool CanReplaceSkin(out string reason)
    {
        foreach (var state in States.Values)
        {
            var sprite = state.Sprite;
            if (sprite == null || !GodotObject.IsInstanceValid(sprite) || !sprite.IsInsideTree()) continue;
            if (CombatMotionController.IsBusy(sprite)) { reason = "动作移动中暂不可切换"; return false; }
            if (BattleMageAnim.IsFallen(sprite)) { reason = "角色已死亡"; return false; }
            if (sprite.Animation != SpriteBank.AnimIdle && !(state.IntroPlaying && sprite.Animation == SpriteBank.AnimIntro))
            { reason = "行动中暂不可切换"; return false; }
        }
        reason = "";
        return true;
    }

    // Called on the Godot main thread after all required resources have loaded.
    internal static void ReplaceSkin(string skin, SpriteFrames normal, SpriteFrames? awakened, SpriteFrames? intro, bool playIntro)
    {
        var live = States.Values.Where(s => s.Sprite != null && GodotObject.IsInstanceValid(s.Sprite) && s.Sprite.IsInsideTree()).ToArray();
        foreach (var s in live) { ++s.AnimEpoch; s.IntroPlaying = false; }
        SpriteBank.Install(skin, normal, awakened, intro);
        foreach (var state in live)
        {
            var sprite = state.Sprite!;
            sprite.Stop();
            bool useIntro = playIntro && state.Form != BattleMageVisualForm.Apostle && intro != null;
            sprite.SpriteFrames = state.Form == BattleMageVisualForm.Apostle ? awakened! : useIntro ? intro! : normal;
            if (useIntro)
            {
                state.IntroPlaying = true;
                state.IntroEpoch = state.AnimEpoch;
                sprite.Play(SpriteBank.AnimIntro, 1f, false);
            }
            else sprite.Play(SpriteBank.AnimIdle, 1f, false);
            // [R7 #VIS-15] 换色只换贴图，不产生额外演出：
            // 上升星光是《变身贝亚娜》的专属特效，换色时复用会变成头顶无来由的粒子爆发。
            // Existing material and particle nodes remain attached to the sprite.
        }
    }
}
