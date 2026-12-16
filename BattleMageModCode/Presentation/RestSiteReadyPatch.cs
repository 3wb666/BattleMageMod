using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.RestSite;

namespace BattleMageMod.BattleMageModCode.Presentation;

[HarmonyPatch(typeof(NRestSiteCharacter), "_Ready")]
public static class RestSiteReadyPatch
{
	internal const string VisualNodeName = "BattleMageRestVisual";

	internal static readonly Dictionary<ulong, Tween> FlameTweens = new Dictionary<ulong, Tween>();

	public static void Postfix(NRestSiteCharacter __instance)
	{
		try
		{
			if (__instance == null || !GodotObject.IsInstanceValid(__instance) || !BattleMageTarget.IsTarget(__instance.Player?.Character) || ((Node)__instance).GetNodeOrNull<Sprite2D>("BattleMageRestVisual") != null)
			{
				return;
			}
			Texture2D restSiteTexture = UiAssetBank.GetRestSiteTexture();
			if (restSiteTexture != null)
			{
				CanvasItem nodeOrNull = ((Node)__instance).GetNodeOrNull<CanvasItem>("SpineSprite");
				if (nodeOrNull != null && GodotObject.IsInstanceValid(nodeOrNull))
				{
					nodeOrNull.Visible = false;
				}
				ModConfig config = Entry.Config;
				float restSiteScale = config.RestSiteScale;
				float num = (float)restSiteTexture.GetHeight() * 0.5f;
				Sprite2D val = new Sprite2D
				{
					Name = "BattleMageRestVisual",
					Texture = restSiteTexture,
					Centered = true,
					Offset = new Vector2(0f, 0f - num),
					Position = new Vector2(113f + config.RestSiteOffsetX, 235f + config.RestSiteOffsetY),
					Scale = new Vector2(restSiteScale, restSiteScale),
					Modulate = new Color(1.04f, 0.96f, 0.88f, 1f),
					TextureFilter = (CanvasItem.TextureFilterEnum)2
				};
				((Node)__instance).AddChild(val, false, Node.InternalMode.Disabled);
				((Node)__instance).MoveChild(val, 0);
				Tween val2 = ((Node)val).CreateTween();
				val2.SetLoops(0);
				val2.SetTrans(Tween.TransitionType.Sine).SetEase((Tween.EaseType)2);
				val2.TweenProperty(val, "scale", new Vector2(restSiteScale * 0.994f, restSiteScale * 1.014f), 1.45);
				val2.TweenProperty(val, "scale", new Vector2(restSiteScale, restSiteScale), 1.45);
				Tween val3 = ((Node)val).CreateTween();
				val3.SetLoops(0);
				val3.SetTrans(Tween.TransitionType.Sine).SetEase((Tween.EaseType)2);
				val3.TweenProperty(val, "modulate", new Color(1.08f, 0.98f, 0.89f, 1f), 0.42);
				val3.TweenProperty(val, "modulate", new Color(1f, 0.92f, 0.84f, 1f), 0.36);
				val3.TweenProperty(val, "modulate", new Color(1.06f, 0.96f, 0.87f, 1f), 0.28);
				val3.TweenProperty(val, "modulate", new Color(1.02f, 0.94f, 0.86f, 1f), 0.48);
				ulong id = ((GodotObject)val).GetInstanceId();
				FlameTweens[id] = val3;
				((Node)val).TreeExited += () =>
				{
					FlameTweens.Remove(id);
				};
				GD.Print("[BattleMageMod] 营地篝火角色已替换为战法坐姿像");
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 替换营地篝火角色异常: " + ex);
		}
	}
}
