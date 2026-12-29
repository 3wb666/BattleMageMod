using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NRun), "_Ready")]
public static class SkinPickerRunPatch
{
    public static void Postfix(NRun __instance)
    {
        if (__instance.GetNodeOrNull<SkinPickerLayer>("BattleMageSkinPicker") != null) return;
        __instance.AddChild(new SkinPickerLayer { Name = "BattleMageSkinPicker", Layer = 90 });
    }
}

public partial class SkinPickerLayer : CanvasLayer
{
    private const double VisibilityInterval = 0.5;
    private const double RefreshInterval = 0.18;
    private Button _toggle = null!;
    private VBoxContainer _choices = null!;
    private readonly Button[] _buttons = new Button[3];
    private readonly bool[] _available = new bool[3];
    private bool _expanded;
    private double _visibilityElapsed;
    private double _refreshElapsed;
    private bool? _lastCanSwitch;
    private string? _lastReason;
    private string? _lastSkin;
    private static readonly string[] Labels = { "默认", "Color02", "Color06" };

    public override void _Ready()
    {
        var panel = new VBoxContainer { Position = new Vector2(12, 145), MouseFilter = Control.MouseFilterEnum.Pass };
        AddChild(panel);
        _toggle = new Button { Text = "配色", FocusMode = Control.FocusModeEnum.None, TooltipText = "切换战斗法师配色" };
        panel.AddChild(_toggle);
        _choices = new VBoxContainer { Visible = false };
        panel.AddChild(_choices);
        _toggle.Pressed += () =>
        {
            _expanded = !_expanded;
            _choices.Visible = _expanded;
            _refreshElapsed = 0;
            if (_expanded)
            {
                _lastCanSwitch = null;
                Refresh();
            }
            else _toggle.TooltipText = "切换战斗法师配色";
        };
        for (int i = 0; i < _buttons.Length; i++)
        {
            int index = i;
            var button = new Button { FocusMode = Control.FocusModeEnum.None, ToggleMode = true };
            _available[i] = SpriteBank.HasSet(SpriteBank.AvailableSkins[i], SpriteBank.FormNormal);
            _buttons[i] = button;
            _choices.AddChild(button);
            button.Pressed += () =>
            {
                SkinSwitchController.TrySwitch(SpriteBank.AvailableSkins[index], true);
                // Godot toggles the button even when the switch is rejected.
                _lastSkin = null;
                Refresh();
                _refreshElapsed = 0;
            };
        }
        RefreshVisibility();
    }

    public override void _Process(double delta)
    {
        _visibilityElapsed += delta;
        if (_visibilityElapsed >= VisibilityInterval)
        {
            _visibilityElapsed %= VisibilityInterval;
            RefreshVisibility();
        }
        if (!Visible || !_expanded) return;
        _refreshElapsed += delta;
        if (_refreshElapsed >= RefreshInterval)
        {
            _refreshElapsed %= RefreshInterval;
            Refresh();
        }
    }

    private void RefreshVisibility()
    {
        bool visible = SkinSwitchController.IsBattleMageRun();
        if (Visible != visible) Visible = visible;
        if (visible || !_expanded) return;
        _expanded = false;
        _choices.Visible = false;
        _toggle.TooltipText = "切换战斗法师配色";
        _lastCanSwitch = null;
    }

    private void Refresh()
    {
        if (!_expanded || _toggle == null) return;
        bool allowed = SkinSwitchController.CanSwitchSkinNow(out string reason);
        if (_lastCanSwitch != allowed || _lastReason != reason)
        {
            _lastCanSwitch = allowed;
            _lastReason = reason;
            _toggle.TooltipText = allowed ? "切换战斗法师配色" : reason;
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].Disabled = !allowed || !_available[i];
                _buttons[i].TooltipText = !_available[i] ? "缺少常态图集" : allowed ? "" : reason;
            }
        }
        if (_lastSkin == SpriteBank.ActiveSkin) return;
        _lastSkin = SpriteBank.ActiveSkin;
        for (int i = 0; i < _buttons.Length; i++)
        {
            bool selected = _lastSkin == SpriteBank.AvailableSkins[i];
            _buttons[i].Text = (selected ? "● " : "○ ") + Labels[i];
            _buttons[i].SetPressedNoSignal(selected);
        }
    }
}
