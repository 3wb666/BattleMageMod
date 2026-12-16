using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class SpriteBank
{
	private sealed class ActionSpec
	{
		public string Name { get; }

		public double BaseFps { get; }

		public bool Loop { get; }

		public bool IsIdle { get; }

		public bool IsDie { get; }

		public bool IsBigSkill { get; }

		public bool TrimLastFrame { get; }

		public bool Optional { get; }

		public ActionSpec(string name, double baseFps, bool loop, bool isIdle = false, bool isDie = false, bool isBigSkill = false, bool trimLastFrame = false, bool optional = false)
		{
			Name = name;
			BaseFps = baseFps;
			Loop = loop;
			IsIdle = isIdle;
			IsDie = isDie;
			IsBigSkill = isBigSkill;
			TrimLastFrame = trimLastFrame;
			Optional = optional;
		}
	}

	internal const string AnimIdle = "00_idle_loop";

	internal const string AnimAttackA = "10_attack_a_thrust";

	internal const string AnimAttackB = "11_attack_b_sweep";

	internal const string AnimAttackPalm = "12_attack_palm_burst";

	internal const string AnimCastChaser = "13_cast_chaser_summon";

	internal const string AnimAttackArcCleave = "14_attack_arc_cleave";

	internal const string AnimCastBurst = "15_cast_chaser_burst";

	internal const string AnimJumpDive = "17_jump_attack_dive";

	internal const string AnimJumpSlam = "18_jump_attack_slam";

	internal const string AnimCrouchBlast = "21_crouch_attack_c";

	internal const string AnimSpinSlash = "27_mp_spin_slash";

	internal const string AnimSpinSlashVfx = "27_mp_spin_slash_vfx";

	internal const string AnimThunderSpear = "28_mp_thunder_spear";

	internal const string AnimChaserShot = "29_mp_chaser_shot";

	internal const string AnimChaserShotVfx = "29_mp_chaser_shot_vfx";

	internal const string AnimUpperArc = "30_skill_upper_arc";

	internal const string AnimChaserNova = "31_mp_chaser_nova";

	internal const string AnimChaserNovaVfx = "31_mp_chaser_nova_vfx";

	internal const string AnimGuardStand = "40_guard_stand";

	internal const string AnimHurtHit = "41_hurt_hit";

	internal const string AnimDashForward = "50_dash_forward";

	internal const string AnimJumpForward = "51_jump_forward";

	internal const string AnimBackstep = "52_backstep_retreat";

	internal const string AnimVaultForward = "53_vault_forward";

	internal const string AnimVaultBackward = "54_vault_backward";

	internal const string AnimDie = "die";

	internal static readonly Vector2 AnchorOffset = new Vector2(-460f, -600f);

	internal static readonly Vector2 MeteorPivotOffset = new Vector2(-258f, -110f);

	private static readonly ActionSpec[] Specs = new ActionSpec[26]
	{
		new ActionSpec("00_idle_loop", 10.5, loop: true, isIdle: true, isDie: false, isBigSkill: false, trimLastFrame: true),
		new ActionSpec("10_attack_a_thrust", 16.0, loop: false),
		new ActionSpec("11_attack_b_sweep", 16.0, loop: false),
		new ActionSpec("12_attack_palm_burst", 16.0, loop: false),
		new ActionSpec("13_cast_chaser_summon", 16.0, loop: false),
		new ActionSpec("14_attack_arc_cleave", 16.0, loop: false),
		new ActionSpec("15_cast_chaser_burst", 16.5, loop: false, isIdle: false, isDie: false, isBigSkill: false, trimLastFrame: false, optional: true),
		new ActionSpec("17_jump_attack_dive", 10.2, loop: false, isIdle: false, isDie: false, isBigSkill: true),
		new ActionSpec("18_jump_attack_slam", 10.2, loop: false, isIdle: false, isDie: false, isBigSkill: true),
		new ActionSpec("21_crouch_attack_c", 10.2, loop: false, isIdle: false, isDie: false, isBigSkill: true),
		new ActionSpec("27_mp_spin_slash", 15.7, loop: false, isIdle: false, isDie: false, isBigSkill: true),
		new ActionSpec("27_mp_spin_slash_vfx", 15.7, loop: false, isIdle: false, isDie: false, isBigSkill: true, trimLastFrame: false, optional: true),
		new ActionSpec("28_mp_thunder_spear", 15.7, loop: false, isIdle: false, isDie: false, isBigSkill: true),
		new ActionSpec("29_mp_chaser_shot", 17.5, loop: false, isIdle: false, isDie: false, isBigSkill: false, trimLastFrame: false, optional: true),
		new ActionSpec("29_mp_chaser_shot_vfx", 22.0, loop: true, isIdle: false, isDie: false, isBigSkill: false, trimLastFrame: false, optional: true),
		new ActionSpec("30_skill_upper_arc", 15.7, loop: false),
		new ActionSpec("31_mp_chaser_nova", 16.5, loop: false, isIdle: false, isDie: false, isBigSkill: true, trimLastFrame: false, optional: true),
		new ActionSpec("31_mp_chaser_nova_vfx", 16.5, loop: false, isIdle: false, isDie: false, isBigSkill: true, trimLastFrame: false, optional: true),
		new ActionSpec("40_guard_stand", 16.0, loop: false),
		new ActionSpec("41_hurt_hit", 14.5, loop: false, isIdle: false, isDie: false, isBigSkill: false, trimLastFrame: false, optional: true),
		new ActionSpec("50_dash_forward", 20.0, loop: true, isIdle: false, isDie: false, isBigSkill: false, trimLastFrame: false, optional: true),
		new ActionSpec("51_jump_forward", 36.0, loop: false, isIdle: false, isDie: false, isBigSkill: false, trimLastFrame: false, optional: true),
		new ActionSpec("52_backstep_retreat", 28.0, loop: false, isIdle: false, isDie: false, isBigSkill: false, trimLastFrame: false, optional: true),
		new ActionSpec("53_vault_forward", 44.0, loop: false, isIdle: false, isDie: false, isBigSkill: false, trimLastFrame: false, optional: true),
		new ActionSpec("54_vault_backward", 35.0, loop: false, isIdle: false, isDie: false, isBigSkill: false, trimLastFrame: false, optional: true),
		new ActionSpec("die", 15.5, loop: false, isIdle: false, isDie: true)
	};

	private static string _framesRoot;

	private static ModConfig _config;

	private static Task<Dictionary<string, List<Image>>> _preloadTask;

	private static SpriteFrames _cachedFrames;

	internal static void StartPreload(string modDir, ModConfig config)
	{
		_framesRoot = Path.Combine(modDir, "frames");
		_config = config;
		if (!Directory.Exists(_framesRoot))
		{
			GD.PrintErr("[BattleMageMod] 找不到素材目录: " + _framesRoot);
			return;
		}
		_preloadTask = Task.Run(() => DecodeAllImages(_framesRoot));
	}

	private static Dictionary<string, List<Image>> DecodeAllImages(string framesRoot)
	{
		Dictionary<string, List<Image>> dictionary = new Dictionary<string, List<Image>>(StringComparer.Ordinal);
		int num = 0;
		ActionSpec[] specs = Specs;
		foreach (ActionSpec actionSpec in specs)
		{
			string text = Path.Combine(framesRoot, actionSpec.Name);
			if (!Directory.Exists(text))
			{
				if (!actionSpec.Optional)
				{
					GD.PrintErr("[BattleMageMod] 缺少动作目录: " + text);
				}
				continue;
			}
			string[] files = Directory.GetFiles(text, "*.png");
			Array.Sort(files, StringComparer.OrdinalIgnoreCase);
			int num2 = files.Length;
			if (actionSpec.TrimLastFrame && num2 > 1)
			{
				num2--;
			}
			List<Image> list = new List<Image>(num2);
			for (int j = 0; j < num2; j++)
			{
				try
				{
					Image val = Image.LoadFromFile(files[j]);
					if (val != null && !val.IsEmpty())
					{
						list.Add(val);
						num++;
					}
				}
				catch (Exception ex)
				{
					GD.PrintErr("[BattleMageMod] 加载帧失败 " + files[j] + ": " + ex.Message);
				}
			}
			if (list.Count > 0)
			{
				dictionary[actionSpec.Name] = list;
			}
		}
		GD.Print($"[BattleMageMod] 后台预解码完成: {dictionary.Count} 组动作, 共 {num} 帧");
		return dictionary;
	}

	internal static SpriteFrames GetOrBuildSpriteFrames()
	{
		if (_cachedFrames != null && GodotObject.IsInstanceValid(_cachedFrames))
		{
			return _cachedFrames;
		}
		Dictionary<string, List<Image>> dictionary = null;
		try
		{
			if (_preloadTask != null)
			{
				dictionary = _preloadTask.GetAwaiter().GetResult();
				_preloadTask = null;
			}
			else if (!string.IsNullOrEmpty(_framesRoot) && Directory.Exists(_framesRoot))
			{
				dictionary = DecodeAllImages(_framesRoot);
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 构建 SpriteFrames 前等待预解码异常: " + ex);
			return null;
		}
		if (dictionary == null || dictionary.Count == 0)
		{
			GD.PrintErr("[BattleMageMod] 未加载到任何动作帧，放弃替换视觉。");
			return null;
		}
		SpriteFrames val = new SpriteFrames();
		if (val.HasAnimation("default"))
		{
			val.RemoveAnimation("default");
		}
		ModConfig modConfig = _config ?? new ModConfig();
		int num = 0;
		ActionSpec[] specs = Specs;
		foreach (ActionSpec actionSpec in specs)
		{
			if (!dictionary.TryGetValue(actionSpec.Name, out var value) || value.Count == 0)
			{
				continue;
			}
			StringName val2 = new StringName(actionSpec.Name);
			val.AddAnimation(val2);
			val.SetAnimationLoop(val2, actionSpec.Loop);
			double num2;
			if (actionSpec.IsIdle)
			{
				num2 = modConfig.IdleFps;
			}
			else
			{
				num2 = (actionSpec.IsDie ? modConfig.DieFps : (actionSpec.BaseFps * (actionSpec.IsBigSkill ? modConfig.BigSkillFpsMultiplier : modConfig.ActionFpsMultiplier)));
			}
			val.SetAnimationSpeed(val2, num2);
			foreach (Image item in value)
			{
				ImageTexture val3 = ImageTexture.CreateFromImage(item);
				val.AddFrame(val2, val3, 1f, -1);
			}
			num++;
		}
		dictionary.Clear();
		if (num == 0)
		{
			return null;
		}
		_cachedFrames = val;
		GD.Print($"[BattleMageMod] SpriteFrames 纹理构建完成: {num} 组动作已就绪");
		return _cachedFrames;
	}

	static SpriteBank()
	{
	}
}
