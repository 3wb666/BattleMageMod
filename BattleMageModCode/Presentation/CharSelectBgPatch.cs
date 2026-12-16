using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// 选人界面背景与顶部工具栏补丁：
/// 1. 将目标角色的选人背景替换为 1080p 动态多层原画（或回退为序列帧）。
/// 2. 提供背景款式切换按钮与语音包试听/切换按钮。
/// </summary>
[HarmonyPatch(typeof(NCharacterSelectScreen), "SelectCharacter")]
public static class CharSelectBgPatch
{
    /// <summary>
    /// 单套选人背景的视觉布局配置
    /// </summary>
    private sealed class BgStyle
    {
        public string Label { get; }
        public Texture2D Texture { get; }
        public Vector2 OrbPos { get; }
        public float OrbGroupScale { get; }
        public Vector2 MagicCirclePos { get; }
        public float MagicCircleScale { get; }

        public BgStyle(
            string label,
            Texture2D texture,
            Vector2 orbPos,
            float orbGroupScale,
            Vector2 magicCirclePos,
            float magicCircleScale)
        {
            Label = label;
            Texture = texture;
            OrbPos = orbPos;
            OrbGroupScale = orbGroupScale;
            MagicCirclePos = magicCirclePos;
            MagicCircleScale = magicCircleScale;
        }
    }

    private static readonly FieldInfo BgContainerField =
        AccessTools.Field(typeof(NCharacterSelectScreen), "_bgContainer");

    private const string BgNodeName = "BattleMageCharSelectBg";
    private const string ToolbarName = "BattleMageCharSelectToolbar";
    private const string SwitchBtnName = "BattleMageBgSwitchBtn";
    private const string VoiceSwitchBtnName = "BattleMageVoiceSwitchBtn";

    /// <summary>
    /// 收集当前可用的选人动态背景款式（赛璐珞 / 油画风）
    /// </summary>
    private static List<BgStyle> CollectBgStyles()
    {
        var list = new List<BgStyle>(2);

        Texture2D charSelectBgMaster = UiAssetBank.GetCharSelectBgMaster();
        if (charSelectBgMaster != null)
        {
            list.Add(new BgStyle(
                "赛璐珞",
                charSelectBgMaster,
                new Vector2(-562f, -88f),
                1f,
                new Vector2(60f, -395f),
                1.04f));
        }

        Texture2D charSelectBgMaster2 = UiAssetBank.GetCharSelectBgMaster2();
        if (charSelectBgMaster2 != null)
        {
            list.Add(new BgStyle(
                "油画风",
                charSelectBgMaster2,
                new Vector2(-525f, -78f),
                0.85f,
                new Vector2(62f, -245f),
                0.86f));
        }

        return list;
    }

