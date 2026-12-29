using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Models;
using BattleMageMod.BattleMageModCode.Powers;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// [R7 #VIS-12] 三态互斥视觉状态机：ApostleIncarnationPower > BellatrixFormPower > Normal。
/// - Normal：使用 activeSkin/normal/，关闭暖金描边/呼吸光晕与上升星光
/// - Bellatrix（《变身贝ayana》）：复用 activeSkin/normal/，播放 19A_500，第 6 帧激活特效
/// - Apostle（《使徒化身》）：切换 activeSkin/awakened/，强制关闭全部特效，觉醒态保持纯净
/// </summary>
internal enum BattleMageVisualForm
{
	Normal = 0,
	Bellatrix = 1,
	Apostle = 2
}

/// <summary>[R7 #VIS-12] 三态互斥视觉状态机与《变身贝亚娜》特效控制。</summary>
internal static partial class VisualFormController
{
	// [R7 #VIS-12] 变身特效定稿参数
	private static readonly Color GlowColor = new Color(1.0f, 0.7215686f, 0.3019608f);

	private static readonly Color PulseColor = new Color(1.0f, 0.8392157f, 0.5882353f);

	private static readonly Color ParticleColor = new Color(1.0f, 0.827451f, 0.4156863f);

	private const float GlowRadius = 14f;

	private const float GlowStrength = 0.72f;

	private const float PulseFrequency = 1.2f;

	private const float PulseStrength = 0.16f;

	private const int ParticleDensity = 65;

	private const float ParticleSpeed = 42f;

	// [R7 #VIS-12] afterimage 默认关闭：图集页自带 ≥16px 透明安全边距，无需残影叠加。
	private const bool AfterImageEnabled = false;

	private const string GlowShaderPath = "res://shaders/battlemage_bellatrix_glow.gdshader";

	private sealed class FormState
	{
		public BattleMageVisualForm Form = BattleMageVisualForm.Normal;

		public bool IntroPlaying;
        public int AnimEpoch;
        public int IntroEpoch;

		public bool Attached;

		public AnimatedSprite2D? Sprite;

		public ShaderMaterial? Material;

		public GpuParticles2D? Particles;

		public Tween? EffectTween;
	}

	private static readonly Dictionary<ulong, FormState> States = new Dictionary<ulong, FormState>();

	private static Texture2D? _starTexture;

