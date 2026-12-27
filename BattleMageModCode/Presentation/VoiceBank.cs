using System;
using System.Collections.Generic;
using System.Text;
using Godot;
using FileAccess = Godot.FileAccess;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Saves;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// [R7 #VIS-15] 合规收口：voices/ 语音统一改由 .pck + res:// 加载。
/// 不再使用 System.IO，目录枚举用 Godot 的 DirAccess，音频一律用 ResourceLoader.Load&lt;AudioStream&gt;。
/// </summary>
internal static class VoiceBank
{
	internal sealed class VoicePackInfo
	{
		public string Id { get; init; } = string.Empty;

		public string DisplayName { get; set; } = string.Empty;

		public string RootDir { get; init; } = string.Empty;

		public int TotalClips { get; set; }

		public string FileSignature { get; set; } = string.Empty;

		public bool Loaded { get; set; }

		public Dictionary<string, VoiceDeck> Decks { get; } = new Dictionary<string, VoiceDeck>(StringComparer.OrdinalIgnoreCase);
	}

	internal sealed class VoiceDeck
	{
		private readonly List<int> _bag = new List<int>();

		private readonly Random _rng = new Random();

		private int _lastIdx = -1;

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

	internal const string SlotSelect = "select";

	internal const string SlotEmbark = "embark";

	internal const string SlotAttack = "attack";

	internal const string SlotHeavy = "heavy";

	internal const string SlotCast = "cast";

	internal const string SlotHurt = "hurt";

	internal const string SlotDie = "die";

	internal const string SlotGuard = "guard";

	internal const string VoicesRoot = "res://voices";

	private static readonly string[] AllSlots = new string[8] { "select", "embark", "attack", "heavy", "cast", "hurt", "die", "guard" };

	private static readonly HashSet<string> SlotNameSet = new HashSet<string>(AllSlots, StringComparer.OrdinalIgnoreCase);

	private static bool _scannedOnce;

	private static readonly List<VoicePackInfo> _packs = new List<VoicePackInfo>();

	private static readonly Dictionary<string, VoicePackInfo> _packCache = new Dictionary<string, VoicePackInfo>(StringComparer.OrdinalIgnoreCase);

	private static AudioStreamPlayer _voicePlayer;

	private static float _masterVol = 1f;

	private static float _sfxVol = 1f;

	private static bool _volSyncedFromSettings;

	private static long _lastAnyVoiceMs;

	private static long _lastHeavyVoiceMs;

	private static long _lastHurtVoiceMs;

	private static long _lastDieVoiceMs;

	private static long _lastCastVoiceMs;

	internal static void Initialize()
	{
		// [R7 #VIS-15] 合规收口：res:// 为只读虚拟文件系统，不再创建目录。
		GD.Print("[BattleMageMod] 语音库改由 res:// 加载");
	}

