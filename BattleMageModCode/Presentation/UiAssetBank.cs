using System;
using System.Collections.Generic;
using Godot;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// [R7 #VIS-15] 合规收口：ui/ 素材统一改由 .pck + res:// 加载。
/// 不再使用 System.IO，图片一律用 ResourceLoader.Load&lt;Texture2D&gt;，目录枚举用 Godot 的 DirAccess。
/// </summary>
internal static class UiAssetBank
{
	internal const string UiRoot = "res://ui";

	internal const string MerchantAnimIntro = "intro";

	internal const string MerchantAnimLoop = "loop";

	internal static readonly Vector2 MerchantAnchorOffset = new Vector2(-280f, -468f);

	private sealed class DecodedBundle
	{
		public Texture2D CharSelectBgMaster;

		public Texture2D CharSelectBgMaster2;

		public Texture2D FxChaserRing;

		public Texture2D FxChaserBurst;

		public Texture2D FxMagicCircle;

		public Texture2D FxPetal;

		public Texture2D FxStar;

		public List<Texture2D> CharSelectBgFrames = new List<Texture2D>();

		public Texture2D RestSiteSit;

		public List<Texture2D> MerchantIntroFrames = new List<Texture2D>();

		public List<Texture2D> MerchantLoopFrames = new List<Texture2D>();

		public Texture2D CharSelectIcon;

		public Texture2D CharSelectLocked;

		public Texture2D CharacterIcon;

		public Texture2D CharacterIconOutline;

		public Texture2D MapMarker;

		public Texture2D[] OrbLayers = new Texture2D[5];

		public Texture2D TransitionMask;

		public Texture2D TrailChaserStar;

		public Texture2D TrailStarSpark;

		public Texture2D HandPoint;

		public Texture2D HandRock;

		public Texture2D HandPaper;

		public Texture2D HandScissors;
	}

	private static ModConfig _config;

	private static DecodedBundle _decoded;

	private static bool _loaded;

	private static SpriteFrames _charSelectBgFrames;

	private static SpriteFrames _merchantFrames;

	internal static void StartPreload(ModConfig config)
	{
		_config = config;
	}

	/// <summary>[R7 #VIS-15] 合规收口：图片统一用 ResourceLoader 加载（res:// 已在 .pck 内）。</summary>
	private static Texture2D TryLoadTexture(string path)
	{
		try
		{
			if (!ResourceLoader.Exists(path))
			{
				return null;
			}
			Texture2D texture = ResourceLoader.Load<Texture2D>(path);
			return texture != null && GodotObject.IsInstanceValid(texture) ? texture : null;
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 加载 UI 图片失败 " + path + ": " + ex.Message);
			return null;
		}
	}

