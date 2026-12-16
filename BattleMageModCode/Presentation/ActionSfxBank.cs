using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Saves;

namespace BattleMageMod.BattleMageModCode.Presentation;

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
					int num3 = (bag3[0] = index);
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

	internal const string SubSpinSlashVfx = "27_mp_spin_slash_vfx";

	internal const string SubChaserImpact = "29_mp_chaser_shot_impact";

	internal const string SubNovaDetonate = "31_mp_chaser_nova_vfx";

	internal static readonly string[] RecommendedFolders = new string[24]
	{
		"_attack", "_heavy", "_cast", "10_attack_a_thrust", "11_attack_b_sweep", "12_attack_palm_burst", "14_attack_arc_cleave", "13_cast_chaser_summon", "15_cast_chaser_burst", "17_jump_attack_dive",
		"18_jump_attack_slam", "21_crouch_attack_c", "27_mp_spin_slash", "28_mp_thunder_spear", "29_mp_chaser_shot", "29_mp_chaser_shot_impact", "30_skill_upper_arc", "31_mp_chaser_nova", "31_mp_chaser_nova_vfx", "41_hurt_hit",
		"50_dash_forward", "53_vault_forward", "52_backstep_retreat", "54_vault_backward"
	};

	private const int PoolSize = 6;

	private static string _sfxRoot;

	private static bool _scannedOnce;

	private static readonly Dictionary<string, SfxDeck> _decks = new Dictionary<string, SfxDeck>(StringComparer.OrdinalIgnoreCase);

	private static readonly AudioStreamPlayer[] _pool = new AudioStreamPlayer[6];

	private static int _poolCursor;

	private static float _masterVol = 1f;

	private static float _sfxVol = 1f;

	private static bool _volSynced;

	private static long _lastPlayMs;

	private static string _lastPlayKey = string.Empty;

	internal static void Initialize(string modDir)
	{
		_sfxRoot = Path.Combine(modDir, "sfx");
		try
		{
			Directory.CreateDirectory(_sfxRoot);
			string[] recommendedFolders = RecommendedFolders;
			foreach (string path in recommendedFolders)
			{
				Directory.CreateDirectory(Path.Combine(_sfxRoot, path));
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 初始化 sfx/ 目录失败: " + ex.Message);
		}
	}

	internal static void Refresh()
	{
		_scannedOnce = true;
		if (string.IsNullOrEmpty(_sfxRoot) || !Directory.Exists(_sfxRoot))
		{
			return;
		}
		try
		{
			string[] directories = Directory.GetDirectories(_sfxRoot);
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			int num = 0;
			int num2 = 0;
			string[] array = directories;
			foreach (string text in array)
			{
				string fileName = Path.GetFileName(text);
				if (string.IsNullOrEmpty(fileName) || fileName.StartsWith("."))
				{
					continue;
				}
				hashSet.Add(fileName);
				List<string> list = EnumerateAudioFiles(text);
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

	private static List<string> EnumerateAudioFiles(string dir)
	{
		List<string> list = new List<string>();
		if (!Directory.Exists(dir))
		{
			return list;
		}
		list.AddRange(Directory.GetFiles(dir, "*.wav"));
		list.AddRange(Directory.GetFiles(dir, "*.ogg"));
		list.AddRange(Directory.GetFiles(dir, "*.mp3"));
		list.Sort(StringComparer.OrdinalIgnoreCase);
		return list;
	}

	private static string BuildSignature(List<string> files)
	{
		StringBuilder stringBuilder = new StringBuilder(128);
		foreach (string file in files)
		{
			FileInfo fileInfo = new FileInfo(file);
			stringBuilder.Append(fileInfo.Name).Append(':').Append(fileInfo.Length)
				.Append(':')
				.Append(fileInfo.LastWriteTimeUtc.Ticks)
				.Append(',');
		}
		return stringBuilder.ToString();
	}

	private static AudioStream TryLoadAudio(string path)
	{
		try
		{
			switch (Path.GetExtension(path).ToLowerInvariant())
			{
			case ".wav":
				return AudioStreamWav.LoadFromFile(path, null);
			case ".ogg":
				return AudioStreamOggVorbis.LoadFromFile(path);
			case ".mp3":
				return AudioStreamMP3.LoadFromFile(path);
			}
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
		return TryPlayKeyInternal(key, volumeScale);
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
