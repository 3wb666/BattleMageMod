using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace BattleMageMod.BattleMageModCode.Presentation;

public sealed class ModConfig
{
	[JsonPropertyName("scale")]
	public float Scale { get; set; } = 1.15f;

	[JsonPropertyName("offset_x")]
	public float OffsetX { get; set; }

	[JsonPropertyName("offset_y")]
	public float OffsetY { get; set; }

	[JsonPropertyName("idle_fps")]
	public double IdleFps { get; set; } = 8.9;

	[JsonPropertyName("action_fps_multiplier")]
	public double ActionFpsMultiplier { get; set; } = 1.35;

	[JsonPropertyName("big_skill_fps_multiplier")]
	public double BigSkillFpsMultiplier { get; set; } = 1.65;

	[JsonPropertyName("die_fps")]
	public double DieFps { get; set; } = 15.5;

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

	[JsonPropertyName("jump_attack_anims")]
	public List<string> JumpAttackAnims { get; set; } = new List<string> { "10_attack_a_thrust", "11_attack_b_sweep", "12_attack_palm_burst", "17_jump_attack_dive", "18_jump_attack_slam", "21_crouch_attack_c", "30_skill_upper_arc" };

	[JsonPropertyName("card_anim_overrides")]
	public Dictionary<string, string> CardAnimOverrides { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
        ["ChaserLauncher"] = "29_mp_chaser_shot",
        ["ChaserBomb"] = "29_mp_chaser_shot",
        ["ChaserFusion"] = "29_mp_chaser_shot",
        ["ChaserHighPressure"] = "29_mp_chaser_shot",
        ["ChaserConvergence"] = "29_mp_chaser_shot",
        ["ChaserCluster"] = "29_mp_chaser_shot",
        ["ApostleDance"] = "27_mp_spin_slash"
    };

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


	public static ModConfig Load(string modDir)
	{
		string path = Path.Combine(modDir, "config.json");
		try
		{
			if (File.Exists(path))
			{
				ModConfig modConfig = JsonSerializer.Deserialize<ModConfig>(File.ReadAllText(path));
				if (modConfig != null)
				{
					modConfig.Scale = Mathf.Clamp(modConfig.Scale, 0.25f, 4f);
					modConfig.IdleFps = Math.Clamp(modConfig.IdleFps, 1.0, 60.0);
					modConfig.ActionFpsMultiplier = Math.Clamp(modConfig.ActionFpsMultiplier, 0.25, 4.0);
					modConfig.BigSkillFpsMultiplier = Math.Clamp(modConfig.BigSkillFpsMultiplier, 0.25, 4.0);
					modConfig.DieFps = Math.Clamp(modConfig.DieFps, 1.0, 60.0);
					modConfig.CharSelectBgFps = Math.Clamp(modConfig.CharSelectBgFps, 1.0, 60.0);
					modConfig.RestSiteScale = Mathf.Clamp(modConfig.RestSiteScale, 0.25f, 3f);
					modConfig.MerchantScale = Mathf.Clamp(modConfig.MerchantScale, 0.25f, 3f);
					modConfig.MerchantFps = Math.Clamp(modConfig.MerchantFps, 1.0, 60.0);
					modConfig.CharSelectBgIndex = Math.Max(0, modConfig.CharSelectBgIndex);
					modConfig.VoicePack = (string.IsNullOrWhiteSpace(modConfig.VoicePack) ? "pack1" : modConfig.VoicePack.Trim());
					modConfig.VoiceVolume = Mathf.Clamp(modConfig.VoiceVolume, 0f, 2.5f);
					modConfig.VoiceCooldownMs = Math.Clamp(modConfig.VoiceCooldownMs, 0, 5000);
					modConfig.ActionSfxVolume = Mathf.Clamp(modConfig.ActionSfxVolume, 0f, 2.5f);
					modConfig.JumpAttackApproachSec = Mathf.Clamp(modConfig.JumpAttackApproachSec, 0.06f, 0.6f);
					modConfig.JumpAttackRetreatSec = Mathf.Clamp(modConfig.JumpAttackRetreatSec, 0.08f, 0.9f);
					modConfig.VaultTransitionSec = Mathf.Clamp(modConfig.VaultTransitionSec, 0.12f, 0.7f);
					modConfig.VaultRetreatSec = Mathf.Clamp(modConfig.VaultRetreatSec, 0.14f, 0.95f);
					modConfig.JumpAttackGapOffset = Mathf.Clamp(modConfig.JumpAttackGapOffset, -200f, 250f);
					ModConfig modConfig2 = modConfig;
					if (modConfig2.JumpAttackAnims == null)
					{
						List<string> list = (modConfig2.JumpAttackAnims = new List<string>());
					}
					if (modConfig.CardAnimOverrides == null)
					{
						modConfig.CardAnimOverrides = new ModConfig().CardAnimOverrides;
					}
					else
					{
						modConfig.CardAnimOverrides = new Dictionary<string, string>(modConfig.CardAnimOverrides, StringComparer.OrdinalIgnoreCase);
					}
					return modConfig;
				}
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 读取 config.json 失败，使用默认配置: " + ex.Message);
		}
		return new ModConfig();
	}

	public void Save(string modDir)
	{
		if (string.IsNullOrEmpty(modDir))
		{
			return;
		}
		try
		{
			string path = Path.Combine(modDir, "config.json");
			JsonSerializerOptions options = new JsonSerializerOptions
			{
				WriteIndented = true
			};
			File.WriteAllText(path, JsonSerializer.Serialize(this, options));
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 保存 config.json 失败: " + ex.Message);
		}
	}
}
