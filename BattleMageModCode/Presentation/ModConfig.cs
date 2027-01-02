using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using FileAccess = Godot.FileAccess;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// [R7 #VIS-8] 皮肤切换：模组配置。
/// - 显示缩放由 1.15 改为 1.0（图集已按参考图等比缩放，严格 1:1 对齐）
/// - 新增 skin 配色项（color01 / color02 / color06）
/// - 动作帧率改由 atlas_meta.json 的 target_fps 权威提供，旧的 fps 微调项随之移除
/// </summary>
public sealed class ModConfig
{
	// [R7 #VIS-8] 皮肤切换：图集已等比缩放，显示比例严格 1:1。
	[JsonPropertyName("scale")]
	public float Scale { get; set; } = 1.0f;

	[JsonPropertyName("offset_x")]
	public float OffsetX { get; set; }

	[JsonPropertyName("offset_y")]
	public float OffsetY { get; set; }

	[JsonPropertyName("randomize_action_variants")]
	public bool RandomizeActionVariants { get; set; } = true;

	[JsonPropertyName("enable_guard_block_anim")]
	public bool EnableGuardBlockAnim { get; set; } = true;

	[JsonPropertyName("guard_block_play_voice")]
	public bool GuardBlockPlayVoice { get; set; }

	[JsonPropertyName("enable_jump_attack")]
	public bool EnableJumpAttack { get; set; } = true;

	[JsonPropertyName("jump_attack_approach_sec")]
	public float JumpAttackApproachSec { get; set; } = 0.18f;

	[JsonPropertyName("jump_attack_retreat_sec")]
	public float JumpAttackRetreatSec { get; set; } = 0.36f;

	[JsonPropertyName("vault_transition_sec")]
	public float VaultTransitionSec { get; set; } = 0.29f;

	[JsonPropertyName("vault_retreat_sec")]
	public float VaultRetreatSec { get; set; } = 0.41f;

	[JsonPropertyName("jump_attack_gap_offset")]
	public float JumpAttackGapOffset { get; set; }

	// [R7 #VIS-3] 动作名改 19A_xxx：跳跃攻击动作改为图集中真实存在的流星系动作。
	[JsonPropertyName("jump_attack_anims")]
	public List<string> JumpAttackAnims { get; set; } = new List<string> { SpriteBank.AnimMeteorAssault, SpriteBank.AnimMeteorStrike };

	// [R7 #VIS-3] 动作名改 19A_xxx：卡牌专属动作绑定表，与图集动作一一对齐。
	[JsonPropertyName("card_anim_overrides")]
	public Dictionary<string, string> CardAnimOverrides { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		// 强袭流星打
		["MeteorAssault"] = SpriteBank.AnimMeteorAssault,
		// 炫纹簇
		["ChaserCluster"] = SpriteBank.AnimChaser,
		// 天击 / 苍天击
		["SkyAssault"] = SpriteBank.AnimSky,
		["AzureSkyAssault"] = SpriteBank.AnimSky,
		// 炫纹连击 / 煌龙偃月 / 煌龙乱舞 / 使徒之舞
		["ChaserCombo"] = SpriteBank.AnimSpin,
		["BrilliantDragonCrescent"] = SpriteBank.AnimSpin,
		["BrilliantDragonDance"] = SpriteBank.AnimSpin,
		["ApostleDance"] = SpriteBank.AnimSpin,
		// 炫纹强压
		["ChaserHighPressure"] = SpriteBank.AnimPress,
		// 双重锤击
		["DoubleHammer"] = SpriteBank.AnimDoubleHammer,
		// 流星闪影击 / 流星雷连击
		["MeteorDash"] = SpriteBank.AnimMeteorStrike,
		["MeteorThunderCombo"] = SpriteBank.AnimMeteorStrike,
		// 星纹陨爆 / 天地碎霸 / 一骑当千碎霸
		["StarChaserMeteor"] = SpriteBank.AnimShatter,
		["QuasarExplosion"] = SpriteBank.AnimAttackB,
		["OneManArmyShatter"] = SpriteBank.AnimShatter,
		// 鞭挞
		["Lash"] = SpriteBank.AnimLash,
		// 变身贝亚娜
		["BellatrixTransformation"] = SpriteBank.AnimBellatrix,
		// 使徒化身
		["ApostleIncarnation"] = SpriteBank.AnimApostle,
		// 炫纹家族（发射 / 炸弹 / 融合 / 聚合）
		["ChaserLauncher"] = SpriteBank.AnimChaser,
		["ChaserBomb"] = SpriteBank.AnimChaser,
		["ChaserFusion"] = SpriteBank.AnimChaser,
		["ChaserConvergence"] = SpriteBank.AnimChaser
	};

