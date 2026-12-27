using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using FileAccess = Godot.FileAccess;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// [R7 #VIS-1] 皮肤切换：Godot 4 图集表现层。
/// 元数据一律用 <see cref="FileAccess"/> 读取 res://skins/&lt;skin&gt;/&lt;form&gt;/atlas_meta.json，
/// 图集页一律用 <see cref="ResourceLoader"/> 加载并以 CacheMode.Ignore 载入（不写入资源缓存），
/// 保证释放 SpriteFrames 后显存可被回收，满足"常驻显存 ≤ 2 套"的要求。
/// </summary>
internal static class SpriteBank
{
	// [R7 #VIS-1] 皮肤配色（Mod 设置项下拉的三个可选项）
	internal const string SkinColor01 = "color01";

	internal const string SkinColor02 = "color02";

	internal const string SkinColor06 = "color06";

	internal static readonly string[] AvailableSkins = { SkinColor01, SkinColor02, SkinColor06 };

	// [R7 #VIS-2] 两级按需加载的形态目录
	internal const string FormNormal = "normal";

	internal const string FormAwakened = "awakened";

	internal const string FormIntro = "intro";

	// [R7 #VIS-3] 图集动作名（19A_xxx）
	internal const string AnimIdle = "19A_000";

	internal const string AnimIntro = "19A_001";

	internal const string AnimApostle = "19A_026";

	internal const string AnimGuard = "19A_040";

	internal const string AnimHurtA = "19A_060";

	internal const string AnimHurtB = "19A_061";

	internal const string AnimDie = "19A_082";

	internal const string AnimAttackA = "19A_200";

	internal const string AnimAttackB = "19A_210";

	internal const string AnimCast = "19A_220";

	internal const string AnimMeteorAssault = "19A_320";

	internal const string AnimChaser = "19A_330";

	internal const string AnimSky = "19A_340";

	internal const string AnimBellatrix = "19A_500";

	internal const string AnimCastBurst = "19A_501";

	internal const string AnimSpin = "19A_520";

	internal const string AnimPress = "19A_530";

	internal const string AnimDoubleHammer = "19A_530_1";

	internal const string AnimMeteorStrike = "19A_540";

	internal const string AnimShatter = "19A_550";

	internal const string AnimLash = "19A_570";

	// [R7 #VIS-4] 贝亚娜变身特效的触发帧（0 基索引的第 6 帧）
	internal const int BellatrixEffectFrame = 5;

	private static string _activeSkin = SkinColor01;

	private static SpriteFrames? _normalFrames;

	private static SpriteFrames? _awakenedFrames;

	private static SpriteFrames? _introFrames;

	private static Vector2 _anchorOffset = new Vector2(-305f, -420.66f);

	private static bool _anchorResolved;

	/// <summary>[R7 #VIS-1] 皮肤切换：切换配色后触发，战斗中的表现层据此重建帧集。</summary>
	internal static event Action? SkinChanged;

	internal static string ActiveSkin => _activeSkin;

	/// <summary>[R7 #VIS-5] 显示偏移：直接取自 atlas_meta.json 的 offset_centered_false（Centered=false 语义）。</summary>
	internal static Vector2 AnchorOffset => _anchorOffset;

	internal static void Initialize(string skinId)
	{
		_activeSkin = NormalizeSkin(skinId);
		_anchorResolved = false;
		ReleaseAll();
	}

	internal static string NormalizeSkin(string skinId)
	{
		if (string.IsNullOrWhiteSpace(skinId))
		{
			return SkinColor01;
		}
		string trimmed = skinId.Trim().ToLowerInvariant();
		string[] skins = AvailableSkins;
		for (int i = 0; i < skins.Length; i++)
		{
			if (skins[i] == trimmed)
			{
				return trimmed;
			}
		}
		return SkinColor01;
	}

