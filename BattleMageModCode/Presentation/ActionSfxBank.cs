using System;
using System.Collections.Generic;
using System.Text;
using Godot;
using FileAccess = Godot.FileAccess;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Saves;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// [R7 #VIS-15] 合规收口：sfx/ 音效统一改由 .pck + res:// 加载。
/// 不再使用 System.IO，目录枚举用 Godot 的 DirAccess，音频一律用 ResourceLoader.Load&lt;AudioStream&gt;。
/// </summary>
internal static class ActionSfxBank
{
	private sealed class SfxDeck
	{
		private readonly List<int> _bag = new List<int>();

		private readonly Random _rng = new Random();

		private int _lastIdx = -1;

		public string Signature { get; set; } = string.Empty;

		public List<AudioStream> Streams { get; } = new List<AudioStream>();

		public AudioStream Next()
		{
			if (Streams.Count == 0)
			{
				return null;
			}
			if (Streams.Count == 1)
			{
				return Streams[0];
			}
			if (_bag.Count == 0)
			{
				for (int i = 0; i < Streams.Count; i++)
				{
					_bag.Add(i);
				}
				for (int num = _bag.Count - 1; num > 0; num--)
				{
					int num2 = _rng.Next(num + 1);
					List<int> bag = _bag;
					int index = num;
					List<int> bag2 = _bag;
					int index2 = num2;
					int num3 = _bag[num2];
					int num4 = _bag[num];
					int num5 = (bag[index] = num3);
					num5 = (bag2[index2] = num4);
				}
				if (_bag.Count > 1 && _bag[0] == _lastIdx)
				{
					int num8 = _rng.Next(1, _bag.Count);
					List<int> bag3 = _bag;
					List<int> bag2 = _bag;
					int index2 = num8;
					int index = _bag[num8];
					int num4 = _bag[0];
					int num3 = (bag3[index] = index);
					num3 = (bag2[index2] = num4);
				}
			}
			int num11 = _bag[0];
			_bag.RemoveAt(0);
			_lastIdx = num11;
			return Streams[num11];
		}
	}

	internal const string FallbackAttack = "_attack";

	internal const string FallbackHeavy = "_heavy";

	internal const string FallbackCast = "_cast";

	internal const string SfxRoot = "res://sfx";