	// [R7 #VIS-1] 皮肤切换：配色下拉当前值。
	[JsonPropertyName("skin")]
	public string Skin { get; set; } = SpriteBank.SkinColor01;

	[JsonPropertyName("char_select_bg_fps")]
	public double CharSelectBgFps { get; set; } = 10.0;

	[JsonPropertyName("char_select_bg_index")]
	public int CharSelectBgIndex { get; set; } = 1;

	[JsonPropertyName("rest_site_scale")]
	public float RestSiteScale { get; set; } = 0.88f;

	[JsonPropertyName("rest_site_offset_x")]
	public float RestSiteOffsetX { get; set; }

	[JsonPropertyName("rest_site_offset_y")]
	public float RestSiteOffsetY { get; set; }

	[JsonPropertyName("merchant_scale")]
	public float MerchantScale { get; set; } = 1f;

	[JsonPropertyName("merchant_offset_x")]
	public float MerchantOffsetX { get; set; }

	[JsonPropertyName("merchant_offset_y")]
	public float MerchantOffsetY { get; set; }

	[JsonPropertyName("merchant_fps")]
	public double MerchantFps { get; set; } = 14.0;

	[JsonPropertyName("voice_enabled")]
	public bool VoiceEnabled { get; set; } = true;

	[JsonPropertyName("voice_pack")]
	public string VoicePack { get; set; } = "pack2";

	[JsonPropertyName("voice_volume")]
	public float VoiceVolume { get; set; } = 1f;

	[JsonPropertyName("voice_cooldown_ms")]
	public int VoiceCooldownMs { get; set; } = 280;

	[JsonPropertyName("action_sfx_enabled")]
	public bool ActionSfxEnabled { get; set; } = true;

	[JsonPropertyName("action_sfx_volume")]
	public float ActionSfxVolume { get; set; } = 0.9f;

	/// <summary>[R7 #VIS-9] 合规收口：读取 res://config.json（Godot FileAccess，不再使用 System.IO）。</summary>
	// [开发配置] 启动时以出厂配置同步卡牌动作，保留存档中的其他设置。发布前可关闭。
	private const bool SyncCardAnimOverridesFromRes = true;

	public static ModConfig Load()
	{
		ModConfig? stored = ModConfigStore.Load();
		ModConfig config = stored ?? ParseResConfig() ?? new ModConfig();
		if (SyncCardAnimOverridesFromRes && stored != null)
		{
			Dictionary<string, string>? overrides = ParseResCardAnimOverrides();
			if (overrides != null)
			{
				config.CardAnimOverrides = overrides;
			}
		}
		config.Normalize();
		return config;
	}

	/// <summary>[R7 #VIS-10] 合规收口：写入统一迁至 ModStorage（ModDataStore）。</summary>
	public void Save()
	{
		ModConfigStore.Save(this);
	}

	/// <summary>[R7 #VIS-10] 合规收口：把当前配置整体复制到 ModStorage 中的存档对象。</summary>
	public void CopyFrom(ModConfig other)
	{
		Scale = other.Scale;
		OffsetX = other.OffsetX;
		OffsetY = other.OffsetY;
		RandomizeActionVariants = other.RandomizeActionVariants;
		EnableGuardBlockAnim = other.EnableGuardBlockAnim;
		GuardBlockPlayVoice = other.GuardBlockPlayVoice;
		EnableJumpAttack = other.EnableJumpAttack;
		JumpAttackApproachSec = other.JumpAttackApproachSec;
		JumpAttackRetreatSec = other.JumpAttackRetreatSec;
		VaultTransitionSec = other.VaultTransitionSec;
		VaultRetreatSec = other.VaultRetreatSec;
		JumpAttackGapOffset = other.JumpAttackGapOffset;
		JumpAttackAnims = new List<string>(other.JumpAttackAnims);
		CardAnimOverrides = new Dictionary<string, string>(other.CardAnimOverrides, StringComparer.OrdinalIgnoreCase);
		Skin = other.Skin;
		CharSelectBgFps = other.CharSelectBgFps;
		CharSelectBgIndex = other.CharSelectBgIndex;
		RestSiteScale = other.RestSiteScale;
		RestSiteOffsetX = other.RestSiteOffsetX;
		RestSiteOffsetY = other.RestSiteOffsetY;
		MerchantScale = other.MerchantScale;
		MerchantOffsetX = other.MerchantOffsetX;
		MerchantOffsetY = other.MerchantOffsetY;
		MerchantFps = other.MerchantFps;
		VoiceEnabled = other.VoiceEnabled;
		VoicePack = other.VoicePack;
		VoiceVolume = other.VoiceVolume;
		VoiceCooldownMs = other.VoiceCooldownMs;
		ActionSfxEnabled = other.ActionSfxEnabled;
		ActionSfxVolume = other.ActionSfxVolume;
	}