	/// <summary>[R7 #VIS-15] 合规收口：目录枚举改用 Godot 的 DirAccess。</summary>
	private static bool HasDirectSlotAudio(string dir)
	{
		string[] allSlots = AllSlots;
		foreach (string text in allSlots)
		{
			if (!(text == "guard"))
			{
				if (DirAccess.DirExistsAbsolute(dir + "/" + text) && EnumerateAudioFiles(dir + "/" + text).Count > 0)
				{
					return true;
				}
			}
		}
		return false;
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

	/// <summary>[R7 #VIS-15] 合规收口：签名改用 Godot 的 FileAccess.GetSha256（不再读文件元信息）。</summary>
	private static (int TotalClips, string Signature) InspectPackDirectory(string packDir)
	{
		int num = 0;
		StringBuilder stringBuilder = new StringBuilder(256);
		string labelPath = packDir + "/label.txt";
		if (FileAccess.FileExists(labelPath))
		{
			stringBuilder.Append("L:").Append(FileAccess.GetSha256(labelPath)).Append('|');
		}
		string[] allSlots = AllSlots;
		foreach (string text2 in allSlots)
		{
			string text3 = packDir + "/" + text2;
			if (!DirAccess.DirExistsAbsolute(text3))
			{
				continue;
			}
			List<string> list = EnumerateAudioFiles(text3);
			if (list.Count == 0)
			{
				continue;
			}
			stringBuilder.Append(text2).Append('=');
			foreach (string item in list)
			{
				num++;
				stringBuilder.Append(item.Substring(item.LastIndexOf('/') + 1)).Append(':');
				try
				{
					stringBuilder.Append(FileAccess.GetSha256(item));
				}
				catch
				{
					stringBuilder.Append('0');
				}
				stringBuilder.Append(',');
			}
			stringBuilder.Append(';');
		}
		return (TotalClips: num, Signature: stringBuilder.ToString());
	}

	private static string ResolvePackDisplayName(string id, string packDir)
	{
		try
		{
			string path = packDir + "/label.txt";
			if (FileAccess.FileExists(path))
			{
				using FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
				if (file != null)
				{
					string[] lines = file.GetAsText().Split('\n');
					foreach (string item in lines)
					{
						string text = item.Trim();
						if (!string.IsNullOrEmpty(text))
						{
							return (text.Length > 14) ? text.Substring(0, 14) : text;
						}
					}
				}
			}
		}
		catch
		{
		}
		switch (id.ToLowerInvariant())
		{
		case "default":
			return "默认语音";
		case "pack1":
		case "voice1":
			return "语音 1";
		case "pack2":
		case "voice2":
			return "语音 2";
		case "pack3":
		case "voice3":
			return "语音 3";
		case "pack4":
		case "voice4":
			return "语音 4";
		case "pack5":
		case "voice5":
			return "语音 5";
		case "jp":
		case "ja":
		case "japanese":
			return "日语";
		case "cn":
		case "zh":
		case "chinese":
			return "中文";
		case "kr":
		case "ko":
		case "korean":
			return "韩语";
		case "en":
		case "english":
			return "英语";
		default:
			return (id.Length > 14) ? id.Substring(0, 14) : id;
		}
	}

	internal static void RefreshPacks()
	{
		_scannedOnce = true;
		_packs.Clear();
		try
		{
			string[] directories = DirAccess.GetDirectoriesAt(VoicesRoot);
			Array.Sort(directories, StringComparer.OrdinalIgnoreCase);
			string[] array = directories;
			foreach (string text in array)
			{
				string fileName = text;
				if (!string.IsNullOrEmpty(fileName) && !fileName.StartsWith(".") && !fileName.StartsWith("_") && !SlotNameSet.Contains(fileName) && !fileName.Equals("recorder_bin", StringComparison.OrdinalIgnoreCase))
				{
					TryRegisterPack(fileName, VoicesRoot + "/" + fileName);
				}
			}
			if (HasDirectSlotAudio(VoicesRoot))
			{
				TryRegisterPack("default", VoicesRoot);
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 扫描语音包目录异常: " + ex.Message);
		}
		VoicePackInfo voicePackInfo = ResolveActivePackNoLoad();
		if (voicePackInfo != null)
		{
			EnsurePackLoaded(voicePackInfo);
		}
		SyncInitialVolumeFromSettings();
	}

	private static void TryRegisterPack(string id, string rootDir)
	{
		var (num, text) = InspectPackDirectory(rootDir);
		if (num > 0)
		{
			string displayName = ResolvePackDisplayName(id, rootDir);
			if (_packCache.TryGetValue(id, out var value) && string.Equals(value.RootDir, rootDir, StringComparison.OrdinalIgnoreCase) && value.FileSignature == text)
			{
				value.DisplayName = displayName;
				value.TotalClips = num;
				_packs.Add(value);
				return;
			}
			VoicePackInfo voicePackInfo = new VoicePackInfo
			{
				Id = id,
				DisplayName = displayName,
				RootDir = rootDir,
				TotalClips = num,
				FileSignature = text,
				Loaded = false
			};
			_packCache[id] = voicePackInfo;
			_packs.Add(voicePackInfo);
		}
	}

	private static void EnsureScanned()
	{
		if (!_scannedOnce)
		{
			RefreshPacks();
		}
	}

	private static VoicePackInfo ResolveActivePackNoLoad()
	{
		if (_packs.Count == 0)
		{
			return null;
		}
		string voicePack = Entry.Config.VoicePack;
		if (!string.IsNullOrWhiteSpace(voicePack))
		{
			for (int i = 0; i < _packs.Count; i++)
			{
				if (string.Equals(_packs[i].Id, voicePack, StringComparison.OrdinalIgnoreCase))
				{
					return _packs[i];
				}
			}
		}
		return _packs[0];
	}

	private static void EnsurePackLoaded(VoicePackInfo pack)
	{
		if (pack == null || pack.Loaded)
		{
			return;
		}
		pack.Loaded = true;
		pack.Decks.Clear();
		int num = 0;
		string[] allSlots = AllSlots;
		foreach (string text in allSlots)
		{
			List<string> list = EnumerateAudioFiles(pack.RootDir + "/" + text);
			if (list.Count == 0)
			{
				continue;
			}
			VoiceDeck voiceDeck = new VoiceDeck();
			foreach (string item in list)
			{
				AudioStream val = TryLoadAudio(item);
				if (val != null)
				{
					voiceDeck.Streams.Add(val);
					num++;
				}
			}
			if (voiceDeck.Streams.Count > 0)
			{
				pack.Decks[text] = voiceDeck;
			}
		}
		GD.Print($"[BattleMageMod] 语音包 [{pack.Id} / {pack.DisplayName}] 加载完成: {pack.Decks.Count} 个激活槽位，共 {num} 条语音");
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
			GD.PrintErr("[BattleMageMod] 加载语音失败 " + path + ": " + ex.Message);
		}
		return null;
	}

	internal static IReadOnlyList<VoicePackInfo> GetAvailablePacks(bool refresh = false)
	{
		if (refresh || !_scannedOnce)
		{
			RefreshPacks();
		}
		return _packs;
	}

	internal static int GetActivePackIndex()
	{
		EnsureScanned();
		if (_packs.Count == 0)
		{
			return -1;
		}
		string voicePack = Entry.Config.VoicePack;
		if (!string.IsNullOrWhiteSpace(voicePack))
		{
			for (int i = 0; i < _packs.Count; i++)
			{
				if (string.Equals(_packs[i].Id, voicePack, StringComparison.OrdinalIgnoreCase))
				{
					return i;
				}
			}
		}
		return 0;
	}

	internal static VoicePackInfo GetActivePack()
	{
		EnsureScanned();
		VoicePackInfo voicePackInfo = ResolveActivePackNoLoad();
		if (voicePackInfo != null)
		{
			EnsurePackLoaded(voicePackInfo);
		}
		return voicePackInfo;
	}

	internal static (VoicePackInfo ActivePack, int ActiveIndex, int TotalCount, bool Switched) CyclePackAndPreview()
	{
		RefreshPacks();
		if (_packs.Count == 0)
		{
			return (ActivePack: null, ActiveIndex: -1, TotalCount: 0, Switched: false);
		}
		int num = GetActivePackIndex();
		if (num < 0)
		{
			num = 0;
		}
		bool item = false;
		int num2 = num;
		if (_packs.Count > 1)
		{
			num2 = (num + 1) % _packs.Count;
			item = num2 != num;
		}
		VoicePackInfo voicePackInfo = _packs[num2];
		if (!string.Equals(Entry.Config.VoicePack, voicePackInfo.Id, StringComparison.OrdinalIgnoreCase))
		{
			Entry.Config.VoicePack = voicePackInfo.Id;
			// [R7 #VIS-10] 合规收口：写入统一走 ModStorage。
			Entry.Config.Save();
		}
		EnsurePackLoaded(voicePackInfo);
		string text = null;
		string[] array = new string[7] { "select", "embark", "attack", "heavy", "cast", "hurt", "die" };
		foreach (string text2 in array)
		{
			if (voicePackInfo.Decks.TryGetValue(text2, out var value) && value.Streams.Count > 0)
			{
				text = text2;
				break;
			}
		}
		if (text != null)
		{
			TryPlay(text, 1f, highPriority: true, null, ignoreCooldown: true);
		}
		GD.Print($"[BattleMageMod] 当前语音包: {voicePackInfo.DisplayName} ({voicePackInfo.Id}, {num2 + 1}/{_packs.Count}, 共 {voicePackInfo.TotalClips} 条)");
		return (ActivePack: voicePackInfo, ActiveIndex: num2, TotalCount: _packs.Count, Switched: item);
	}

	internal static bool HasSlot(string slot)
	{
		if (!Entry.Config.VoiceEnabled)
		{
			return false;
		}
		VoicePackInfo activePack = GetActivePack();
		if (activePack != null && activePack.Decks.TryGetValue(slot, out var value))
		{
			return value.Streams.Count > 0;
		}
		return false;
	}

	internal static void UpdateMasterVolume(float volume)
	{
		_masterVol = NormalizeVol(volume);
		_volSyncedFromSettings = true;
		ApplyVolumeToPlayer();
	}

	internal static void UpdateSfxVolume(float volume)
	{
		_sfxVol = NormalizeVol(volume);
		_volSyncedFromSettings = true;
		ApplyVolumeToPlayer();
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
		if (_volSyncedFromSettings)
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
				_volSyncedFromSettings = true;
			}
		}
		catch
		{
		}
	}