    /// <summary>
    /// 从 SelectCharacter 方法参数中提取当前选中的角色模型
    /// </summary>
    internal static CharacterModel ExtractCharacterModel(object[] args)
    {
        if (args == null)
        {
            return null;
        }

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] is CharacterModel model)
            {
                return model;
            }
        }

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] is NCharacterSelectButton btn &&
                GodotObject.IsInstanceValid(btn) &&
                btn.Character != null)
            {
                return btn.Character;
            }
        }

        return null;
    }

    /// <summary>
    /// 在选人背景容器中精准定位战斗法师的背景节点，避免误命中原版角色的背景节点
    /// </summary>
    private static Control FindTargetBgNode(Control bgContainer)
    {
        if (bgContainer == null || !GodotObject.IsInstanceValid(bgContainer))
        {
            return null;
        }

        Control lastVisible = null;
        Control lastControl = null;

        int count = bgContainer.GetChildCount();
        for (int i = 0; i < count; i++)
        {
            if (bgContainer.GetChild(i) is not Control child || !GodotObject.IsInstanceValid(child))
            {
                continue;
            }

            lastControl = child;

            // 1. 优先返回已经挂载过战法动态背景的节点
            if (child.GetNodeOrNull<Node>(BgNodeName) != null)
            {
                return child;
            }

            // 2. 其次匹配节点名称中包含 BattleMage 的角色背景节点
            if (child.Name.ToString().IndexOf("BattleMage", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return child;
            }

            // 3. 记录当前处于可见状态的背景节点（SelectCharacter 后通常只有目标角色背景可见）
            if (child.Visible)
            {
                lastVisible = child;
            }
        }

        return lastVisible ?? lastControl;
    }

    public static void Postfix(NCharacterSelectScreen __instance, object[] __args)
    {
        try
        {
            if (__instance == null || !GodotObject.IsInstanceValid(__instance))
            {
                return;
            }

            CharacterModel characterModel = ExtractCharacterModel(__args);
            Control toolbar = __instance.GetNodeOrNull<Control>(ToolbarName);

            // 切换到其他角色时隐藏战法专属顶部工具栏
            if (!BattleMageTarget.IsTarget(characterModel))
            {
                if (toolbar != null && GodotObject.IsInstanceValid(toolbar))
                {
                    toolbar.Visible = false;
                }
                return;
            }

            Control bgContainer = (BgContainerField?.GetValue(__instance) as Control)
                                  ?? __instance.GetNodeOrNull<Control>("AnimatedBg");
            if (bgContainer == null || !GodotObject.IsInstanceValid(bgContainer))
            {
                return;
            }

            Control targetBg = FindTargetBgNode(bgContainer);
            if (targetBg == null || !GodotObject.IsInstanceValid(targetBg))
            {
                return;
            }

            // 隐藏原有占位 Spine 立绘与灰烬粒子
            HideIfPresent(targetBg, "SpineSprite");
            HideIfPresent(targetBg, "ash");
            HideIfPresent(targetBg, "ash2");
            HideIfPresent(targetBg, "ash3");

            List<BgStyle> styles = CollectBgStyles();
            if (styles.Count > 0)
            {
                int idx = Math.Clamp(Entry.Config.CharSelectBgIndex, 0, styles.Count - 1);
                Node2D liveBg = targetBg.GetNodeOrNull<Node2D>(BgNodeName);
                if (liveBg == null)
                {
                    liveBg = BuildLive60FpsBackground(targetBg, styles[idx]);
                    GD.Print($"[BattleMageMod] 选人界面已启用 1080p 原画级 60FPS 动态背景 ({styles[idx].Label})");
                }
                else
                {
                    ApplyStyleToLiveBg(liveBg, styles[idx], animateFade: false);
                }

                EnsureCharSelectToolbar(__instance, bgContainer, styles, idx);
                return;
            }

            // 若未提供高清静态原画，则回退为序列帧动态背景
            EnsureCharSelectToolbar(__instance, bgContainer, styles, 0);
            if (targetBg.GetNodeOrNull<Node>(BgNodeName) == null)
            {
                SpriteFrames bgFrames = UiAssetBank.GetOrBuildCharSelectBgFrames();
                if (bgFrames != null && bgFrames.HasAnimation("bg_loop"))
                {
                    Texture2D firstFrame = bgFrames.GetFrameTexture("bg_loop", 0);
                    float w = (firstFrame != null && firstFrame.GetWidth() > 0) ? firstFrame.GetWidth() : 1920f;
                    float h = (firstFrame != null && firstFrame.GetHeight() > 0) ? firstFrame.GetHeight() : 1080f;

                    var animBg = new AnimatedSprite2D
                    {
                        Name = BgNodeName,
                        SpriteFrames = bgFrames,
                        Animation = "bg_loop",
                        Centered = false,
                        Position = new Vector2(-40f, -30f),
                        Scale = new Vector2(1890f / w, 1063f / h),
                        TextureFilter = CanvasItem.TextureFilterEnum.Linear
                    };

                    targetBg.AddChild(animBg);
                    targetBg.MoveChild(animBg, 0);
                    animBg.Play("bg_loop");
                    GD.Print("[BattleMageMod] 选人界面大立绘已替换为战法动态背景（序列帧模式）");
                }
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr("[BattleMageMod] 替换选人界面背景异常: " + ex);
        }
    }

    /// <summary>
    /// 创建或刷新选人界面左上角的背景切换与语音试听工具栏
    /// </summary>
    private static void EnsureCharSelectToolbar(
        NCharacterSelectScreen screen,
        Control bgContainer,
        List<BgStyle> styles,
        int currentBgIndex)
    {
        HBoxContainer toolbar = screen.GetNodeOrNull<HBoxContainer>(ToolbarName);
        if (toolbar == null || !GodotObject.IsInstanceValid(toolbar))
        {
            toolbar = new HBoxContainer
            {
                Name = ToolbarName,
                AnchorLeft = 0f,
                AnchorTop = 0f,
                AnchorRight = 0f,
                AnchorBottom = 0f,
                OffsetLeft = 28f,
                OffsetTop = 26f,
                OffsetRight = 28f,
                OffsetBottom = 72f,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            toolbar.AddThemeConstantOverride("separation", 12);
            screen.AddChild(toolbar);
        }

        // 背景切换按钮（存在 2 套及以上背景时显示）
        Button bgBtn = toolbar.GetNodeOrNull<Button>(SwitchBtnName);
        if (styles.Count > 1)
        {
            if (bgBtn == null || !GodotObject.IsInstanceValid(bgBtn))
            {
                bgBtn = CreateToolbarPillButton(SwitchBtnName);
                bgBtn.TooltipText = "点击切换战法选人界面动态背景款式";
                bgBtn.Pressed += () =>
                {
                    try
                    {
                        List<BgStyle> latestStyles = CollectBgStyles();
                        if (latestStyles.Count <= 1)
                        {
                            return;
                        }

                        int nextIdx = (Entry.Config.CharSelectBgIndex + 1) % latestStyles.Count;
                        Entry.Config.CharSelectBgIndex = nextIdx;
                        Entry.Config.Save(Entry.ModDir);

                        if (GodotObject.IsInstanceValid(bgContainer))
                        {
                            Control targetBg = FindTargetBgNode(bgContainer);
                            Node2D liveBg = targetBg?.GetNodeOrNull<Node2D>(BgNodeName);
                            if (liveBg != null && GodotObject.IsInstanceValid(liveBg))
                            {
                                ApplyStyleToLiveBg(liveBg, latestStyles[nextIdx], animateFade: true);
                            }
                        }

                        if (GodotObject.IsInstanceValid(bgBtn))
                        {
                            bgBtn.Text = FormatSwitchBtnText(latestStyles[nextIdx], nextIdx, latestStyles.Count);
                        }

                        if (GodotObject.IsInstanceValid(toolbar))
                        {
                            toolbar.ResetSize();
                        }

                        GD.Print($"[BattleMageMod] 选人界面背景已切换为: {latestStyles[nextIdx].Label} ({nextIdx + 1}/{latestStyles.Count})");
                    }
                    catch (Exception ex)
                    {
                        GD.PrintErr("[BattleMageMod] 切换选人背景失败: " + ex);
                    }
                };
                toolbar.AddChild(bgBtn);
            }

            bgBtn.Text = FormatSwitchBtnText(styles[currentBgIndex], currentBgIndex, styles.Count);
            bgBtn.Visible = true;
        }
        else if (bgBtn != null && GodotObject.IsInstanceValid(bgBtn))
        {
            bgBtn.Visible = false;
        }

        // 语音包切换/试听按钮
        Button voiceBtn = toolbar.GetNodeOrNull<Button>(VoiceSwitchBtnName);
        IReadOnlyList<VoiceBank.VoicePackInfo> packs = Entry.Config.VoiceEnabled
            ? VoiceBank.GetAvailablePacks(refresh: true)
            : Array.Empty<VoiceBank.VoicePackInfo>();

        if (packs.Count > 0)
        {
            if (voiceBtn == null || !GodotObject.IsInstanceValid(voiceBtn))
            {
                voiceBtn = CreateToolbarPillButton(VoiceSwitchBtnName);
                voiceBtn.TooltipText = "点击切换战法语音包并即时试听（多套语音放于 voices/ 子目录即可自动识别）";
                voiceBtn.Pressed += () =>
                {
                    try
                    {
                        var result = VoiceBank.CyclePackAndPreview();
                        if (GodotObject.IsInstanceValid(voiceBtn) && result.ActivePack != null)
                        {
                            voiceBtn.Text = FormatVoiceBtnText(result.ActivePack, result.ActiveIndex, result.TotalCount);
                        }

                        if (GodotObject.IsInstanceValid(toolbar))
                        {
                            toolbar.ResetSize();
                        }
                    }
                    catch (Exception ex)
                    {
                        GD.PrintErr("[BattleMageMod] 切换战法语音包失败: " + ex);
                    }
                };
                toolbar.AddChild(voiceBtn);
            }

            int activePackIdx = VoiceBank.GetActivePackIndex();
            if (activePackIdx < 0 || activePackIdx >= packs.Count)
            {
                activePackIdx = 0;
            }

            voiceBtn.Text = FormatVoiceBtnText(packs[activePackIdx], activePackIdx, packs.Count);
            voiceBtn.Visible = true;
        }
        else if (voiceBtn != null && GodotObject.IsInstanceValid(voiceBtn))
        {
            voiceBtn.Visible = false;
        }

        toolbar.Visible = styles.Count > 1 || packs.Count > 0;
        toolbar.ResetSize();
    }

    private static Button CreateToolbarPillButton(string name)
    {
        var btn = new Button
        {
            Name = name,
            CustomMinimumSize = new Vector2(0f, 46f),
            FocusMode = Control.FocusModeEnum.None,
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };

        btn.AddThemeStyleboxOverride("normal", MakeBtnStyle(new Color(0.11f, 0.07f, 0.12f, 0.8f), new Color(0.86f, 0.68f, 0.34f, 0.88f)));
        btn.AddThemeStyleboxOverride("hover", MakeBtnStyle(new Color(0.2f, 0.11f, 0.18f, 0.92f), new Color(1f, 0.84f, 0.44f, 1f)));
        btn.AddThemeStyleboxOverride("pressed", MakeBtnStyle(new Color(0.08f, 0.04f, 0.09f, 0.94f), new Color(0.95f, 0.76f, 0.36f, 1f)));
        btn.AddThemeFontSizeOverride("font_size", 19);
        btn.AddThemeColorOverride("font_color", new Color(0.99f, 0.94f, 0.8f, 1f));
        btn.AddThemeColorOverride("font_hover_color", new Color(1f, 0.98f, 0.88f, 1f));
        btn.AddThemeColorOverride("font_pressed_color", new Color(0.92f, 0.82f, 0.58f, 1f));
        btn.AddThemeColorOverride("font_outline_color", new Color(0.12f, 0.05f, 0.06f, 0.95f));
        btn.AddThemeConstantOverride("outline_size", 4);

        return btn;
    }

    private static string FormatSwitchBtnText(BgStyle style, int index, int total)
    {
        return $"✦ 切换背景 · {style.Label} ({index + 1}/{total})";
    }

    private static string FormatVoiceBtnText(VoiceBank.VoicePackInfo pack, int index, int total)
    {
        if (total <= 1)
        {
            return "♪ 战法语音 · " + pack.DisplayName + " (点击试听)";
        }
        return $"♪ 切换语音 · {pack.DisplayName} ({index + 1}/{total})";
    }

    private static StyleBoxFlat MakeBtnStyle(Color bg, Color border)
    {
        return new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            BorderWidthLeft = 2,
            BorderWidthTop = 2,
            BorderWidthRight = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            CornerRadiusBottomLeft = 10,
            CornerRadiusBottomRight = 10,
            ContentMarginLeft = 16f,
            ContentMarginRight = 16f,
            ContentMarginTop = 6f,
            ContentMarginBottom = 6f,
            ShadowColor = new Color(0f, 0f, 0f, 0.45f),
            ShadowSize = 6
        };
    }

    /// <summary>
    /// 切换背景款式时，平滑淡入新主图并同步法阵与炫纹群的位置缩放
    /// </summary>
    private static void ApplyStyleToLiveBg(Node2D root, BgStyle style, bool animateFade)
    {
        Sprite2D masterBg = root.GetNodeOrNull<Sprite2D>("MasterBg");
        if (masterBg == null || !GodotObject.IsInstanceValid(masterBg))
        {
            return;
        }

        masterBg.Texture = style.Texture;
        if (animateFade)
        {
            masterBg.Modulate = new Color(1f, 1f, 1f, 0.35f);
            masterBg.CreateTween()
                .TweenProperty(masterBg, "modulate:a", Variant.From(1f), 0.24)
                .SetTrans(Tween.TransitionType.Sine)
                .SetEase(Tween.EaseType.Out);
        }

        Sprite2D skyMagicCircle = masterBg.GetNodeOrNull<Sprite2D>("SkyMagicCircle");
        if (skyMagicCircle != null && GodotObject.IsInstanceValid(skyMagicCircle))
        {
            skyMagicCircle.Position = style.MagicCirclePos;
            skyMagicCircle.Scale = new Vector2(style.MagicCircleScale, style.MagicCircleScale);
        }

        Node2D chaserFxGroup = masterBg.GetNodeOrNull<Node2D>("ChaserFxGroup");
        if (chaserFxGroup != null && GodotObject.IsInstanceValid(chaserFxGroup))
        {
            chaserFxGroup.Position = style.OrbPos;
            chaserFxGroup.Scale = new Vector2(style.OrbGroupScale, style.OrbGroupScale);
        }
    }

    private static void HideIfPresent(Node parent, string childName)
    {
        CanvasItem node = parent.GetNodeOrNull<CanvasItem>(childName);
        if (node != null && GodotObject.IsInstanceValid(node))
        {
            node.Visible = false;
        }
    }

    /// <summary>
    /// 构建 60FPS 实时动态选人背景：主立绘呼吸缩放 + 天空法阵旋转 + 炫纹光环/爆发 + 玫瑰花瓣与星尘粒子
    /// </summary>
    private static Node2D BuildLive60FpsBackground(Control targetBg, BgStyle style)
    {
        Texture2D texture = style.Texture;
        float texW = texture.GetWidth() > 0 ? texture.GetWidth() : 1920f;
        float texH = texture.GetHeight() > 0 ? texture.GetHeight() : 1080f;

        var root = new Node2D
        {
            Name = BgNodeName,
            Position = new Vector2(1028f, 543f),
            Scale = new Vector2(1920f / texW * 1.04f, 1080f / texH * 1.04f)
        };
        targetBg.AddChild(root);
        targetBg.MoveChild(root, 0);

        // 视口自适应缩放（延迟一帧执行，并监听窗口大小变化）
        Callable fitCallable = Callable.From(FitToViewport);
        fitCallable.CallDeferred();

        Window win = targetBg.GetTree()?.Root;
        if (win != null && GodotObject.IsInstanceValid(win))
        {
            Action onResize = () => fitCallable.CallDeferred();
            win.SizeChanged += onResize;
            root.TreeExited += () =>
            {
                if (GodotObject.IsInstanceValid(win))
                {
                    win.SizeChanged -= onResize;
                }
            };
        }

        // 主立绘及轻微呼吸缩放动画
        var masterBg = new Sprite2D
        {
            Name = "MasterBg",
            Texture = texture,
            Centered = true,
            Scale = Vector2.One,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear
        };
        root.AddChild(masterBg);

        Tween breatheTween = masterBg.CreateTween();
        breatheTween.SetLoops();
        breatheTween.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        breatheTween.TweenProperty(masterBg, "scale", Variant.From(new Vector2(1.012f, 1.012f)), 2.8);
        breatheTween.TweenProperty(masterBg, "scale", Variant.From(Vector2.One), 2.8);

        // 加法混合材质（用于法阵、炫纹与星尘）
        var addMaterial = new CanvasItemMaterial
        {
            BlendMode = CanvasItemMaterial.BlendModeEnum.Add
        };

        // 天空大魔法阵
        Texture2D fxMagicCircle = UiAssetBank.GetFxMagicCircle();
        if (fxMagicCircle != null)
        {
            var magicCircle = new Sprite2D
            {
                Name = "SkyMagicCircle",
                Texture = fxMagicCircle,
                Centered = true,
                Position = style.MagicCirclePos,
                Scale = new Vector2(style.MagicCircleScale, style.MagicCircleScale),
                Modulate = new Color(1f, 0.94f, 0.78f, 0.28f),
                Material = addMaterial,
                TextureFilter = CanvasItem.TextureFilterEnum.Linear
            };
            masterBg.AddChild(magicCircle);

            Tween circleTween = magicCircle.CreateTween();
            circleTween.SetLoops();
            circleTween.TweenProperty(magicCircle, "rotation", Variant.From(MathF.PI * 2f), 48.0).From(Variant.From(0f));
        }

        // 炫纹特效组（内外双环 + 脉冲爆发）
        var chaserGroup = new Node2D
        {
            Name = "ChaserFxGroup",
            Position = style.OrbPos,
            Scale = new Vector2(style.OrbGroupScale, style.OrbGroupScale)
        };
        masterBg.AddChild(chaserGroup);

        Texture2D fxChaserRing = UiAssetBank.GetFxChaserRing();
        if (fxChaserRing != null)
        {
            var innerRing = new Sprite2D
            {
                Name = "ChaserRingInner",
                Texture = fxChaserRing,
                Centered = true,
                Scale = new Vector2(0.92f, 0.92f),
                Modulate = new Color(0.88f, 0.94f, 1f, 0.72f),
                Material = addMaterial,
                TextureFilter = CanvasItem.TextureFilterEnum.Linear
            };
            chaserGroup.AddChild(innerRing);

            Tween innerTween = innerRing.CreateTween();
            innerTween.SetLoops();
            innerTween.TweenProperty(innerRing, "rotation", Variant.From(MathF.PI * 2f), 6.5).From(Variant.From(0f));

            var outerRing = new Sprite2D
            {
                Name = "ChaserRingOuter",
                Texture = fxChaserRing,
                Centered = true,
                Scale = new Vector2(-1.16f, 1.16f),
                Modulate = new Color(0.96f, 0.78f, 1f, 0.48f),
                Material = addMaterial,
                TextureFilter = CanvasItem.TextureFilterEnum.Linear
            };
            chaserGroup.AddChild(outerRing);

            Tween outerTween = outerRing.CreateTween();
            outerTween.SetLoops();
            outerTween.TweenProperty(outerRing, "rotation", Variant.From(MathF.PI * -2f), 11.5).From(Variant.From(0f));
        }

        Texture2D fxChaserBurst = UiAssetBank.GetFxChaserBurst();
        if (fxChaserBurst != null)
        {
            var burst = new Sprite2D
            {
                Name = "ChaserBurst",
                Texture = fxChaserBurst,
                Centered = true,
                Scale = new Vector2(0.76f, 0.76f),
                Modulate = new Color(0.96f, 0.9f, 1f, 0.24f),
                Material = addMaterial,
                TextureFilter = CanvasItem.TextureFilterEnum.Linear
            };
            chaserGroup.AddChild(burst);

            Tween scaleTween = burst.CreateTween();
            scaleTween.SetLoops();
            scaleTween.SetParallel(false);
            scaleTween.TweenProperty(burst, "scale", Variant.From(new Vector2(0.88f, 0.88f)), 1.4).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            scaleTween.TweenProperty(burst, "scale", Variant.From(new Vector2(1.36f, 1.36f)), 0.55).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            scaleTween.TweenProperty(burst, "scale", Variant.From(new Vector2(0.76f, 0.76f)), 1.65).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);

            Tween alphaTween = burst.CreateTween();
            alphaTween.SetLoops();
            alphaTween.TweenProperty(burst, "modulate:a", Variant.From(0.42f), 1.4).SetTrans(Tween.TransitionType.Sine);
            alphaTween.TweenProperty(burst, "modulate:a", Variant.From(0.94f), 0.55).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            alphaTween.TweenProperty(burst, "modulate:a", Variant.From(0.24f), 1.65).SetTrans(Tween.TransitionType.Sine);

            Tween rotTween = burst.CreateTween();
            rotTween.SetLoops();
            rotTween.TweenProperty(burst, "rotation", Variant.From(MathF.PI * 2f), 18.0).From(Variant.From(0f));
        }

        // 飘落花瓣粒子
        Texture2D fxPetal = UiAssetBank.GetFxPetal();
        if (fxPetal != null)
        {
            var petalGradient = new Gradient
            {
                Offsets = new float[] { 0f, 0.12f, 0.82f, 1f },
                Colors = new Color[]
                {
                    new Color(1f, 1f, 1f, 0f),
                    new Color(1f, 0.95f, 0.95f, 0.92f),
                    new Color(1f, 0.92f, 0.94f, 0.85f),
                    new Color(1f, 1f, 1f, 0f)
                }
            };

            var petals = new CpuParticles2D
            {
                Name = "RosePetals",
                Texture = fxPetal,
                Position = new Vector2(220f, -600f),
                Amount = 20,
                Lifetime = 11.0,
                Preprocess = 9.0,
                LocalCoords = true,
                EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
                EmissionRectExtents = new Vector2(1150f, 60f),
                Direction = new Vector2(-0.48f, 1f),
                Spread = 22f,
                Gravity = new Vector2(-14f, 18f),
                InitialVelocityMin = 55f,
                InitialVelocityMax = 115f,
                AngularVelocityMin = -75f,
                AngularVelocityMax = 75f,
                AngleMin = 0f,
                AngleMax = 360f,
                ScaleAmountMin = 0.26f,
                ScaleAmountMax = 0.62f,
                ColorRamp = petalGradient,
                TextureFilter = CanvasItem.TextureFilterEnum.Linear
            };
            root.AddChild(petals);
        }

        // 上浮星尘粒子
        Texture2D fxStar = UiAssetBank.GetFxStar();
        if (fxStar != null)
        {
            var starGradient = new Gradient
            {
                Offsets = new float[] { 0f, 0.22f, 0.72f, 1f },
                Colors = new Color[]
                {
                    new Color(1f, 0.95f, 0.8f, 0f),
                    new Color(1f, 0.96f, 0.86f, 0.85f),
                    new Color(0.86f, 0.88f, 1f, 0.7f),
                    new Color(0.85f, 0.85f, 1f, 0f)
                }
            };

            var stars = new CpuParticles2D
            {
                Name = "StarDust",
                Texture = fxStar,
                Material = addMaterial,
                Position = new Vector2(0f, 120f),
                Amount = 32,
                Lifetime = 6.5,
                Preprocess = 6.0,
                LocalCoords = true,
                EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
                EmissionRectExtents = new Vector2(920f, 460f),
                Direction = new Vector2(-0.15f, -1f),
                Spread = 35f,
                Gravity = new Vector2(-4f, -10f),
                InitialVelocityMin = 14f,
                InitialVelocityMax = 42f,
                AngularVelocityMin = -35f,
                AngularVelocityMax = 35f,
                ScaleAmountMin = 0.22f,
                ScaleAmountMax = 0.68f,
                ColorRamp = starGradient,
                TextureFilter = CanvasItem.TextureFilterEnum.Linear
            };
            root.AddChild(stars);
        }

        return root;

        void FitToViewport()
        {
            if (!GodotObject.IsInstanceValid(targetBg) || !GodotObject.IsInstanceValid(root))
            {
                return;
            }

            Rect2 viewportRect = targetBg.GetViewportRect();
            if (viewportRect.Size.X <= 1f || viewportRect.Size.Y <= 1f)
            {
                return;
            }

            Transform2D canvasTransform = targetBg.GetGlobalTransformWithCanvas();
            if (Mathf.IsZeroApprox(canvasTransform.Determinant()))
            {
                return;
            }

            Transform2D inv = canvasTransform.AffineInverse();
            Vector2 p0 = inv * Vector2.Zero;
            Vector2 p1 = inv * new Vector2(viewportRect.Size.X, 0f);
            Vector2 p2 = inv * new Vector2(0f, viewportRect.Size.Y);
            Vector2 p3 = inv * viewportRect.Size;

            float minX = Mathf.Min(Mathf.Min(p0.X, p1.X), Mathf.Min(p2.X, p3.X));
            float maxX = Mathf.Max(Mathf.Max(p0.X, p1.X), Mathf.Max(p2.X, p3.X));
            float minY = Mathf.Min(Mathf.Min(p0.Y, p1.Y), Mathf.Min(p2.Y, p3.Y));
            float maxY = Mathf.Max(Mathf.Max(p0.Y, p1.Y), Mathf.Max(p2.Y, p3.Y));

            float spanX = maxX - minX;
            float spanY = maxY - minY;
            if (spanX <= 1f || spanY <= 1f)
            {
                return;
            }

            float fitScale = Mathf.Max(spanX / texW, spanY / texH) * 1.035f;
            root.Position = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            root.Scale = new Vector2(fitScale, fitScale);
        }
    }
}
