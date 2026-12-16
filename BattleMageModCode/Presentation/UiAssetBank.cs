using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class UiAssetBank
{
	private sealed class DecodedBundle
	{
		public Image CharSelectBgMaster;

		public Image CharSelectBgMaster2;

		public Image FxChaserRing;

		public Image FxChaserBurst;

		public Image FxMagicCircle;

		public Image FxPetal;

		public Image FxStar;

		public List<Image> CharSelectBgFrames = new List<Image>();

		public Image RestSiteSit;

		public List<Image> MerchantIntroFrames = new List<Image>();

		public List<Image> MerchantLoopFrames = new List<Image>();

		public Image CharSelectIcon;

		public Image CharSelectLocked;

		public Image CharacterIcon;

		public Image CharacterIconOutline;

		public Image MapMarker;

		public Image[] OrbLayers = new Image[5];

		public Image TransitionMask;

		public Image TrailChaserStar;

		public Image TrailStarSpark;

		public Image HandPoint;

		public Image HandRock;

		public Image HandPaper;

		public Image HandScissors;
	}

	internal const string MerchantAnimIntro = "intro";

	internal const string MerchantAnimLoop = "loop";

	internal static readonly Vector2 MerchantAnchorOffset = new Vector2(-280f, -468f);

	private static string _uiRoot;

	private static ModConfig _config;

	private static Task<DecodedBundle> _preloadTask;

	private static DecodedBundle _decoded;

	private static bool _loaded;

	private static Texture2D _charSelectBgMaster;

	private static Texture2D _charSelectBgMaster2;

	private static Texture2D _fxChaserRing;

	private static Texture2D _fxChaserBurst;

	private static Texture2D _fxMagicCircle;

	private static Texture2D _fxPetal;

	private static Texture2D _fxStar;

	private static SpriteFrames _charSelectBgFrames;

	private static Texture2D _restSiteTexture;

	private static SpriteFrames _merchantFrames;

	private static Texture2D _charSelectIcon;

	private static Texture2D _charSelectLocked;

	private static Texture2D _characterIcon;

	private static Texture2D _characterIconOutline;

	private static Texture2D _mapMarker;

	private static Texture2D[] _orbLayers;

	private static Texture2D _transitionMask;

	private static Texture2D _trailChaserStar;

	private static Texture2D _trailStarSpark;

	private static Texture2D _handPoint;

	private static Texture2D _handRock;

	private static Texture2D _handPaper;

	private static Texture2D _handScissors;

	internal static void StartPreload(string modDir, ModConfig config)
	{
		_uiRoot = Path.Combine(modDir, "ui");
		_config = config;
		if (!Directory.Exists(_uiRoot))
		{
			GD.Print("[BattleMageMod] 未检测到 ui/ 目录，跳过非战斗场景与 UI 替换。");
			return;
		}
		_preloadTask = Task.Run(() => DecodeBundle(_uiRoot));
	}

	private static Image TryLoadImage(string path)
	{
		try
		{
			if (!File.Exists(path))
			{
				return null;
			}
			Image val = Image.LoadFromFile(path);
			return val != null && !val.IsEmpty() ? val : null;
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 加载 UI 图片失败 " + path + ": " + ex.Message);
			return null;
		}
	}

	private static List<Image> LoadSequence(string dirPath)
	{
		List<Image> list = new List<Image>();
		if (!Directory.Exists(dirPath))
		{
			return list;
		}
		string[] files = Directory.GetFiles(dirPath, "*.webp");
		if (files.Length == 0)
		{
			files = Directory.GetFiles(dirPath, "*.png");
		}
		Array.Sort(files, StringComparer.OrdinalIgnoreCase);
		foreach (string file in files)
		{
			Image val = TryLoadImage(file);
			if (val != null)
			{
				list.Add(val);
			}
		}
		return list;
	}

	private static DecodedBundle DecodeBundle(string uiRoot)
	{
		string path = Path.Combine(uiRoot, "char_select_fx");
		DecodedBundle decodedBundle = new DecodedBundle
		{
			CharSelectBgMaster = TryLoadImage(Path.Combine(path, "bg_master.webp")) ?? TryLoadImage(Path.Combine(path, "bg_master.png")),
			CharSelectBgMaster2 = TryLoadImage(Path.Combine(path, "bg_master_2.webp")) ?? TryLoadImage(Path.Combine(path, "bg_master_2.png")),
			FxChaserRing = TryLoadImage(Path.Combine(path, "bg_fx_chaser_ring.png")),
			FxChaserBurst = TryLoadImage(Path.Combine(path, "bg_fx_chaser_burst.png")),
			FxMagicCircle = TryLoadImage(Path.Combine(path, "bg_fx_magic_circle.png")),
			FxPetal = TryLoadImage(Path.Combine(path, "bg_fx_petal.png")),
			FxStar = TryLoadImage(Path.Combine(path, "bg_fx_star.png")),
			CharSelectBgFrames = LoadSequence(Path.Combine(uiRoot, "char_select_bg")),
			RestSiteSit = TryLoadImage(Path.Combine(uiRoot, "rest_site", "rest_site_sit.png")),
			MerchantIntroFrames = LoadSequence(Path.Combine(uiRoot, "merchant", "intro")),
			MerchantLoopFrames = LoadSequence(Path.Combine(uiRoot, "merchant", "loop")),
			CharSelectIcon = TryLoadImage(Path.Combine(uiRoot, "char_select_icon.png")),
			CharSelectLocked = TryLoadImage(Path.Combine(uiRoot, "char_select_locked.png")),
			CharacterIcon = TryLoadImage(Path.Combine(uiRoot, "character_icon.png")),
			CharacterIconOutline = TryLoadImage(Path.Combine(uiRoot, "character_icon_outline.png")),
			MapMarker = TryLoadImage(Path.Combine(uiRoot, "map_marker.png")),
			TransitionMask = TryLoadImage(Path.Combine(uiRoot, "transition", "battlemage_transition.png")),
			TrailChaserStar = TryLoadImage(Path.Combine(uiRoot, "trail", "trail_chaser_star.png")),
			TrailStarSpark = TryLoadImage(Path.Combine(uiRoot, "trail", "trail_star_spark.png")),
			HandPoint = TryLoadImage(Path.Combine(uiRoot, "hands", "hand_point.png")),
			HandRock = TryLoadImage(Path.Combine(uiRoot, "hands", "hand_rock.png")),
			HandPaper = TryLoadImage(Path.Combine(uiRoot, "hands", "hand_paper.png")),
			HandScissors = TryLoadImage(Path.Combine(uiRoot, "hands", "hand_scissors.png"))
		};
		for (int i = 0; i < 5; i++)
		{
			decodedBundle.OrbLayers[i] = TryLoadImage(Path.Combine(uiRoot, $"orb_layer_{i + 1}.png"));
		}
		GD.Print($"[BattleMageMod] UI/场景素材预解码完成 (选人背景={decodedBundle.CharSelectBgFrames.Count}帧, 商店={decodedBundle.MerchantIntroFrames.Count}+{decodedBundle.MerchantLoopFrames.Count}帧)");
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
			if (_preloadTask != null)
			{
				_decoded = _preloadTask.GetAwaiter().GetResult();
				_preloadTask = null;
			}
			else if (!string.IsNullOrEmpty(_uiRoot) && Directory.Exists(_uiRoot))
			{
				_decoded = DecodeBundle(_uiRoot);
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 等待 UI 资产预解码异常: " + ex);
		}
		_loaded = true;
		return _decoded;
	}

	private static Texture2D ToTexture(ref Image srcImg, ref Texture2D cache)
	{
		if (cache != null && GodotObject.IsInstanceValid(cache))
		{
			return cache;
		}
		if (srcImg == null)
		{
			return null;
		}
		cache = ImageTexture.CreateFromImage(srcImg);
		srcImg = null;
		return cache;
	}

	internal static Texture2D GetCharSelectBgMaster()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.CharSelectBgMaster, ref _charSelectBgMaster);
	}

	internal static Texture2D GetCharSelectBgMaster2()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.CharSelectBgMaster2, ref _charSelectBgMaster2);
	}

	internal static Texture2D GetFxChaserRing()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.FxChaserRing, ref _fxChaserRing);
	}

	internal static Texture2D GetFxChaserBurst()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.FxChaserBurst, ref _fxChaserBurst);
	}

	internal static Texture2D GetFxMagicCircle()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.FxMagicCircle, ref _fxMagicCircle);
	}

	internal static Texture2D GetFxPetal()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.FxPetal, ref _fxPetal);
	}

	internal static Texture2D GetFxStar()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.FxStar, ref _fxStar);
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
		foreach (Image charSelectBgFrame in decodedBundle.CharSelectBgFrames)
		{
			val.AddFrame(val2, ImageTexture.CreateFromImage(charSelectBgFrame), 1f, -1);
		}
		decodedBundle.CharSelectBgFrames.Clear();
		_charSelectBgFrames = val;
		return _charSelectBgFrames;
	}

	internal static Texture2D GetRestSiteTexture()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.RestSiteSit, ref _restSiteTexture);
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
			foreach (Image merchantIntroFrame in decodedBundle.MerchantIntroFrames)
			{
				val.AddFrame(val2, ImageTexture.CreateFromImage(merchantIntroFrame), 1f, -1);
			}
			decodedBundle.MerchantIntroFrames.Clear();
		}
		if (flag2)
		{
			StringName val3 = new StringName(MerchantAnimLoop);
			val.AddAnimation(val3);
			val.SetAnimationLoop(val3, true);
			val.SetAnimationSpeed(val3, Math.Max(5.5, merchantFps * 0.6));
			foreach (Image merchantLoopFrame in decodedBundle.MerchantLoopFrames)
			{
				val.AddFrame(val3, ImageTexture.CreateFromImage(merchantLoopFrame), 1f, -1);
			}
			decodedBundle.MerchantLoopFrames.Clear();
		}
		_merchantFrames = val;
		return _merchantFrames;
	}

	internal static Texture2D GetCharSelectIcon()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.CharSelectIcon, ref _charSelectIcon);
	}

	internal static Texture2D GetCharSelectLockedIcon()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.CharSelectLocked, ref _charSelectLocked);
	}

	internal static Texture2D GetCharacterIcon()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.CharacterIcon, ref _characterIcon);
	}

	internal static Texture2D GetCharacterIconOutline()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.CharacterIconOutline, ref _characterIconOutline);
	}

	internal static Texture2D GetMapMarker()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.MapMarker, ref _mapMarker);
	}

	internal static Texture2D[] GetOrbLayers()
	{
		if (_orbLayers != null && _orbLayers.Length == 5 && _orbLayers[0] != null && GodotObject.IsInstanceValid(_orbLayers[0]))
		{
			return _orbLayers;
		}
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null || decodedBundle.OrbLayers == null)
		{
			return null;
		}
		Texture2D[] array = new Texture2D[5];
		for (int i = 0; i < 5; i++)
		{
			if (decodedBundle.OrbLayers[i] == null)
			{
				return null;
			}
			array[i] = ImageTexture.CreateFromImage(decodedBundle.OrbLayers[i]);
			decodedBundle.OrbLayers[i] = null;
		}
		_orbLayers = array;
		return _orbLayers;
	}

	internal static Texture2D GetTransitionMask()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.TransitionMask, ref _transitionMask);
	}

	internal static Texture2D GetTrailChaserStar()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.TrailChaserStar, ref _trailChaserStar);
	}

	internal static Texture2D GetTrailStarSpark()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.TrailStarSpark, ref _trailStarSpark);
	}

	internal static Texture2D GetHandPoint()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.HandPoint, ref _handPoint);
	}

	internal static Texture2D GetHandRock()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.HandRock, ref _handRock);
	}

	internal static Texture2D GetHandPaper()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.HandPaper, ref _handPaper);
	}

	internal static Texture2D GetHandScissors()
	{
		DecodedBundle decodedBundle = EnsureDecoded();
		if (decodedBundle == null)
		{
			return null;
		}
		return ToTexture(ref decodedBundle.HandScissors, ref _handScissors);
	}
}