	private static void ApplyVolumeToPlayer()
	{
		float volumeLinear = Mathf.Clamp(_masterVol * _sfxVol * Entry.Config.VoiceVolume, 0f, 2.5f);
		if (_voicePlayer != null && GodotObject.IsInstanceValid(_voicePlayer))
		{
			_voicePlayer.VolumeLinear = volumeLinear;
		}
	}

	private static AudioStreamPlayer EnsurePlayer()
	{
		if (_voicePlayer != null && GodotObject.IsInstanceValid(_voicePlayer) && ((Node)_voicePlayer).IsInsideTree())
		{
			return _voicePlayer;
		}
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
		_voicePlayer = new AudioStreamPlayer
		{
			Name = "BattleMageVoicePlayer",
			MaxPolyphony = 2
		};
		val.AddChild(_voicePlayer, false, Node.InternalMode.Disabled);
		SyncInitialVolumeFromSettings();
		ApplyVolumeToPlayer();
		return _voicePlayer;
	}

	internal static bool TryPlay(string slot, float eventVolume = 1f, bool highPriority = false, string fallbackSlot = null, bool ignoreCooldown = false)
	{
		if (!Entry.Config.VoiceEnabled)
		{
			return false;
		}
		VoicePackInfo activePack = GetActivePack();
		if (activePack == null)
		{
			return false;
		}
		string text = slot;
		if (!activePack.Decks.TryGetValue(text, out var value) || value.Streams.Count == 0)
		{
			if (string.IsNullOrEmpty(fallbackSlot) || !activePack.Decks.TryGetValue(fallbackSlot, out var value2) || value2.Streams.Count <= 0)
			{
				return false;
			}
			text = fallbackSlot;
			value = value2;
		}
		long tickCount = System.Environment.TickCount64;
		if (!ignoreCooldown)
		{
			int voiceCooldownMs = Entry.Config.VoiceCooldownMs;
			if (text == "attack" && tickCount - _lastHeavyVoiceMs < 420)
			{
				return true;
			}
			if (text == "hurt" && tickCount - _lastHurtVoiceMs < 520)
			{
				return true;
			}
			if (text == "die" && tickCount - _lastDieVoiceMs < 1500)
			{
				return true;
			}
			if (text == "cast" && tickCount - _lastCastVoiceMs < 350)
			{
				return true;
			}
			if (!highPriority && tickCount - _lastAnyVoiceMs < voiceCooldownMs)
			{
				return true;
			}
		}
		AudioStream val = value.Next();
		if (val == null)
		{
			return false;
		}
		AudioStreamPlayer val2 = EnsurePlayer();
		if (val2 == null)
		{
			return false;
		}
		if (val2.Playing)
		{
			val2.Stop();
		}
		SyncInitialVolumeFromSettings();
		float volumeLinear = Mathf.Clamp(_masterVol * _sfxVol * Entry.Config.VoiceVolume * Mathf.Clamp(eventVolume, 0.1f, 1.5f), 0f, 2.5f);
		val2.VolumeLinear = volumeLinear;
		val2.Stream = val;
		val2.Play(0f);
		_lastAnyVoiceMs = tickCount;
		switch (text)
		{
		case "heavy":
			_lastHeavyVoiceMs = tickCount;
			break;
		case "hurt":
			_lastHurtVoiceMs = tickCount;
			break;
		case "die":
			_lastDieVoiceMs = tickCount;
			break;
		case "cast":
			_lastCastVoiceMs = tickCount;
			break;
		}
		return true;
	}
}