	/// <summary>[R7 #VIS-15] 合规收口：目录枚举改用 Godot 的 DirAccess。</summary>
	private static List<Texture2D> LoadSequence(string dirPath)
	{
		List<Texture2D> list = new List<Texture2D>();
		string[] files;
		try
		{
			files = DirAccess.GetFilesAt(dirPath);
		}
		catch
		{
			return list;
		}
		Array.Sort(files, StringComparer.OrdinalIgnoreCase);
		foreach (string file in files)
		{
			if (!file.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && !file.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			Texture2D texture = TryLoadTexture(dirPath + "/" + file);
			if (texture != null)
			{
				list.Add(texture);
			}
		}
		return list;
	}

	private static DecodedBundle DecodeBundle()
	{
		string path = UiRoot + "/char_select_fx";
		DecodedBundle decodedBundle = new DecodedBundle
		{
			CharSelectBgMaster = TryLoadTexture(path + "/bg_master.webp") ?? TryLoadTexture(path + "/bg_master.png"),
			CharSelectBgMaster2 = TryLoadTexture(path + "/bg_master_2.webp") ?? TryLoadTexture(path + "/bg_master_2.png"),
			FxChaserRing = TryLoadTexture(path + "/bg_fx_chaser_ring.png"),
			FxChaserBurst = TryLoadTexture(path + "/bg_fx_chaser_burst.png"),
			FxMagicCircle = TryLoadTexture(path + "/bg_fx_magic_circle.png"),
			FxPetal = TryLoadTexture(path + "/bg_fx_petal.png"),
			FxStar = TryLoadTexture(path + "/bg_fx_star.png"),
			CharSelectBgFrames = LoadSequence(UiRoot + "/char_select_bg"),
			RestSiteSit = TryLoadTexture(UiRoot + "/rest_site/rest_site_sit.png"),
			MerchantIntroFrames = LoadSequence(UiRoot + "/merchant/intro"),
			MerchantLoopFrames = LoadSequence(UiRoot + "/merchant/loop"),
			CharSelectIcon = TryLoadTexture(UiRoot + "/char_select_icon.png"),
			CharSelectLocked = TryLoadTexture(UiRoot + "/char_select_locked.png"),
			CharacterIcon = TryLoadTexture(UiRoot + "/character_icon.png"),
			CharacterIconOutline = TryLoadTexture(UiRoot + "/character_icon_outline.png"),
			MapMarker = TryLoadTexture(UiRoot + "/map_marker.png"),
			TransitionMask = TryLoadTexture(UiRoot + "/transition/battlemage_transition.png"),
			TrailChaserStar = TryLoadTexture(UiRoot + "/trail/trail_chaser_star.png"),
			TrailStarSpark = TryLoadTexture(UiRoot + "/trail/trail_star_spark.png"),
			HandPoint = TryLoadTexture(UiRoot + "/hands/hand_point.png"),
			HandRock = TryLoadTexture(UiRoot + "/hands/hand_rock.png"),
			HandPaper = TryLoadTexture(UiRoot + "/hands/hand_paper.png"),
			HandScissors = TryLoadTexture(UiRoot + "/hands/hand_scissors.png")
		};
		for (int i = 0; i < 5; i++)
		{
			decodedBundle.OrbLayers[i] = TryLoadTexture(UiRoot + "/orb_layer_" + (i + 1) + ".png");
		}
		GD.Print($"[BattleMageMod] UI/场景素材加载完成 (选人背景={decodedBundle.CharSelectBgFrames.Count}帧, 商店={decodedBundle.MerchantIntroFrames.Count}+{decodedBundle.MerchantLoopFrames.Count}帧)");
		return decodedBundle;
	}

	private static DecodedBundle EnsureDecoded()
	{
		if (_loaded)
		{
			return _decoded;
		}
		try
		{
			_decoded = DecodeBundle();
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 加载 UI 资产异常: " + ex);
		}
		_loaded = true;
		return _decoded;
	}

	internal static Texture2D GetCharSelectBgMaster()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.CharSelectBgMaster;
	}