	// [R7 #VIS-3] 动作名改 19A_xxx：图集动作名与 sfx/ 目录槽位的对应关系。
	// sfx/ 目录仍沿用旧槽位命名，此表负责把新动作名映射回音效槽位。
	private static readonly Dictionary<string, string> AnimSfxSlots = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["19A_026"] = "14_attack_arc_cleave",
		["19A_200"] = "10_attack_a_thrust",
		["19A_210"] = "11_attack_b_sweep",
		["19A_220"] = "13_cast_chaser_summon",
		["19A_320"] = "17_jump_attack_dive",
		["19A_330"] = "29_mp_chaser_shot",
		["19A_340"] = "30_skill_upper_arc",
		["19A_500"] = "15_cast_chaser_burst",
		["19A_501"] = "15_cast_chaser_burst",
		["19A_520"] = "27_mp_spin_slash",
		["19A_530"] = "21_crouch_attack_c",
		["19A_530_1"] = "12_attack_palm_burst",
		["19A_540"] = "28_mp_thunder_spear",
		["19A_550"] = "31_mp_chaser_nova",
		["19A_570"] = "14_attack_arc_cleave"
	};

	private const int PoolSize = 6;

	private static bool _scannedOnce;

	private static readonly Dictionary<string, SfxDeck> _decks = new Dictionary<string, SfxDeck>(StringComparer.OrdinalIgnoreCase);

	private static readonly AudioStreamPlayer[] _pool = new AudioStreamPlayer[6];

	private static int _poolCursor;

	private static float _masterVol = 1f;

	private static float _sfxVol = 1f;

	private static bool _volSynced;

	private static long _lastPlayMs;

	private static string _lastPlayKey = string.Empty;

	internal static void Initialize()
	{
		// [R7 #VIS-15] 合规收口：res:// 为只读虚拟文件系统，不再创建目录。
		GD.Print("[BattleMageMod] 技能音效库改由 res:// 加载");
	}

	/// <summary>[R7 #VIS-3] 动作名改 19A_xxx：把图集动作名映射回 sfx/ 槽位名。</summary>
	internal static string SfxSlotForAnim(string animName)
	{
		if (string.IsNullOrEmpty(animName))
		{
			return string.Empty;
		}
		return AnimSfxSlots.TryGetValue(animName, out string slot) ? slot : string.Empty;
	}

	internal static void Refresh()
	{
		_scannedOnce = true;
		try
		{
			string[] directories = DirAccess.GetDirectoriesAt(SfxRoot);
			Array.Sort(directories, StringComparer.OrdinalIgnoreCase);
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			int num = 0;
			int num2 = 0;
			string[] array = directories;
			foreach (string text in array)
			{
				string fileName = text;
				if (string.IsNullOrEmpty(fileName) || fileName.StartsWith("."))
				{
					continue;
				}
				hashSet.Add(fileName);
				List<string> list = EnumerateAudioFiles(SfxRoot + "/" + fileName);
				if (list.Count == 0)
				{
					_decks.Remove(fileName);
					continue;
				}
				string text2 = BuildSignature(list);
				if (_decks.TryGetValue(fileName, out var value) && value.Signature == text2)
				{
					num++;
					num2 += value.Streams.Count;
					continue;
				}
				SfxDeck sfxDeck = new SfxDeck
				{
					Signature = text2
				};
				foreach (string item in list)
				{
					AudioStream val = TryLoadAudio(item);
					if (val != null)
					{
						sfxDeck.Streams.Add(val);
					}
				}
				if (sfxDeck.Streams.Count > 0)
				{
					_decks[fileName] = sfxDeck;
					num++;
					num2 += sfxDeck.Streams.Count;
				}
				else
				{
					_decks.Remove(fileName);
				}
			}
			List<string> list2 = new List<string>();
			foreach (string key in _decks.Keys)
			{
				if (!hashSet.Contains(key))
				{
					list2.Add(key);
				}
			}
			foreach (string item2 in list2)
			{
				_decks.Remove(item2);
			}
			if (num2 > 0)
			{
				GD.Print($"[BattleMageMod] 攻击/技能音效库已就绪: {num} 个激活槽位，共 {num2} 条音效");
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 扫描 sfx/ 目录异常: " + ex.Message);
		}
		SyncInitialVolumeFromSettings();
	}

	private static void EnsureScanned()
	{
		if (!_scannedOnce)
		{
			Refresh();
		}
	}

	/// <summary>[R7 #VIS-15] 合规收口：目录枚举改用 Godot 的 DirAccess。</summary>
	private static List<string> EnumerateAudioFiles(string dir)
	{
		List<string> list = new List<string>();
		string[] files;
		try
		{
			files = DirAccess.GetFilesAt(dir);
		}
		catch
		{
			return list;
		}
		foreach (string file in files)
		{
			string lower = file.ToLowerInvariant();
			if (lower.EndsWith(".wav") || lower.EndsWith(".ogg") || lower.EndsWith(".mp3"))
			{
				list.Add(dir + "/" + file);
			}
		}
		list.Sort(StringComparer.OrdinalIgnoreCase);
		return list;
	}

	/// <summary>[R7 #VIS-15] 合规收口：变更签名改用 Godot 的 FileAccess.GetSha256（不再读文件元信息）。</summary>
	private static string BuildSignature(List<string> files)
	{
		StringBuilder stringBuilder = new StringBuilder(128);
		foreach (string file in files)
		{
			string name = file.Substring(file.LastIndexOf('/') + 1);
			stringBuilder.Append(name).Append(':');
			try
			{
				stringBuilder.Append(FileAccess.GetSha256(file));
			}
			catch
			{
				stringBuilder.Append('0');
			}
			stringBuilder.Append(',');
		}
		return stringBuilder.ToString();
	}

	/// <summary>[R7 #VIS-15] 合规收口：音频统一用 ResourceLoader 加载。</summary>
	private static AudioStream TryLoadAudio(string path)
	{
		try
		{
			if (!ResourceLoader.Exists(path))
			{
				return null;
			}
			AudioStream stream = ResourceLoader.Load<AudioStream>(path);
			return stream != null && GodotObject.IsInstanceValid(stream) ? stream : null;
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 加载技能音效失败 " + path + ": " + ex.Message);
		}
		return null;
	}

	internal static void UpdateMasterVolume(float volume)
	{
		_masterVol = NormalizeVol(volume);
		_volSynced = true;
		ApplyVolumeToPool();
	}

	internal static void UpdateSfxVolume(float volume)
	{
		_sfxVol = NormalizeVol(volume);
		_volSynced = true;
		ApplyVolumeToPool();
	}

	private static float NormalizeVol(float v)
	{
		if (v > 1.5f)
		{
			v /= 100f;
		}
		return Mathf.Clamp(v, 0f, 1.5f);
	}

	private static void SyncInitialVolumeFromSettings()
	{
		if (_volSynced)
		{
			return;
		}
		try
		{
			SettingsSave settingsSave = SaveManager.Instance?.SettingsSave;
			if (settingsSave != null)
			{
				_masterVol = NormalizeVol(settingsSave.VolumeMaster);
				_sfxVol = NormalizeVol(settingsSave.VolumeSfx);
				_volSynced = true;
			}
		}
		catch
		{
		}
	}

	private static void ApplyVolumeToPool()
	{
		float volumeLinear = Mathf.Clamp(_masterVol * _sfxVol * Entry.Config.ActionSfxVolume, 0f, 2.5f);
		for (int i = 0; i < 6; i++)
		{
			if (_pool[i] != null && GodotObject.IsInstanceValid(_pool[i]))
			{
				_pool[i].VolumeLinear = volumeLinear;
			}
		}
	}

	private static AudioStreamPlayer AcquirePlayer()
	{
		Node val = NAudioManager.Instance;
		if (val == null || !GodotObject.IsInstanceValid(val))
		{
			MainLoop mainLoop = Engine.GetMainLoop();
			MainLoop obj = ((mainLoop is SceneTree) ? mainLoop : null);
			val = ((obj != null) ? ((SceneTree)obj).Root : null);
		}
		if (val == null || !GodotObject.IsInstanceValid(val))
		{
			return null;
		}
		for (int i = 0; i < 6; i++)
		{
			int num = (_poolCursor + i) % 6;
			AudioStreamPlayer val2 = EnsureSlotPlayer(num, val);
			if (val2 != null && !val2.Playing)
			{
				_poolCursor = (num + 1) % 6;
				return val2;
			}
		}
		int num2 = _poolCursor % 6;
		_poolCursor = (num2 + 1) % 6;
		return EnsureSlotPlayer(num2, val);
	}

	private static AudioStreamPlayer EnsureSlotPlayer(int idx, Node parent)
	{
		AudioStreamPlayer val = _pool[idx];
		if (val != null && GodotObject.IsInstanceValid(val) && ((Node)val).IsInsideTree())
		{
			return val;
		}
		AudioStreamPlayer val2 = new AudioStreamPlayer
		{
			Name = $"BattleMageActionSfx_{idx}",
			MaxPolyphony = 2
		};
		parent.AddChild(val2, false, Node.InternalMode.Disabled);
		_pool[idx] = val2;
		return val2;
	}

	internal static bool TryPlayForAnim(string animName, bool isHeavy = false, bool isCast = false, float volumeScale = 1f)
	{
		if (!Entry.Config.ActionSfxEnabled || string.IsNullOrEmpty(animName))
		{
			return false;
		}
		EnsureScanned();
		// [R7 #VIS-3] 动作名改 19A_xxx：先按新动作名找音效槽位，再回落到原名。
		string slot = SfxSlotForAnim(animName);
		if (!string.IsNullOrEmpty(slot) && TryPlayKeyInternal(slot, volumeScale))
		{
			return true;
		}
		if (TryPlayKeyInternal(animName, volumeScale))
		{
			return true;
		}
		if (isCast)
		{
			return TryPlayKeyInternal("_cast", volumeScale);
		}
		if (isHeavy)
		{
			if (!TryPlayKeyInternal("_heavy", volumeScale))
			{
				return TryPlayKeyInternal("_attack", volumeScale);
			}
			return true;
		}
		return TryPlayKeyInternal("_attack", volumeScale);
	}

	internal static bool TryPlayExactOnly(string key, float volumeScale = 1f)
	{
		if (!Entry.Config.ActionSfxEnabled || string.IsNullOrEmpty(key))
		{
			return false;
		}
		EnsureScanned();
		if (TryPlayKeyInternal(key, volumeScale))
		{
			return true;
		}
		// [R7 #VIS-3] 动作名改 19A_xxx：新动作名同样映射回音效槽位。
		string slot = SfxSlotForAnim(key);
		if (!string.IsNullOrEmpty(slot) && !string.Equals(slot, key, StringComparison.OrdinalIgnoreCase))
		{
			return TryPlayKeyInternal(slot, volumeScale);
		}
		return false;
	}

	private static bool TryPlayKeyInternal(string key, float volumeScale)
	{
		if (!_decks.TryGetValue(key, out var value) || value.Streams.Count == 0)
		{
			return false;
		}
		long tickCount = System.Environment.TickCount64;
		if (string.Equals(_lastPlayKey, key, StringComparison.OrdinalIgnoreCase) && tickCount - _lastPlayMs < 55)
		{
			return true;
		}
		AudioStream val = value.Next();
		if (val == null)
		{
			return false;
		}
		AudioStreamPlayer val2 = AcquirePlayer();
		if (val2 == null)
		{
			return false;
		}
		SyncInitialVolumeFromSettings();
		float volumeLinear = Mathf.Clamp(_masterVol * _sfxVol * Entry.Config.ActionSfxVolume * Mathf.Clamp(volumeScale, 0.1f, 1.5f), 0f, 2.5f);
		val2.VolumeLinear = volumeLinear;
		val2.Stream = val;
		val2.Play(0f);
		_lastPlayKey = key;
		_lastPlayMs = tickCount;
		return true;
	}
}