	/// <summary>[R7 #VIS-2] 两级按需加载：normal/ 常驻。</summary>
	internal static SpriteFrames? GetNormalFrames()
	{
		if (IsAlive(_normalFrames))
		{
			return _normalFrames;
		}
		_normalFrames = LoadSet(_activeSkin, FormNormal);
		return IsAlive(_normalFrames) ? _normalFrames : null;
	}

	/// <summary>[R7 #VIS-2] 两级按需加载：awakened/ 仅在《使徒化身》触发时载入。</summary>
	internal static SpriteFrames? GetAwakenedFrames()
	{
		if (IsAlive(_awakenedFrames))
		{
			return _awakenedFrames;
		}
		_awakenedFrames = LoadSet(_activeSkin, FormAwakened);
		return IsAlive(_awakenedFrames) ? _awakenedFrames : null;
	}

	/// <summary>[R7 #VIS-2] 两级按需加载：intro/ 仅 color01 提供，战斗开始时按需播放一次。</summary>
	internal static SpriteFrames? GetIntroFrames()
	{
		if (_activeSkin != SkinColor01)
		{
			return null;
		}
		if (IsAlive(_introFrames))
		{
			return _introFrames;
		}
		_introFrames = LoadSet(_activeSkin, FormIntro);
		return IsAlive(_introFrames) ? _introFrames : null;
	}

	/// <summary>[R7 #VIS-2] 两级按需加载：解除变身或战斗结束时释放 awakened/，显存回到 1 套。</summary>
	internal static void ReleaseAwakened()
	{
		DisposeFrames(ref _awakenedFrames);
	}

	internal static void ReleaseIntro()
	{
		DisposeFrames(ref _introFrames);
	}

	internal static void ReleaseAll()
	{
		DisposeFrames(ref _awakenedFrames);
		DisposeFrames(ref _introFrames);
		DisposeFrames(ref _normalFrames);
	}

	/// <summary>[R7 #VIS-1] 皮肤切换：切换配色后立即释放旧皮肤缓存并加载新皮肤，确保运行中永不驻留两套 normal/。</summary>
	internal static void SwitchSkin(string skinId)
	{
		string next = NormalizeSkin(skinId);
		if (next == _activeSkin)
		{
			return;
		}
		_activeSkin = next;
		_anchorResolved = false;
		ReleaseAll();
		GD.Print("[BattleMageMod] 皮肤切换: " + next);
		SkinChanged?.Invoke();
	}

	private static void DisposeFrames(ref SpriteFrames? frames)
	{
		if (frames == null)
		{
			return;
		}
		if (GodotObject.IsInstanceValid(frames))
		{
			frames.Dispose();
		}
		frames = null;
	}

	private static bool IsAlive(SpriteFrames? frames) => frames != null && GodotObject.IsInstanceValid(frames);