	internal static Texture2D GetCharSelectBgMaster2()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.CharSelectBgMaster2;
	}

	internal static Texture2D GetFxChaserRing()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.FxChaserRing;
	}

	internal static Texture2D GetFxChaserBurst()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.FxChaserBurst;
	}

	internal static Texture2D GetFxMagicCircle()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.FxMagicCircle;
	}

	internal static Texture2D GetFxPetal()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.FxPetal;
	}

	internal static Texture2D GetFxStar()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.FxStar;
	}

	internal static SpriteFrames GetOrBuildCharSelectBgFrames()
	{
		if (_charSelectBgFrames != null && GodotObject.IsInstanceValid(_charSelectBgFrames))
		{
			return _charSelectBgFrames;
		}
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null || decodedBundle.CharSelectBgFrames == null || decodedBundle.CharSelectBgFrames.Count == 0)
		{
			return null;
		}
		SpriteFrames val = new SpriteFrames();
		if (val.HasAnimation("default"))
		{
			val.RemoveAnimation("default");
		}
		StringName val2 = new StringName("bg_loop");
		val.AddAnimation(val2);
		val.SetAnimationLoop(val2, true);
		val.SetAnimationSpeed(val2, (_config ?? new ModConfig()).CharSelectBgFps);
		foreach (Texture2D charSelectBgFrame in decodedBundle.CharSelectBgFrames)
		{
			val.AddFrame(val2, charSelectBgFrame, 1f, -1);
		}
		decodedBundle.CharSelectBgFrames.Clear();
		_charSelectBgFrames = val;
		return _charSelectBgFrames;
	}

	internal static Texture2D GetRestSiteTexture()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.RestSiteSit;
	}

	internal static SpriteFrames GetOrBuildMerchantFrames()
	{
		if (_merchantFrames != null && GodotObject.IsInstanceValid(_merchantFrames))
		{
			return _merchantFrames;
		}
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		bool flag = decodedBundle.MerchantIntroFrames != null && decodedBundle.MerchantIntroFrames.Count > 0;
		bool flag2 = decodedBundle.MerchantLoopFrames != null && decodedBundle.MerchantLoopFrames.Count > 0;
		if (!flag && !flag2)
		{
			return null;
		}
		SpriteFrames val = new SpriteFrames();
		if (val.HasAnimation("default"))
		{
			val.RemoveAnimation("default");
		}
		double merchantFps = (_config ?? new ModConfig()).MerchantFps;
		if (flag)
		{
			StringName val2 = new StringName(MerchantAnimIntro);
			val.AddAnimation(val2);
			val.SetAnimationLoop(val2, false);
			val.SetAnimationSpeed(val2, merchantFps);
			foreach (Texture2D merchantIntroFrame in decodedBundle.MerchantIntroFrames)
			{
				val.AddFrame(val2, merchantIntroFrame, 1f, -1);
			}
			decodedBundle.MerchantIntroFrames.Clear();
		}
		if (flag2)
		{
			StringName val3 = new StringName(MerchantAnimLoop);
			val.AddAnimation(val3);
			val.SetAnimationLoop(val3, true);
			val.SetAnimationSpeed(val3, Math.Max(5.5, merchantFps * 0.6));
			foreach (Texture2D merchantLoopFrame in decodedBundle.MerchantLoopFrames)
			{
				val.AddFrame(val3, merchantLoopFrame, 1f, -1);
			}
			decodedBundle.MerchantLoopFrames.Clear();
		}
		_merchantFrames = val;
		return _merchantFrames;
	}

	internal static Texture2D GetCharSelectIcon()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.CharSelectIcon;
	}

	internal static Texture2D GetCharSelectLockedIcon()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.CharSelectLocked;
	}

	internal static Texture2D GetCharacterIcon()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.CharacterIcon;
	}

	internal static Texture2D GetCharacterIconOutline()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.CharacterIconOutline;
	}

	internal static Texture2D GetMapMarker()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.MapMarker;
	}

	internal static Texture2D[] GetOrbLayers()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null || decodedBundle.OrbLayers == null)
		{
			return null;
		}
		for (int i = 0; i < decodedBundle.OrbLayers.Length; i++)
		{
			if (decodedBundle.OrbLayers[i] == null)
			{
				return null;
			}
		}
		return decodedBundle.OrbLayers;
	}

	internal static Texture2D GetTransitionMask()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.TransitionMask;
	}

	internal static Texture2D GetTrailChaserStar()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.TrailChaserStar;
	}

	internal static Texture2D GetTrailStarSpark()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.TrailStarSpark;
	}

	internal static Texture2D GetHandPoint()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.HandPoint;
	}

	internal static Texture2D GetHandRock()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.HandRock;
	}

	internal static Texture2D GetHandPaper()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.HandPaper;
	}

	internal static Texture2D GetHandScissors()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		return decodedBundle?.HandScissors;
	}
}