	/// <summary>[R7 #VIS-11] 皮肤切换：配置载入后的取值收敛。</summary>
	public void Normalize()
	{
		Scale = Mathf.Clamp(Scale, 0.25f, 4f);
		CharSelectBgFps = Math.Clamp(CharSelectBgFps, 1.0, 60.0);
		RestSiteScale = Mathf.Clamp(RestSiteScale, 0.25f, 3f);
		MerchantScale = Mathf.Clamp(MerchantScale, 0.25f, 3f);
		MerchantFps = Math.Clamp(MerchantFps, 1.0, 60.0);
		CharSelectBgIndex = Math.Max(0, CharSelectBgIndex);
		VoicePack = string.IsNullOrWhiteSpace(VoicePack) ? "pack1" : VoicePack.Trim();
		VoiceVolume = Mathf.Clamp(VoiceVolume, 0f, 2.5f);
		VoiceCooldownMs = Math.Clamp(VoiceCooldownMs, 0, 5000);
		ActionSfxVolume = Mathf.Clamp(ActionSfxVolume, 0f, 2.5f);
		JumpAttackApproachSec = Mathf.Clamp(JumpAttackApproachSec, 0.06f, 0.6f);
		JumpAttackRetreatSec = Mathf.Clamp(JumpAttackRetreatSec, 0.08f, 0.9f);
		VaultTransitionSec = Mathf.Clamp(VaultTransitionSec, 0.12f, 0.7f);
		VaultRetreatSec = Mathf.Clamp(VaultRetreatSec, 0.14f, 0.95f);
		JumpAttackGapOffset = Mathf.Clamp(JumpAttackGapOffset, -200f, 250f);
		Skin = SpriteBank.NormalizeSkin(Skin);
		JumpAttackAnims ??= new List<string>();
		CardAnimOverrides = CardAnimOverrides == null
			? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			: new Dictionary<string, string>(CardAnimOverrides, StringComparer.OrdinalIgnoreCase);
	}

	// [开发配置] 只读取动作映射；资源缺失或格式无效时保留存档映射。
	private static Dictionary<string, string>? ParseResCardAnimOverrides()
	{
		try
		{
			using FileAccess? file = FileAccess.Open("res://config.json", FileAccess.ModeFlags.Read);
			if (file == null)
			{
				throw new InvalidOperationException("无法打开 res://config.json");
			}
			using JsonDocument document = JsonDocument.Parse(file.GetAsText());
			if (document.RootElement.ValueKind != JsonValueKind.Object ||
				!document.RootElement.TryGetProperty("card_anim_overrides", out JsonElement mappings) ||
				mappings.ValueKind != JsonValueKind.Object)
			{
				throw new FormatException("card_anim_overrides 必须是对象");
			}
			Dictionary<string, string> result = new(StringComparer.OrdinalIgnoreCase);
			foreach (JsonProperty mapping in mappings.EnumerateObject())
			{
				string? value = mapping.Value.ValueKind == JsonValueKind.String ? mapping.Value.GetString() : null;
				if (string.IsNullOrWhiteSpace(mapping.Name) || string.IsNullOrWhiteSpace(value) || !result.TryAdd(mapping.Name, value))
				{
					throw new FormatException("card_anim_overrides 包含空值或重复类名");
				}
			}
			return result;
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 同步出厂动作映射失败，保留当前映射: " + ex.Message);
			return null;
		}
	}

	private static ModConfig? ParseResConfig()
	{
		string json;
		try
		{
			using FileAccess file = FileAccess.Open("res://config.json", FileAccess.ModeFlags.Read);
			if (file == null)
			{
				return null;
			}
			json = file.GetAsText();
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 读取 res://config.json 失败: " + ex.Message);
			return null;
		}

		if (string.IsNullOrWhiteSpace(json))
		{
			return null;
		}

		try
		{
			return JsonSerializer.Deserialize<ModConfig>(json);
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 解析 res://config.json 失败，使用默认配置: " + ex.Message);
			return null;
		}
	}
}