	/// <summary>
	/// [R7 #VIS-6] 图集解析：读取 atlas_meta.json，构建 AtlasTexture + SpriteFrames。
	/// 每帧：Atlas = sheets[frame.sheet].file，Region = region[4]，Margin = margin[4]（精确还原至 760×555 虚拟画布）。
	/// 动画帧率与循环直接取自 meta 的 target_fps / loop。
	/// </summary>
	private static SpriteFrames? LoadSet(string skin, string form)
	{
		string basePath = "res://skins/" + skin + "/" + form;
		string metaPath = basePath + "/atlas_meta.json";
		string json;
		try
		{
			using FileAccess file = FileAccess.Open(metaPath, FileAccess.ModeFlags.Read);
			if (file == null)
			{
				GD.PrintErr("[BattleMageMod] 缺少图集元数据: " + metaPath);
				return null;
			}
			json = file.GetAsText();
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 读取图集元数据失败 " + metaPath + ": " + ex.Message);
			return null;
		}

		try
		{
			using JsonDocument document = JsonDocument.Parse(json);
			JsonElement root = document.RootElement;

			List<Texture2D> sheets = LoadSheets(basePath, root);
			if (sheets.Count == 0)
			{
				GD.PrintErr("[BattleMageMod] 图集页加载失败: " + basePath);
				return null;
			}

			// [R7 #VIS-5] 显示偏移：Centered=false 时使用 offset_centered_false。
			if (!_anchorResolved && root.TryGetProperty("offset_centered_false", out JsonElement offsetFalse))
			{
				_anchorOffset = new Vector2((float)offsetFalse[0].GetDouble(), (float)offsetFalse[1].GetDouble());
				// [R7 #VIS-14] 锚点只解析一次：避免每次加载不同图集时重复覆盖 _anchorOffset。
				_anchorResolved = true;
			}

			SpriteFrames frames = new SpriteFrames();
			if (frames.HasAnimation("default"))
			{
				frames.RemoveAnimation("default");
			}

			int animationCount = 0;
			int frameCount = 0;
			if (root.TryGetProperty("actions", out JsonElement actions))
			{
				foreach (JsonProperty action in actions.EnumerateObject())
				{
					StringName animName = new StringName(action.Name);
					JsonElement anim = action.Value;
					frames.AddAnimation(animName);
					frames.SetAnimationLoop(animName, anim.TryGetProperty("loop", out JsonElement loop) && loop.GetBoolean());
					frames.SetAnimationSpeed(animName, anim.TryGetProperty("target_fps", out JsonElement fps) ? fps.GetDouble() : 24.0);
					if (!anim.TryGetProperty("frames", out JsonElement frameList))
					{
						continue;
					}
					foreach (JsonElement frame in frameList.EnumerateArray())
					{
						int sheetIndex = frame.GetProperty("sheet").GetInt32();
						if (sheetIndex < 0 || sheetIndex >= sheets.Count)
						{
							continue;
						}
						JsonElement region = frame.GetProperty("region");
						JsonElement margin = frame.GetProperty("margin");
						AtlasTexture atlasTexture = new AtlasTexture
						{
							Atlas = sheets[sheetIndex],
							Region = new Rect2((float)region[0].GetDouble(), (float)region[1].GetDouble(), (float)region[2].GetDouble(), (float)region[3].GetDouble()),
							Margin = new Rect2((float)margin[0].GetDouble(), (float)margin[1].GetDouble(), (float)margin[2].GetDouble(), (float)margin[3].GetDouble())
						};
						frames.AddFrame(animName, atlasTexture, 1f, -1);
						frameCount++;
					}
					animationCount++;
				}
			}

			if (animationCount == 0)
			{
				frames.Dispose();
				return null;
			}
			GD.Print($"[BattleMageMod] 图集就绪: {skin}/{form} 共 {animationCount} 组动作 {frameCount} 帧");
			return frames;
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 构建图集帧集失败 " + basePath + ": " + ex.Message);
			return null;
		}
	}

	private static List<Texture2D> LoadSheets(string basePath, JsonElement root)
	{
		List<Texture2D> sheets = new List<Texture2D>();
		if (!root.TryGetProperty("sheets", out JsonElement sheetList))
		{
			return sheets;
		}
		foreach (JsonElement sheet in sheetList.EnumerateArray())
		{
			string fileName = sheet.GetProperty("file").GetString() ?? string.Empty;
			if (string.IsNullOrEmpty(fileName))
			{
				continue;
			}
			string path = basePath + "/" + fileName;
			try
			{
				// [R7 #VIS-6] 图集页用 ResourceLoader 加载；CacheMode.Ignore 避免写入资源缓存，释放后显存可回收。
				Texture2D texture = ResourceLoader.Load<Texture2D>(path, "", ResourceLoader.CacheMode.Ignore);
				if (texture != null && GodotObject.IsInstanceValid(texture))
				{
					sheets.Add(texture);
					continue;
				}
				GD.PrintErr("[BattleMageMod] 图集页加载失败: " + path);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[BattleMageMod] 图集页加载异常 " + path + ": " + ex.Message);
			}
			sheets.Add(null!);
		}
		return sheets;
	}
}