	/// <summary>[R7 #VIS-12] 三态互斥：把表现层同步到当前应处的形态。</summary>
	internal static void SyncVisualForm(AnimatedSprite2D? sprite)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite))
		{
			return;
		}
		FormState state = GetOrCreateState(sprite);
		BattleMageVisualForm target = ResolveForm(ResolveCreature(sprite));
		try
		{
			switch (target)
			{
				case BattleMageVisualForm.Apostle:
					ApplyApostle(sprite, state);
					break;
				case BattleMageVisualForm.Bellatrix:
					ApplyBellatrix(sprite, state);
					break;
				default:
					ApplyNormal(sprite, state);
					break;
			}
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 同步视觉形态异常: " + ex);
		}
	}

	/// <summary>[R7 #VIS-1] 皮肤切换：配色变化后重建所有在战斗中的表现层帧集。</summary>
	internal static void ResyncAll()
	{
		foreach (FormState state in States.Values)
		{
			if (state.Sprite != null && GodotObject.IsInstanceValid(state.Sprite))
			{
				SyncVisualForm(state.Sprite);
			}
		}
	}

	/// <summary>[R7 #VIS-12] 能力增删钩子：使徒化身 / 变身贝亚娜 变化时立刻同步形态。</summary>
	internal static void NotifyFormChanged(Creature? creature)
	{
		if (creature == null)
		{
			return;
		}
		try
		{
			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(creature);
			SyncVisualForm(BattleMageAnim.GetSprite(node));
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 形态变更通知异常: " + ex.Message);
		}
	}

	/// <summary>[R7 #VIS-2] 两级按需加载：开场动画仅 color01 提供，战斗开始播放一次后立即释放。</summary>
	internal static void TryPlayIntro(AnimatedSprite2D? sprite)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite))
		{
			return;
		}
		FormState state = GetOrCreateState(sprite);
		if (state.IntroPlaying || state.Form != BattleMageVisualForm.Normal || sprite.Animation != SpriteBank.AnimIdle || BattleMageAnim.IsFallen(sprite))
		{
			return;
		}
		SpriteFrames? intro = SpriteBank.GetIntroFrames();
		if (intro == null)
		{
			return;
		}
		state.IntroPlaying = true;
        state.IntroEpoch = ++state.AnimEpoch;
        sprite.Stop();
        sprite.SpriteFrames = intro;
		sprite.Play(new StringName(SpriteBank.AnimIntro), 1f, false);
		GD.Print("[BattleMageMod] 开场动画 19A_001 开始播放");
	}

	/// <summary>[R7 #VIS-2] 两级按需加载：玩家出牌或受击时中断开场动画并切回 normal/ 帧集。</summary>
	internal static void EnsureNormalFrames(AnimatedSprite2D? sprite)
    {
        if (sprite == null || !GodotObject.IsInstanceValid(sprite)) return;
        if (!States.TryGetValue(((GodotObject)sprite).GetInstanceId(), out var state)) return;
        ++state.AnimEpoch;
        if (!state.IntroPlaying) return;
        state.IntroPlaying = false;
        var frames = state.Form == BattleMageVisualForm.Apostle ? SpriteBank.GetAwakenedFrames() : SpriteBank.GetNormalFrames();
        if (frames != null) sprite.SpriteFrames = frames;
        SpriteBank.ReleaseIntro();
    }

    internal static bool FinishIntro(AnimatedSprite2D sprite)
    {
        if (!States.TryGetValue(((GodotObject)sprite).GetInstanceId(), out var state)
            || !state.IntroPlaying || state.IntroEpoch != state.AnimEpoch || sprite.Animation != SpriteBank.AnimIntro) return false;
        BattleMageAnim.PlayIdle(sprite);
        return true;
    }

	/// <summary>[R7 #VIS-15] 形态变身动作（19A_500 / 19A_026）是否正在播放：用于阻止其它动作覆盖变身演出。</summary>
	internal static bool IsFormActionPlaying(AnimatedSprite2D? sprite)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite))
		{
			return false;
		}
		if (!sprite.IsPlaying())
		{
			return false;
		}
		StringName anim = sprite.Animation;
		return anim == SpriteBank.AnimBellatrix || anim == SpriteBank.AnimApostle;
	}

	internal static bool IsIntroPlaying(AnimatedSprite2D? sprite)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite))
		{
			return false;
		}
		return States.TryGetValue(((GodotObject)sprite).GetInstanceId(), out FormState? state) && state.IntroPlaying;
	}

	/// <summary>[R7 #VIS-12] 三态互斥：绑定帧变化监听，用于 19A_500 第 6 帧触发特效。</summary>
	internal static void Attach(AnimatedSprite2D? sprite)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite))
		{
			return;
		}
		FormState state = GetOrCreateState(sprite);
		if (state.Attached)
		{
			return;
		}
		state.Attached = true;
		sprite.FrameChanged += () => OnFrameChanged(sprite);
	}

	private static void OnFrameChanged(AnimatedSprite2D sprite)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite))
		{
			return;
		}
		if (sprite.Animation != SpriteBank.AnimBellatrix || sprite.Frame != SpriteBank.BellatrixEffectFrame)
		{
			return;
		}
		if (!States.TryGetValue(((GodotObject)sprite).GetInstanceId(), out FormState? state))
		{
			return;
		}
		if (state.Form != BattleMageVisualForm.Bellatrix)
		{
			return;
		}
		ActivateBellatrixEffects(sprite, state);
	}

	private static void ApplyNormal(AnimatedSprite2D sprite, FormState state)
	{
		SpriteFrames? normal = SpriteBank.GetNormalFrames();
		if (normal != null && sprite.SpriteFrames != normal)
		{
			sprite.SpriteFrames = normal;
		}
		DisableBellatrixEffects(sprite, state);
		if (state.Form != BattleMageVisualForm.Normal)
		{
			state.Form = BattleMageVisualForm.Normal;
			// [R7 #VIS-2] 解除变身 / 战斗结束：立即释放 awakened/，常驻显存回到 1 套。
			SpriteBank.ReleaseAwakened();
			BattleMageAnim.PlayIdle(sprite);
		}
	}

	private static void ApplyBellatrix(AnimatedSprite2D sprite, FormState state)
	{
		SpriteFrames? normal = SpriteBank.GetNormalFrames();
		if (normal != null && sprite.SpriteFrames != normal)
		{
			sprite.SpriteFrames = normal;
		}
		if (state.Form != BattleMageVisualForm.Bellatrix)
		{
			state.Form = BattleMageVisualForm.Bellatrix;
			// [R7 #VIS-12] 变身贝亚娜：播放 19A_500；第 6 帧的特效由 FrameChanged 监听触发。
			if (sprite.Animation != SpriteBank.AnimBellatrix || !sprite.IsPlaying())
			{
				BattleMageAnim.PlayOneShot(sprite, SpriteBank.AnimBellatrix);
			}
		}
	}

	private static void ApplyApostle(AnimatedSprite2D sprite, FormState state)
	{
		// [R7 #VIS-2] 两级按需加载：使徒化身触发时才载入 awakened/。
		SpriteFrames? awakened = SpriteBank.GetAwakenedFrames();
		if (awakened != null && sprite.SpriteFrames != awakened)
		{
			sprite.SpriteFrames = awakened;
		}
		// [R7 #VIS-12] 觉醒态保持纯净：强制关闭贝亚娜的全部特效。
		DisableBellatrixEffects(sprite, state);
		if (state.Form != BattleMageVisualForm.Apostle)
		{
			state.Form = BattleMageVisualForm.Apostle;
			BattleMageAnim.PlayOneShot(sprite, SpriteBank.AnimApostle);
		}
	}

	/// <summary>[R7 #VIS-12] 变身特效：暖金描边渐入 + 呼吸光晕 + 上升星光。</summary>
	private static void ActivateBellatrixEffects(AnimatedSprite2D sprite, FormState state)
	{
		try
		{
			if (state.Material == null)
			{
				Shader? shader = ResourceLoader.Load<Shader>(GlowShaderPath);
				if (shader == null)
				{
					GD.PrintErr("[BattleMageMod] 缺少变身特效着色器: " + GlowShaderPath);
					return;
				}
				ShaderMaterial material = new ShaderMaterial { Shader = shader };
				material.SetShaderParameter("glow_color", GlowColor);
				material.SetShaderParameter("glow_radius", GlowRadius);
				material.SetShaderParameter("glow_strength", 0f);
				material.SetShaderParameter("pulse_color", PulseColor);
				material.SetShaderParameter("pulse_frequency", PulseFrequency);
				material.SetShaderParameter("pulse_strength", PulseStrength);
				state.Material = material;
			}

			sprite.Material = state.Material;
			state.Material.SetShaderParameter("glow_strength", 0f);

			if (state.EffectTween != null && GodotObject.IsInstanceValid(state.EffectTween))
			{
				state.EffectTween.Kill();
			}
			state.EffectTween = sprite.CreateTween();
			state.EffectTween.TweenMethod(
				Callable.From<float>(value => state.Material?.SetShaderParameter("glow_strength", value)),
				0f,
				GlowStrength,
				0.2f);

			if (state.Particles == null || !GodotObject.IsInstanceValid(state.Particles))
			{
				state.Particles = CreateParticles(sprite);
			}
			if (state.Particles != null && GodotObject.IsInstanceValid(state.Particles))
			{
				state.Particles.Emitting = true;
			}
			GD.Print("[BattleMageMod] 《变身贝亚娜》特效已激活（19A_500 第 6 帧）");
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 激活变身特效异常: " + ex.Message);
		}
	}

	/// <summary>[R7 #VIS-12] 三态互斥：关闭描边/光晕着色器与上升星光。</summary>
	private static void DisableBellatrixEffects(AnimatedSprite2D sprite, FormState state)
	{
		if (state.EffectTween != null && GodotObject.IsInstanceValid(state.EffectTween))
		{
			state.EffectTween.Kill();
			state.EffectTween = null;
		}
		if (state.Material != null && GodotObject.IsInstanceValid(state.Material))
		{
			state.Material.SetShaderParameter("glow_strength", 0f);
		}
		if (sprite.Material != null)
		{
			sprite.Material = null;
		}
		if (state.Particles != null && GodotObject.IsInstanceValid(state.Particles))
		{
			state.Particles.Emitting = false;
		}
	}

	/// <summary>[R7 #VIS-12] 上升星光：粒子挂载在表现层节点下，随角色移动。</summary>
	private static GpuParticles2D? CreateParticles(AnimatedSprite2D sprite)
	{
		try
		{
			GpuParticles2D particles = new GpuParticles2D
			{
				Name = "BattleMageBellatrixParticles",
				Amount = ParticleDensity,
				Lifetime = 1.4f,
				LocalCoords = false,
				Texture = GetStarTexture(),
				ZIndex = 5
			};

			ParticleProcessMaterial process = new ParticleProcessMaterial
			{
				Direction = new Vector3(0f, -1f, 0f),
				Spread = 28f,
				InitialVelocityMin = ParticleSpeed * 0.55f,
				InitialVelocityMax = ParticleSpeed,
				Gravity = new Vector3(0f, -16f, 0f),
				ScaleMin = 0.5f,
				ScaleMax = 1.5f,
				Color = ParticleColor,
				AngularVelocityMin = -45f,
				AngularVelocityMax = 45f
			};
			particles.ProcessMaterial = process;
			particles.Position = new Vector2(0f, -220f);
			sprite.AddChild(particles, false, Node.InternalMode.Disabled);
			return particles;
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 创建上升星光粒子失败: " + ex.Message);
			return null;
		}
	}

	private static Texture2D? GetStarTexture()
	{
		if (_starTexture != null && GodotObject.IsInstanceValid(_starTexture))
		{
			return _starTexture;
		}
		try
		{
			Image image = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
			for (int y = 0; y < 16; y++)
			{
				for (int x = 0; x < 16; x++)
				{
					float dx = (x + 0.5f - 8f) / 8f;
					float dy = (y + 0.5f - 8f) / 8f;
					float d = MathF.Sqrt(dx * dx + dy * dy);
					float alpha = MathF.Max(0f, 1f - d);
					alpha = alpha * alpha;
					image.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
				}
			}
			_starTexture = ImageTexture.CreateFromImage(image);
			return _starTexture;
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 生成星光贴图失败: " + ex.Message);
			return null;
		}
	}

	private static BattleMageVisualForm ResolveForm(Creature? creature)
	{
		if (creature == null)
		{
			return BattleMageVisualForm.Normal;
		}
		bool apostle = false;
		bool bellatrix = false;
		foreach (PowerModel power in creature.Powers)
		{
			if (power is ApostleIncarnationPower)
			{
				apostle = true;
				continue;
			}
			if (power is BellatrixFormPower)
			{
				bellatrix = true;
			}
		}

		// [R7 #VIS-12] 优先级：使徒化身 > 变身贝亚娜 > 普通。
		if (apostle)
		{
			return BattleMageVisualForm.Apostle;
		}
		if (bellatrix)
		{
			return BattleMageVisualForm.Bellatrix;
		}
		return BattleMageVisualForm.Normal;
	}

	private static Creature? ResolveCreature(AnimatedSprite2D sprite)
	{
		try
		{
			if (sprite.GetParent() is NCreatureVisuals visuals && GodotObject.IsInstanceValid(visuals))
			{
				if (visuals.GetParent() is NCreature creature && GodotObject.IsInstanceValid(creature))
				{
					return creature.Entity;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static FormState GetOrCreateState(AnimatedSprite2D sprite)
	{
		ulong id = ((GodotObject)sprite).GetInstanceId();
		if (!States.TryGetValue(id, out FormState? state))
		{
			state = new FormState();
			States[id] = state;
            ((Node)sprite).TreeExited += () => { ++state.AnimEpoch; States.Remove(id); Callable.From(() => { if (!HasLiveSprites) SpriteBank.ReleaseAll(); }).CallDeferred(); };
		}
		state.Sprite = sprite;
        return state;
	}
}