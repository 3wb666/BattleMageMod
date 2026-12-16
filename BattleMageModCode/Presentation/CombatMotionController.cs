using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal static class CombatMotionController
{
	internal enum MotionPhase
	{
		IdleHome,
		Approaching,
		Striking,
		Retreating
	}

	private struct StrikeGeometry
	{
		public Vector2 GroundStrikeLocalPos;

		public Vector2 OverheadTeleportLocalPos;
	}

	private sealed class PendingTargetInfo
	{
		public Creature Target { get; init; }

		public bool IsRandomMulti { get; init; }

		public bool IsAllEnemies { get; init; }

		public bool IsMultiHit { get; init; }

		public string CardClassName { get; init; }

		public long TimestampMs { get; set; }
	}

	private sealed class PreparedAttackInfo
	{
		public string TriggerName { get; init; } = string.Empty;

		public string AnimName { get; init; } = string.Empty;

		public string ApproachAnim { get; init; }

		public Creature Target { get; init; }

		public bool ShouldJump { get; init; }

		public bool DirectAerialDive { get; init; }

		public bool OverheadTeleportSlam { get; init; }

		public bool AlreadyAtTarget { get; init; }

		public float ApproachSec { get; init; }

		public long TimestampMs { get; init; }
	}

	private sealed class MotionSession
	{
		public MotionPhase Phase { get; set; }

		public Tween ActiveTween { get; set; }

		public Tween ActiveArcTween { get; set; }

		public Tween ActiveFlashTween { get; set; }

		public Creature CurrentTarget { get; set; }

		public Vector2 CurrentStrikeLocalPos { get; set; }

		public string PendingStrikeAnim { get; set; }

		public bool PendingHeavyVoice { get; set; }

		public int Generation { get; set; }
	}

	private static readonly ActionDeck GroundApproachDeck = new ActionDeck("50_dash_forward", "53_vault_forward");

	private static readonly ActionDeck RetreatDeck = new ActionDeck("52_backstep_retreat", "54_vault_backward");

	private static readonly Dictionary<ulong, MotionSession> Sessions = new Dictionary<ulong, MotionSession>();

	private static readonly Dictionary<Creature, PendingTargetInfo> PendingTargets = new Dictionary<Creature, PendingTargetInfo>();

	private static readonly Dictionary<Creature, PreparedAttackInfo> PreparedAttacks = new Dictionary<Creature, PreparedAttackInfo>();

	private static long _lastSpinSlashBurstMs;

	private static int _spinSlashBurstIndex;

	internal static float GetFacingSign(AnimatedSprite2D sprite)
	{
		if (sprite != null && GodotObject.IsInstanceValid(sprite) && ((Node)sprite).GetParent() is NCreatureVisuals nCreatureVisuals && GodotObject.IsInstanceValid(nCreatureVisuals))
		{
			if (((Node)nCreatureVisuals).GetParent() is NCreature nCreature && GodotObject.IsInstanceValid(nCreature) && nCreature.Entity != null)
			{
				SurroundedPower power = nCreature.Entity.GetPower<SurroundedPower>();
				if (power != null)
				{
					if (power.Facing != SurroundedPower.Direction.Left)
					{
						return 1f;
					}
					return -1f;
				}
			}
			Node2D val = nCreatureVisuals.Body ?? ((Node)nCreatureVisuals).GetNodeOrNull<Node2D>("%Visuals");
			if (val != null && GodotObject.IsInstanceValid(val) && val.Scale.X < 0f)
			{
				return -1f;
			}
		}
		return 1f;
	}

	internal static Vector2 GetHomeLocalPos(AnimatedSprite2D sprite = null)
	{
		float num = ((sprite != null) ? GetFacingSign(sprite) : 1f);
		return new Vector2(Entry.Config.OffsetX * num, Entry.Config.OffsetY);
	}

	private static Vector2 GetAbsScale()
	{
		float num = MathF.Abs(Entry.Config.Scale);
		return new Vector2(num, num);
	}

	internal static Vector2 GetOrientedScale(AnimatedSprite2D sprite)
	{
		float num = MathF.Abs(Entry.Config.Scale);
		float facingSign = GetFacingSign(sprite);
		return new Vector2(num * facingSign, num);
	}

	internal static void SyncFacing(AnimatedSprite2D sprite)
	{
		if (sprite != null && GodotObject.IsInstanceValid(sprite))
		{
			float facingSign = GetFacingSign(sprite);
			float num = MathF.Abs(Entry.Config.Scale);
			float num2 = MathF.Abs(((Node2D)sprite).Scale.X);
			float num3 = MathF.Abs(((Node2D)sprite).Scale.Y);
			((Node2D)sprite).Scale = new Vector2(((num2 > 0.01f) ? num2 : num) * facingSign, (num3 > 0.01f) ? num3 : num);
			ulong instanceId = ((GodotObject)sprite).GetInstanceId();
			if (!Sessions.TryGetValue(instanceId, out var value) || value.Phase == MotionPhase.IdleHome)
			{
				((Node2D)sprite).Position = GetHomeLocalPos(sprite);
			}
		}
	}

	private static MotionSession GetOrCreateSession(AnimatedSprite2D sprite)
	{
		ulong id = ((GodotObject)sprite).GetInstanceId();
		if (!Sessions.TryGetValue(id, out var session))
		{
			session = new MotionSession();
			Sessions[id] = session;
			((Node)sprite).TreeExited += () =>
			{
				KillTween(session);
				Sessions.Remove(id);
			};
		}
		return session;
	}

	private static void KillTween(MotionSession session)
	{
		if (session != null)
		{
			if (session.ActiveTween != null && GodotObject.IsInstanceValid(session.ActiveTween))
			{
				session.ActiveTween.Kill();
			}
			if (session.ActiveArcTween != null && GodotObject.IsInstanceValid(session.ActiveArcTween))
			{
				session.ActiveArcTween.Kill();
			}
			if (session.ActiveFlashTween != null && GodotObject.IsInstanceValid(session.ActiveFlashTween))
			{
				session.ActiveFlashTween.Kill();
			}
			session.ActiveTween = null;
			session.ActiveArcTween = null;
			session.ActiveFlashTween = null;
		}
	}

	private static float GetSpeedScale()
	{
		try
		{
			return (SaveManager.Instance?.PrefsSave?.FastMode ?? FastModeType.Normal) switch
			{
				FastModeType.Fast => 0.55f, 
				FastModeType.Instant => 0f, 
				_ => 1f, 
			};
		}
		catch
		{
			return 1f;
		}
	}

	internal static bool IsJumpAttackAnim(string animName)
	{
		if (!Entry.Config.EnableJumpAttack || string.IsNullOrEmpty(animName))
		{
			return false;
		}
		List<string> jumpAttackAnims = Entry.Config.JumpAttackAnims;
		if (jumpAttackAnims == null || jumpAttackAnims.Count == 0)
		{
			return false;
		}
		for (int i = 0; i < jumpAttackAnims.Count; i++)
		{
			if (string.Equals(jumpAttackAnims[i], animName, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsDirectAerialDiveAnim(string animName)
	{
		return string.Equals(animName, "17_jump_attack_dive", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsOverheadTeleportSlamAnim(string animName)
	{
		return string.Equals(animName, "18_jump_attack_slam", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsFaceTeleportAnim(string animName)
	{
		return string.Equals(animName, "21_crouch_attack_c", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsRangedNovaAnim(string animName)
	{
		return string.Equals(animName, "31_mp_chaser_nova", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsRangedChaserShotAnim(string animName)
	{
		return string.Equals(animName, "29_mp_chaser_shot", StringComparison.OrdinalIgnoreCase);
	}

	internal static bool IsSpinSlashAnim(string animName)
	{
		return string.Equals(animName, "27_mp_spin_slash", StringComparison.OrdinalIgnoreCase);
	}

	internal static bool IsSpecialAttackOverrideAnim(string animName)
	{
		if (!IsSpinSlashAnim(animName) && !IsRangedChaserShotAnim(animName) && !IsRangedNovaAnim(animName))
		{
			return IsJumpAttackAnim(animName);
		}
		return true;
	}

	private static float GetMeleeGap(string animName)
	{
		return MathF.Max(20f, animName switch
		{
			"10_attack_a_thrust" => 125f, 
			"11_attack_b_sweep" => 95f, 
			"12_attack_palm_burst" => 88f, 
			"14_attack_arc_cleave" => 95f, 
			"17_jump_attack_dive" => 245f, 
			"18_jump_attack_slam" => 115f, 
			"21_crouch_attack_c" => 125f, 
			"27_mp_spin_slash" => 78f, 
			"28_mp_thunder_spear" => 140f, 
			"30_skill_upper_arc" => 105f, 
			_ => 100f, 
		} + Entry.Config.JumpAttackGapOffset);
	}

	internal static void RecordAttackTarget(Creature attacker, Creature target, bool isRandomMulti, bool isAllEnemies, bool isMultiHit, string cardClassName)
	{
		if (attacker != null)
		{
			PendingTargets[attacker] = new PendingTargetInfo
			{
				Target = target,
				IsRandomMulti = isRandomMulti,
				IsAllEnemies = isAllEnemies,
				IsMultiHit = isMultiHit,
				CardClassName = cardClassName,
				TimestampMs = System.Environment.TickCount64
			};
		}
	}

	internal static string TryResolveCardOverrideForCreature(Creature attacker, SpriteFrames frames)
	{
		if (attacker == null || frames == null)
		{
			return null;
		}
		if (!PendingTargets.TryGetValue(attacker, out var value))
		{
			return null;
		}
		if (System.Environment.TickCount64 - value.TimestampMs > 5000)
		{
			return null;
		}
		return ResolveCardOverrideAnim(value.CardClassName, frames);
	}

	private static string ResolveCardOverrideAnim(string cardClassName, SpriteFrames frames)
	{
		if (string.IsNullOrEmpty(cardClassName) || frames == null)
		{
			return null;
		}
		Dictionary<string, string> cardAnimOverrides = Entry.Config.CardAnimOverrides;
		if (cardAnimOverrides == null || cardAnimOverrides.Count == 0)
		{
			return null;
		}
		if (cardAnimOverrides.TryGetValue(cardClassName, out var value) && !string.IsNullOrWhiteSpace(value) && frames.HasAnimation(value))
		{
			return value;
		}
		return null;
	}

	internal static void PrepareAttackTiming(Creature attacker, string triggerName, ref float waitTime)
	{
		if (attacker == null || !BattleMageTarget.IsTarget(attacker.Player?.Character))
		{
			return;
		}
		bool flag = IsHeavyTrigger(triggerName);
		bool flag2 = !flag && IsAttackTrigger(triggerName);
		bool flag3 = !flag && !flag2 && string.Equals(triggerName, "Cast", StringComparison.OrdinalIgnoreCase);
		if (!flag && !flag2 && !flag3)
		{
			return;
		}
		NCreature nCreature = NCombatRoom.Instance?.GetCreatureNode(attacker);
		AnimatedSprite2D sprite = BattleMageAnim.GetSprite(nCreature);
		if (sprite == null || BattleMageAnim.IsFallen(sprite))
		{
			return;
		}
		Creature creature = ResolveFreshTarget(attacker, out var isRandomMulti, out var isAllEnemies, out var isMultiHit, out var cardClassName);
		string text = ResolveCardOverrideAnim(cardClassName, sprite.SpriteFrames);
		if (flag3 && (string.IsNullOrEmpty(text) || !IsSpecialAttackOverrideAnim(text)))
		{
			return;
		}
		string text2 = text ?? (((!flag & isAllEnemies) && sprite.SpriteFrames.HasAnimation("27_mp_spin_slash")) ? "27_mp_spin_slash" : BattleMageAnim.PickAttackAnimation(sprite.SpriteFrames, flag, !isMultiHit));
		if (string.IsNullOrEmpty(text2))
		{
			return;
		}
		float speedScale = GetSpeedScale();
		StrikeGeometry geometry = default;
		bool flag4 = speedScale > 0.01f && !isRandomMulti && !IsSpinSlashAnim(text2) && creature != null && creature.IsAlive && !CombatManager.Instance.IsOverOrEnding && IsJumpAttackAnim(text2) && TryComputeStrikeGeometry(nCreature, sprite, creature, text2, out geometry);
		bool flag5 = flag4 && IsDirectAerialDiveAnim(text2);
		bool flag6 = flag4 && IsOverheadTeleportSlamAnim(text2);
		bool flag7 = flag4 && IsFaceTeleportAnim(text2);
		bool alreadyAtTarget = false;
		float num = 0f;
		string text3 = null;
		if (flag4)
		{
			if (flag5)
			{
				double num2 = (sprite.SpriteFrames.HasAnimation(text2) ? Math.Max(8.0, sprite.SpriteFrames.GetAnimationSpeed(new StringName(text2))) : 16.8);
				float num3 = Mathf.Clamp((float)(10.5 / num2) - waitTime, 0.08f, 0.48f);
				waitTime += num3;
			}
			else if (flag6)
			{
				double num4 = (sprite.SpriteFrames.HasAnimation(text2) ? Math.Max(8.0, sprite.SpriteFrames.GetAnimationSpeed(new StringName(text2))) : 16.8);
				float num5 = Mathf.Clamp(0.06f + (float)(7.0 / num4) - waitTime, 0.08f, 0.45f);
				waitTime += num5;
			}
			else if (flag7)
			{
				double num6 = (sprite.SpriteFrames.HasAnimation(text2) ? Math.Max(8.0, sprite.SpriteFrames.GetAnimationSpeed(new StringName(text2))) : 16.8);
				float num7 = Mathf.Clamp(0.05f + (float)(9.0 / num6) - waitTime, 0.06f, 0.42f);
				waitTime += num7;
			}
			else
			{
				Vector2 homeLocalPos = GetHomeLocalPos(sprite);
				Vector2 groundStrikeLocalPos = geometry.GroundStrikeLocalPos;
				Vector2 position = ((Node2D)sprite).Position;
				float num8 = position.DistanceTo(groundStrikeLocalPos);
				float num9 = MathF.Max(120f, homeLocalPos.DistanceTo(groundStrikeLocalPos));
				if (num8 < 60f)
				{
					alreadyAtTarget = true;
				}
				else
				{
					text3 = PickGroundApproachAnim(sprite.SpriteFrames);
					float num10 = (string.Equals(text3, "53_vault_forward", StringComparison.OrdinalIgnoreCase) ? Entry.Config.VaultTransitionSec : Entry.Config.JumpAttackApproachSec);
					float num11 = Mathf.Clamp(num8 / num9, 0.4f, 1f);
					num = num10 * num11;
					waitTime += num;
				}
			}
		}
		else if (speedScale > 0.01f && IsRangedNovaAnim(text2) && !CombatManager.Instance.IsOverOrEnding)
		{
			double num12 = (sprite.SpriteFrames.HasAnimation(text2) ? Math.Max(10.0, sprite.SpriteFrames.GetAnimationSpeed(new StringName(text2))) : 27.2);
			float num13 = Mathf.Clamp((float)(19.5 / num12) - waitTime, 0.08f, 0.48f);
			waitTime += num13;
		}
		else if (speedScale > 0.01f && IsRangedChaserShotAnim(text2) && !CombatManager.Instance.IsOverOrEnding)
		{
			double num14 = (sprite.SpriteFrames.HasAnimation(text2) ? Math.Max(10.0, sprite.SpriteFrames.GetAnimationSpeed(new StringName(text2))) : 23.6);
			float num15 = Mathf.Clamp((float)(12.0 / num14) + 0.24f - waitTime, 0.08f, 0.45f);
			waitTime += num15;
		}
		else if (speedScale > 0.01f && IsSpinSlashAnim(text2) && !CombatManager.Instance.IsOverOrEnding)
		{
			if (isMultiHit || string.Equals(cardClassName, "Whirlwind", StringComparison.OrdinalIgnoreCase))
			{
				waitTime = MathF.Max(waitTime, 0.24f);
			}
			else
			{
				double num16 = (sprite.SpriteFrames.HasAnimation(text2) ? Math.Max(10.0, sprite.SpriteFrames.GetAnimationSpeed(new StringName(text2))) : 25.9);
				float num17 = Mathf.Clamp((float)(5.5 / num16) - waitTime, 0.04f, 0.2f);
				waitTime += num17;
			}
		}
		PreparedAttacks[attacker] = new PreparedAttackInfo
		{
			TriggerName = (triggerName ?? string.Empty),
			AnimName = text2,
			ApproachAnim = text3,
			Target = creature,
			ShouldJump = flag4,
			DirectAerialDive = flag5,
			OverheadTeleportSlam = flag6,
			AlreadyAtTarget = alreadyAtTarget,
			ApproachSec = num,
			TimestampMs = System.Environment.TickCount64
		};
	}

	private static string PickGroundApproachAnim(SpriteFrames frames)
	{
		if (frames == null)
		{
			return null;
		}
		return GroundApproachDeck.Next(frames, Entry.Config.RandomizeActionVariants);
	}

	private static string PickRetreatAnim(SpriteFrames frames)
	{
		if (frames == null)
		{
			return null;
		}
		return RetreatDeck.Next(frames, Entry.Config.RandomizeActionVariants);
	}

	internal static bool IsHeavyTrigger(string trigger)
	{
		if (string.IsNullOrEmpty(trigger))
		{
			return false;
		}
		if (!(trigger == "heavyAttack"))
		{
			return trigger.IndexOf("heavy", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return true;
	}

	internal static bool IsAttackTrigger(string trigger)
	{
		if (string.IsNullOrEmpty(trigger))
		{
			return false;
		}
		if (!(trigger == "Attack"))
		{
			return trigger.IndexOf("attack", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return true;
	}

	private static Creature ResolveFreshTarget(Creature attacker, out bool isRandomMulti, out bool isAllEnemies, out bool isMultiHit, out string cardClassName)
	{
		isRandomMulti = false;
		isAllEnemies = false;
		isMultiHit = false;
		cardClassName = null;
		if (attacker == null)
		{
			return null;
		}
		if (PendingTargets.TryGetValue(attacker, out var value))
		{
			long tickCount = System.Environment.TickCount64;
			if (tickCount - value.TimestampMs <= 5000)
			{
				isRandomMulti = value.IsRandomMulti;
				isAllEnemies = value.IsAllEnemies;
				isMultiHit = value.IsMultiHit;
				cardClassName = value.CardClassName;
				if (value.IsAllEnemies || value.IsMultiHit)
				{
					value.TimestampMs = tickCount;
				}
				if (value.Target != null && value.Target.IsAlive)
				{
					return value.Target;
				}
			}
		}
		return null;
	}

	private static bool TryComputeStrikeGeometry(NCreature attackerNode, AnimatedSprite2D sprite, Creature target, string animName, out StrikeGeometry geometry)
	{
		Vector2 homeLocalPos = GetHomeLocalPos(sprite);
		geometry = new StrikeGeometry
		{
			GroundStrikeLocalPos = homeLocalPos,
			OverheadTeleportLocalPos = homeLocalPos
		};
		if (attackerNode == null || sprite == null || target == null || !target.IsAlive || CombatManager.Instance.IsOverOrEnding)
		{
			return false;
		}
		NCreature nCreature = NCombatRoom.Instance?.GetCreatureNode(target);
		if (nCreature == null || !GodotObject.IsInstanceValid(nCreature))
		{
			return false;
		}
		Node parent = ((Node)sprite).GetParent();
		Node2D val = (parent as Node2D);
		if (val == null || !GodotObject.IsInstanceValid(val))
		{
			return false;
		}
		Rect2 val2 = default;
		bool flag = false;
		Control hitbox = nCreature.Hitbox;
		Vector2 val3;
		float num;
		if (hitbox != null && GodotObject.IsInstanceValid(hitbox) && hitbox.Size.X > 1f && hitbox.Size.Y > 1f)
		{
			val2 = hitbox.GetGlobalRect();
			flag = true;
			val3 = new Vector2(val2.Position.X + val2.Size.X * 0.5f, val2.End.Y);
			num = val2.Position.Y;
		}
		else
		{
			val3 = ((Control)nCreature).GlobalPosition;
			num = ((Control)nCreature).GlobalPosition.Y - 220f;
		}
		Vector2 val4 = val.ToLocal(val3);
		float num2 = ((val4.X < homeLocalPos.X) ? (-1f) : 1f);
		Vector2 val5 = (Vector2)(flag ? new Vector2((num2 > 0f) ? val2.Position.X : val2.End.X, val2.End.Y) : ((Control)nCreature).GlobalPosition);
		Vector2 val6 = val.ToLocal(val5);
		float y = val.ToLocal(new Vector2(val3.X, num)).Y;
		bool flag2 = IsDirectAerialDiveAnim(animName);
		bool flag3 = IsOverheadTeleportSlamAnim(animName);
		float meleeGap = GetMeleeGap(animName);
		float x = (flag3 ? (val4.X - num2 * meleeGap) : (val6.X - num2 * meleeGap));
		Rect2 viewportRect = ((CanvasItem)sprite).GetViewportRect();
		float num3 = (flag2 ? 340f : 200f);
		float num4;
		if (num2 > 0f)
		{
			float x2 = val.ToLocal(new Vector2(MathF.Max(viewportRect.Position.X + 420f, viewportRect.End.X - num3), val5.Y)).X;
			num4 = MathF.Min(x, x2);
			if (num4 <= homeLocalPos.X + 45f)
			{
				return false;
			}
		}
		else
		{
			float x3 = val.ToLocal(new Vector2(MathF.Min(viewportRect.End.X - 420f, viewportRect.Position.X + num3), val5.Y)).X;
			num4 = MathF.Max(x, x3);
			if (num4 >= homeLocalPos.X - 45f)
			{
				return false;
			}
		}
		float num5 = ((flag2 | flag3) ? 150f : 75f);
		float num6 = Mathf.Clamp(val6.Y, homeLocalPos.Y - num5, homeLocalPos.Y + 75f);
		float y2 = val.ToLocal(new Vector2(val3.X, viewportRect.Position.Y + 170f)).Y;
		float num7 = Mathf.Clamp(MathF.Min(y - 25f, num6 - 145f), MathF.Max(homeLocalPos.Y - 260f, y2), num6 - 95f);
		geometry = new StrikeGeometry
		{
			GroundStrikeLocalPos = new Vector2(num4, num6),
			OverheadTeleportLocalPos = new Vector2(num4, num7)
		};
		return true;
	}

	internal static void HandleAttackTrigger(NCreature creatureNode, AnimatedSprite2D sprite, string triggerName, bool isHeavy)
	{
		Creature creature = creatureNode?.Entity;
		PreparedAttackInfo preparedAttackInfo = null;
		if (creature != null && PreparedAttacks.TryGetValue(creature, out var value))
		{
			PreparedAttacks.Remove(creature);
			if (System.Environment.TickCount64 - value.TimestampMs <= 1500)
			{
				preparedAttackInfo = value;
			}
		}
		string cardClassName = null;
		bool isAllEnemies = false;
		bool isMultiHit = false;
		Creature creature2 = preparedAttackInfo?.Target ?? ResolveFreshTarget(creature, out var _, out isAllEnemies, out isMultiHit, out cardClassName);
		string text = preparedAttackInfo?.AnimName ?? ResolveCardOverrideAnim(cardClassName, sprite.SpriteFrames) ?? (((!isHeavy & isAllEnemies) && sprite.SpriteFrames.HasAnimation("27_mp_spin_slash")) ? "27_mp_spin_slash" : BattleMageAnim.PickAttackAnimation(sprite.SpriteFrames, isHeavy, !isMultiHit));
		if (string.IsNullOrEmpty(text))
		{
			BattleMageAnim.PlayIdle(sprite);
			return;
		}
		float speedScale = GetSpeedScale();
		bool num;
		if (preparedAttackInfo == null)
		{
			if (!(speedScale > 0.01f) || IsSpinSlashAnim(text) || creature2 == null || !creature2.IsAlive || CombatManager.Instance.IsOverOrEnding)
			{
				goto IL_01ff;
			}
			num = IsJumpAttackAnim(text);
		}
		else
		{
			num = preparedAttackInfo.ShouldJump;
		}
		if (num && TryComputeStrikeGeometry(creatureNode, sprite, creature2, text, out var geometry))
		{
			if (IsDirectAerialDiveAnim(text))
			{
				ExecuteDirectAerialDive(sprite, creature2, geometry.GroundStrikeLocalPos, text, isHeavy);
				return;
			}
			if (IsOverheadTeleportSlamAnim(text))
			{
				ExecuteOverheadTeleportSlam(sprite, creature2, geometry, text, isHeavy);
				return;
			}
			if (IsFaceTeleportAnim(text))
			{
				ExecuteFaceTeleportAttack(sprite, creature2, geometry.GroundStrikeLocalPos, text, isHeavy);
				return;
			}
			string text2 = preparedAttackInfo?.ApproachAnim ?? PickGroundApproachAnim(sprite.SpriteFrames);
			float num2 = (string.Equals(text2, "53_vault_forward", StringComparison.OrdinalIgnoreCase) ? Entry.Config.VaultTransitionSec : Entry.Config.JumpAttackApproachSec);
			float approachSec = ((preparedAttackInfo != null && preparedAttackInfo.ApproachSec > 0f) ? (preparedAttackInfo.ApproachSec * speedScale) : (num2 * speedScale));
			ExecuteGroundApproachAttack(sprite, creature2, geometry.GroundStrikeLocalPos, text, text2, isHeavy, approachSec);
			return;
		}
		goto IL_01ff;
		IL_01ff:
		if (IsSpinSlashAnim(text))
		{
			ExecuteAllEnemiesSpinSlash(creatureNode, sprite, creature2, text, isHeavy);
			return;
		}
		if (IsRangedNovaAnim(text))
		{
			ExecuteRangedNovaAttack(creatureNode, sprite, creature2, text, isHeavy);
			return;
		}
		if (IsRangedChaserShotAnim(text))
		{
			ExecuteRangedChaserShot(creatureNode, sprite, creature2, text, isHeavy);
			return;
		}
		SnapHomeImmediate(sprite);
		BattleMageAnim.PlayOneShot(sprite, text);
		ActionSfxBank.TryPlayForAnim(text, isHeavy);
		if (isHeavy)
		{
			VoiceBank.TryPlay("heavy", 1f, highPriority: true, "attack");
		}
	}

	private static Vector2 ComputeNovaTargetLocalPos(NCreature attackerNode, AnimatedSprite2D sprite, Creature target)
	{
		Vector2 homeLocalPos = GetHomeLocalPos(sprite);
		float facingSign = GetFacingSign(sprite);
		Node obj = ((sprite != null) ? ((Node)sprite).GetParent() : null);
		Node2D val = (obj as Node2D);
		if (val == null || !GodotObject.IsInstanceValid(val))
		{
			return homeLocalPos + new Vector2(560f * facingSign, -155f);
		}
		Vector2 val2 = Vector2.Zero;
		bool flag = false;
		Rect2 globalRect;
		if (target != null && target.IsAlive)
		{
			NCreature nCreature = NCombatRoom.Instance?.GetCreatureNode(target);
			if (nCreature != null && GodotObject.IsInstanceValid(nCreature))
			{
				Control hitbox = nCreature.Hitbox;
				if (hitbox != null && GodotObject.IsInstanceValid(hitbox) && hitbox.Size.X > 1f && hitbox.Size.Y > 1f)
				{
					globalRect = hitbox.GetGlobalRect();
					val2 = globalRect.GetCenter();
				}
				else
				{
					val2 = ((Control)nCreature).GlobalPosition + new Vector2(0f, -110f);
				}
				flag = true;
			}
		}
		if (!flag && NCombatRoom.Instance != null)
		{
			float num = float.MaxValue;
			float num2 = float.MinValue;
			float num3 = float.MaxValue;
			float num4 = float.MinValue;
			int num5 = 0;
			foreach (NCreature creatureNode in NCombatRoom.Instance.CreatureNodes)
			{
				if (creatureNode == null || !GodotObject.IsInstanceValid(creatureNode) || creatureNode == attackerNode)
				{
					continue;
				}
				Creature entity = creatureNode.Entity;
				if (entity != null && entity.IsAlive && !entity.IsPlayer && entity.Side != CombatSide.Player)
				{
					Control hitbox2 = creatureNode.Hitbox;
					Vector2 val3;
					if (hitbox2 == null || !GodotObject.IsInstanceValid(hitbox2) || !(hitbox2.Size.X > 1f) || !(hitbox2.Size.Y > 1f))
					{
						val3 = ((Control)creatureNode).GlobalPosition + new Vector2(0f, -110f);
					}
					else
					{
						globalRect = hitbox2.GetGlobalRect();
						val3 = globalRect.GetCenter();
					}
					Vector2 val4 = val3;
					num = MathF.Min(num, val4.X);
					num2 = MathF.Max(num2, val4.X);
					num3 = MathF.Min(num3, val4.Y);
					num4 = MathF.Max(num4, val4.Y);
					num5++;
				}
			}
			if (num5 > 0)
			{
				val2 = new Vector2((num + num2) * 0.5f, (num3 + num4) * 0.5f);
				flag = true;
			}
		}
		if (!flag)
		{
			return homeLocalPos + new Vector2(560f * facingSign, -155f);
		}
		Vector2 val5 = val.ToLocal(val2);
		Rect2 viewportRect = ((CanvasItem)sprite).GetViewportRect();
		Vector2 val6 = val.ToLocal(new Vector2(viewportRect.Position.X + 180f, viewportRect.Position.Y + 140f));
		Vector2 val7 = val.ToLocal(new Vector2(viewportRect.End.X - 180f, viewportRect.End.Y - 120f));
		float num6 = Mathf.Clamp(val5.X, MathF.Min(val6.X, val7.X), MathF.Max(val6.X, val7.X));
		float num7 = Mathf.Clamp(val5.Y, MathF.Min(val6.Y, val7.Y), MathF.Max(val6.Y, val7.Y));
		return new Vector2(num6, num7);
	}

	private static void ExecuteAllEnemiesSpinSlash(NCreature creatureNode, AnimatedSprite2D sprite, Creature target, string strikeAnim, bool isHeavy)
	{
		SnapHomeImmediate(sprite);
		long tickCount = System.Environment.TickCount64;
		if (tickCount - _lastSpinSlashBurstMs <= 750)
		{
			_spinSlashBurstIndex++;
		}
		else
		{
			_spinSlashBurstIndex = 0;
		}
		_lastSpinSlashBurstMs = tickCount;
		float speedScale = GetSpeedScale();
		bool flag = speedScale > 0.01f && speedScale < 0.99f;
		float animSpeed = (flag ? 1.38f : 1f);
		sprite.SpeedScale = animSpeed;
		BattleMageAnim.PlayOneShot(sprite, strikeAnim);
		ActionSfxBank.TryPlayForAnim(strikeAnim, isHeavy);
		if (isHeavy)
		{
			VoiceBank.TryPlay("heavy", 1f, highPriority: true, "attack");
		}
		SpriteFrames frames = sprite.SpriteFrames;
		if (frames == null || !frames.HasAnimation("27_mp_spin_slash_vfx"))
		{
			return;
		}
		Control val = NCombatRoom.Instance?.CombatVfxContainer;
		bool flag2 = val != null && GodotObject.IsInstanceValid(val);
		Node parent = ((Node)sprite).GetParent();
		Node2D val2 = (parent as Node2D);
		Node vfxHost = (Node)(flag2 ? ((object)val) : ((object)val2));
		if (vfxHost == null || !GodotObject.IsInstanceValid(vfxHost))
		{
			return;
		}
		float num = 1f;
		Control val3 = NCombatRoom.Instance?.SceneContainer;
		if (val3 != null && GodotObject.IsInstanceValid(val3) && val3.Scale.X > 0.1f)
		{
			num = Mathf.Clamp(val3.Scale.X, 0.6f, 1.4f);
		}
		List<(Vector2, float)> list = new List<(Vector2, float)>();
		if (NCombatRoom.Instance != null)
		{
			foreach (NCreature creatureNode2 in NCombatRoom.Instance.CreatureNodes)
			{
				if (creatureNode2 == null || !GodotObject.IsInstanceValid(creatureNode2) || creatureNode2 == creatureNode)
				{
					continue;
				}
				Creature entity = creatureNode2.Entity;
				if (entity != null && entity.IsAlive && !entity.IsPlayer && entity.Side != CombatSide.Player)
				{
					Control hitbox = creatureNode2.Hitbox;
					bool flag3 = hitbox != null && GodotObject.IsInstanceValid(hitbox) && hitbox.Size.X > 1f && hitbox.Size.Y > 1f;
					float item = 1f;
					Marker2D val4 = creatureNode2.Visuals?.VfxSpawnPosition;
					Vector2 item2;
					Rect2 globalRect;
					if (val4 != null && GodotObject.IsInstanceValid(val4))
					{
						item2 = ((Node2D)val4).GlobalPosition;
					}
					else if (flag3)
					{
						globalRect = hitbox.GetGlobalRect();
						item2 = globalRect.GetCenter();
					}
					else
					{
						item2 = ((Control)creatureNode2).GlobalPosition + new Vector2(0f, -110f * num);
					}
					if (flag3)
					{
						globalRect = hitbox.GetGlobalRect();
						item = Mathf.Clamp(MathF.Abs(globalRect.Size.Y) / (230f * num), 0.86f, 1.32f);
					}
					list.Add((item2, item));
				}
			}
		}
		if (list.Count == 0 && val2 != null && GodotObject.IsInstanceValid(val2))
		{
			Vector2 val5 = ComputeNovaTargetLocalPos(creatureNode, sprite, target);
			list.Add((val2.ToGlobal(val5), 1f));
		}
		else if (list.Count > 1)
		{
			float facing = GetFacingSign(sprite);
			list.Sort(((Vector2 GlobalPos, float SizeFactor) a, (Vector2 GlobalPos, float SizeFactor) b) =>
			{
				return (!(facing >= 0f)) ? b.GlobalPos.X.CompareTo(a.GlobalPos.X) : a.GlobalPos.X.CompareTo(b.GlobalPos.X);
			});
		}
		int num2 = Math.Min(_spinSlashBurstIndex, 3);
		float num3 = 1f + (float)num2 * 0.08f;
		float burstTiltRad;
		if (num2 != 0)
		{
			burstTiltRad = ((num2 % 2 == 1) ? 0.085f : (-0.085f));
		}
		else
		{
			burstTiltRad = 0f;
		}
		double num4;
		if (speedScale <= 0.01f)
		{
			num4 = 0.0;
		}
		else
		{
			num4 = (flag ? 0.055 : 0.095);
		}
		double num5;
		if (speedScale <= 0.01f)
		{
			num5 = 0.0;
		}
		else
		{
			num5 = (flag ? 0.015 : 0.024);
		}
		Vector2 baseScale = GetAbsScale() * 0.84f * num3 * (flag2 ? num : 1f);
		int burstIdx = _spinSlashBurstIndex;
		GD.Print($"[BattleMageMod] 27全体三色光环触发: hit#{burstIdx + 1}, targets={list.Count}, host={(flag2 ? "CombatVfxContainer" : "Visuals")}, camScale={num:F2}, fast={flag}");
		for (int num6 = 0; num6 < list.Count; num6++)
		{
			int targetIdx = num6;
			Vector2 targetGlobalPos = list[num6].Item1;
			float sizeFactor = list[num6].Item2;
			bool playSubSfx = num6 == 0;
			double num7 = num4 + num5 * (double)num6;
			Action action = () =>
			{
				if (GodotObject.IsInstanceValid(vfxHost))
				{
					if (playSubSfx)
					{
						ActionSfxBank.TryPlayExactOnly("27_mp_spin_slash_vfx");
					}
					AnimatedSprite2D vfx = new AnimatedSprite2D
					{
						Name = $"BattleMageSpinVortexVfx_{burstIdx}_{targetIdx}",
						SpriteFrames = frames,
						Animation = new StringName("27_mp_spin_slash_vfx"),
						Centered = true,
						Scale = baseScale * sizeFactor,
						Rotation = burstTiltRad,
						SpeedScale = animSpeed,
						ZAsRelative = false,
						ZIndex = 80,
						TextureFilter = (CanvasItem.TextureFilterEnum)2
					};
					vfx.AnimationFinished += () =>
					{
						if (GodotObject.IsInstanceValid(vfx))
						{
							((Node)vfx).QueueFree();
						}
					};
					vfxHost.AddChild(vfx, false, Node.InternalMode.Disabled);
					((Node2D)vfx).GlobalPosition = targetGlobalPos;
					vfx.Play(new StringName("27_mp_spin_slash_vfx"), 1f, false);
				}
			};
			if (num7 <= 0.01)
			{
				action();
				continue;
			}
			Tween val6 = vfxHost.CreateTween();
			val6.TweenInterval(num7);
			val6.TweenCallback(Callable.From(action));
		}
	}

	private static void ExecuteRangedNovaAttack(NCreature creatureNode, AnimatedSprite2D sprite, Creature target, string strikeAnim, bool isHeavy)
	{
		SnapHomeImmediate(sprite);
		MotionSession session = GetOrCreateSession(sprite);
		int gen = ++session.Generation;
		float speedScale = GetSpeedScale();
		bool flag = speedScale > 0.01f && speedScale < 0.99f;
		float animSpeed = (flag ? 1.4f : 1f);
		sprite.SpeedScale = animSpeed;
		BattleMageAnim.PlayOneShot(sprite, strikeAnim);
		ActionSfxBank.TryPlayForAnim(strikeAnim, isHeavy: true);
		if (isHeavy)
		{
			VoiceBank.TryPlay("heavy", 1f, highPriority: true, "attack");
		}
		SpriteFrames frames = sprite.SpriteFrames;
		if (frames == null || !frames.HasAnimation("31_mp_chaser_nova_vfx"))
		{
			return;
		}
		Node parent = ((Node)sprite).GetParent();
		Node2D visualsParent = (parent as Node2D);
		if (visualsParent == null || !GodotObject.IsInstanceValid(visualsParent))
		{
			return;
		}
		Vector2 vfxLocalPos = ComputeNovaTargetLocalPos(creatureNode, sprite, target);
		double num = (frames.HasAnimation(strikeAnim) ? Math.Max(10.0, frames.GetAnimationSpeed(new StringName(strikeAnim))) : 27.2);
		double num2 = ((speedScale <= 0.01f) ? 0.0 : (18.0 / (num * (double)animSpeed)));
		Action action = () =>
		{
			if (GodotObject.IsInstanceValid(visualsParent) && GodotObject.IsInstanceValid(sprite) && session.Generation == gen && !BattleMageAnim.IsFallen(sprite))
			{
				ActionSfxBank.TryPlayExactOnly("31_mp_chaser_nova_vfx");
				AnimatedSprite2D vfx = new AnimatedSprite2D
				{
					Name = "BattleMageNovaVfx",
					SpriteFrames = frames,
					Animation = new StringName("31_mp_chaser_nova_vfx"),
					Centered = true,
					Position = vfxLocalPos,
					Scale = GetAbsScale() * 1.08f,
					SpeedScale = animSpeed,
					ZIndex = 20,
					TextureFilter = (CanvasItem.TextureFilterEnum)2
				};
				vfx.AnimationFinished += () =>
				{
					if (GodotObject.IsInstanceValid(vfx))
					{
						((Node)vfx).QueueFree();
					}
				};
				((Node)visualsParent).AddChild(vfx, false, Node.InternalMode.Disabled);
				vfx.Play(new StringName("31_mp_chaser_nova_vfx"), 1f, false);
			}
		};
		if (num2 <= 0.01)
		{
			action();
			return;
		}
		Tween val = ((Node)sprite).CreateTween();
		session.ActiveTween = val;
		val.TweenInterval(num2);
		val.TweenCallback(Callable.From(action));
	}

	private static void ExecuteRangedChaserShot(NCreature creatureNode, AnimatedSprite2D sprite, Creature target, string strikeAnim, bool isHeavy)
	{
		SnapHomeImmediate(sprite);
		MotionSession session = GetOrCreateSession(sprite);
		int gen = ++session.Generation;
		float speedScale = GetSpeedScale();
		bool flag = speedScale > 0.01f && speedScale < 0.99f;
		float animSpeed = (flag ? 1.4f : 1f);
		sprite.SpeedScale = animSpeed;
		BattleMageAnim.PlayOneShot(sprite, strikeAnim);
		ActionSfxBank.TryPlayForAnim(strikeAnim, isHeavy);
		if (isHeavy)
		{
			VoiceBank.TryPlay("heavy", 1f, highPriority: true, "attack");
		}
		SpriteFrames frames = sprite.SpriteFrames;
		if (frames == null || !frames.HasAnimation("29_mp_chaser_shot_vfx"))
		{
			return;
		}
		Node parent = ((Node)sprite).GetParent();
		Node2D visualsParent = (parent as Node2D);
		if (visualsParent == null || !GodotObject.IsInstanceValid(visualsParent))
		{
			return;
		}
		Vector2 homeLocalPos = GetHomeLocalPos(sprite);
		float facingSign = GetFacingSign(sprite);
		Vector2 absScale = GetAbsScale();
		Vector2 launchLocalPos = homeLocalPos + new Vector2(85f * facingSign, -179f) * absScale.X;
		Vector2 targetLocalPos = ComputeNovaTargetLocalPos(creatureNode, sprite, target);
		double num = (frames.HasAnimation(strikeAnim) ? Math.Max(10.0, frames.GetAnimationSpeed(new StringName(strikeAnim))) : 23.6);
		double num2 = ((speedScale <= 0.01f) ? 0.0 : (12.0 / (num * (double)animSpeed)));
		double flightSec;
		if (speedScale <= 0.01f)
		{
			flightSec = 0.05;
		}
		else
		{
			flightSec = (flag ? 0.16 : 0.25);
		}
		Action action = () =>
		{
			if (GodotObject.IsInstanceValid(visualsParent) && GodotObject.IsInstanceValid(sprite) && session.Generation == gen && !BattleMageAnim.IsFallen(sprite))
			{
				Vector2 val2 = targetLocalPos - launchLocalPos;
				float num3 = val2.Angle();
				float num4 = ((MathF.Abs(num3) > MathF.PI / 2f) ? (-1f) : 1f);
				AnimatedSprite2D meteor = new AnimatedSprite2D
				{
					Name = "BattleMageChaserMeteor",
					SpriteFrames = frames,
					Animation = new StringName("29_mp_chaser_shot_vfx"),
					Centered = false,
					Offset = SpriteBank.MeteorPivotOffset,
					Position = launchLocalPos,
					Rotation = num3,
					Scale = new Vector2(absScale.X * 1.05f, absScale.Y * 1.05f * num4),
					SpeedScale = animSpeed,
					ZIndex = 20,
					TextureFilter = (CanvasItem.TextureFilterEnum)2
				};
				((Node)visualsParent).AddChild(meteor, false, Node.InternalMode.Disabled);
				meteor.Play(new StringName("29_mp_chaser_shot_vfx"), 1f, false);
				Tween val3 = ((Node)meteor).CreateTween();
				val3.TweenProperty(meteor, "position", targetLocalPos, flightSec).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.In);
				val3.Finished += () =>
				{
					if (GodotObject.IsInstanceValid(meteor))
					{
						((Node)meteor).QueueFree();
					}
					ActionSfxBank.TryPlayExactOnly("29_mp_chaser_shot_impact");
					if (GodotObject.IsInstanceValid(visualsParent) && frames.HasAnimation("31_mp_chaser_nova_vfx"))
					{
						AnimatedSprite2D impact = new AnimatedSprite2D
						{
							Name = "BattleMageChaserImpact",
							SpriteFrames = frames,
							Animation = new StringName("31_mp_chaser_nova_vfx"),
							Centered = true,
							Position = targetLocalPos,
							Scale = absScale * 0.56f,
							SpeedScale = animSpeed * 1.45f,
							Modulate = new Color(1.18f, 1.05f, 1.25f, 1f),
							ZIndex = 21,
							TextureFilter = (CanvasItem.TextureFilterEnum)2
						};
						impact.AnimationFinished += () =>
						{
							if (GodotObject.IsInstanceValid(impact))
							{
								((Node)impact).QueueFree();
							}
						};
						((Node)visualsParent).AddChild(impact, false, Node.InternalMode.Disabled);
						impact.Play(new StringName("31_mp_chaser_nova_vfx"), 1f, false);
					}
				};
			}
		};
		if (num2 <= 0.01)
		{
			action();
			return;
		}
		Tween val = ((Node)sprite).CreateTween();
		session.ActiveTween = val;
		val.TweenInterval(num2);
		val.TweenCallback(Callable.From(action));
	}

	private static void ExecuteDirectAerialDive(AnimatedSprite2D sprite, Creature target, Vector2 strikeLocalPos, string strikeAnim, bool isHeavy)
	{
		MotionSession session = GetOrCreateSession(sprite);
		KillTween(session);
		int gen = ++session.Generation;
		session.Phase = MotionPhase.Striking;
		session.CurrentTarget = target;
		session.CurrentStrikeLocalPos = strikeLocalPos;
		session.PendingStrikeAnim = strikeAnim;
		session.PendingHeavyVoice = isHeavy;
		((CanvasItem)sprite).ZIndex = 1;
		((CanvasItem)sprite).Modulate = Colors.White;
		((Node2D)sprite).Scale = GetOrientedScale(sprite);
		float speedScale = GetSpeedScale();
		bool fastMode = speedScale < 0.99f;
		float num = (fastMode ? 0.42f : 1f);
		sprite.SpeedScale = (fastMode ? (1f / num) : 1f);
		BattleMageAnim.PlayOneShot(sprite, strikeAnim);
		ActionSfxBank.TryPlayForAnim(strikeAnim, isHeavy: true);
		if (isHeavy)
		{
			VoiceBank.TryPlay("heavy", 1f, highPriority: true, "attack");
		}
		double num2 = ((sprite.SpriteFrames != null && sprite.SpriteFrames.HasAnimation(strikeAnim)) ? Math.Max(8.0, sprite.SpriteFrames.GetAnimationSpeed(new StringName(strikeAnim))) : 16.8);
		double num3 = 1.0 / num2 * (double)num;
		double num4 = num3 * 2.0;
		double num5 = num3 * 5.5;
		double num6 = num3 * 3.0;
		Vector2 position = ((Node2D)sprite).Position;
		float num7 = Mathf.Lerp(position.X, strikeLocalPos.X, 0.46f);
		float num8 = MathF.Min(position.Y, strikeLocalPos.Y) - 58f;
		Tween val = ((Node)sprite).CreateTween();
		session.ActiveTween = val;
		val.SetParallel(false);
		val.TweenInterval(num4);
		val.TweenProperty(sprite, "position:x", num7, num5).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		val.TweenProperty(sprite, "position:x", strikeLocalPos.X, num6).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.In);
		Tween val2 = ((Node)sprite).CreateTween();
		session.ActiveArcTween = val2;
		val2.SetParallel(false);
		val2.TweenInterval(num4);
		val2.TweenProperty(sprite, "position:y", num8, num5).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		val2.TweenProperty(sprite, "position:y", strikeLocalPos.Y, num6).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.In);
		val.Finished += () =>
		{
			if (GodotObject.IsInstanceValid(sprite) && session.Generation == gen && !BattleMageAnim.IsFallen(sprite))
			{
				((Node2D)sprite).Position = strikeLocalPos;
				sprite.SpeedScale = (fastMode ? 1.35f : 1f);
			}
		};
	}

	private static void ExecuteOverheadTeleportSlam(AnimatedSprite2D sprite, Creature target, StrikeGeometry geom, string strikeAnim, bool isHeavy)
	{
		MotionSession session = GetOrCreateSession(sprite);
		KillTween(session);
		int gen = ++session.Generation;
		Vector2 strikeLocalPos = geom.GroundStrikeLocalPos;
		Vector2 overheadPos = geom.OverheadTeleportLocalPos;
		session.Phase = MotionPhase.Striking;
		session.CurrentTarget = target;
		session.CurrentStrikeLocalPos = strikeLocalPos;
		session.PendingStrikeAnim = strikeAnim;
		session.PendingHeavyVoice = isHeavy;
		((CanvasItem)sprite).ZIndex = 1;
		((CanvasItem)sprite).Modulate = Colors.White;
		Vector2 baseScale = GetOrientedScale(sprite);
		((Node2D)sprite).Scale = baseScale;
		float speedScale = GetSpeedScale();
		bool fastMode = speedScale < 0.99f;
		float num = (fastMode ? 0.48f : 1f);
		float slamAnimSpeed = (fastMode ? (1f / num) : 1f);
		double num2 = ((sprite.SpriteFrames != null && sprite.SpriteFrames.HasAnimation(strikeAnim)) ? Math.Max(8.0, sprite.SpriteFrames.GetAnimationSpeed(new StringName(strikeAnim))) : 16.8);
		double num3 = 1.0 / num2 * (double)num;
		double num4 = 0.055 * (double)num;
		double num5 = 0.045 * (double)num;
		double num6 = num3 * 5.0;
		double num7 = num3 * 2.0;
		sprite.Stop();
		sprite.SpeedScale = slamAnimSpeed;
		if (sprite.SpriteFrames != null && sprite.SpriteFrames.HasAnimation(strikeAnim))
		{
			sprite.Animation = new StringName(strikeAnim);
			sprite.Frame = 0;
			sprite.FrameProgress = 0f;
		}
		Tween val = ((Node)sprite).CreateTween();
		session.ActiveTween = val;
		val.SetParallel(false);
		val.TweenProperty(sprite, "scale", new Vector2(baseScale.X * 0.66f, baseScale.Y * 1.28f), num4).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.In);
		val.TweenCallback(Callable.From((Action)(() =>
		{
			if (GodotObject.IsInstanceValid(sprite) && session.Generation == gen && !BattleMageAnim.IsFallen(sprite))
			{
				((Node2D)sprite).Position = overheadPos;
				((Node2D)sprite).Scale = new Vector2(baseScale.X * 1.18f, baseScale.Y * 0.84f);
				((CanvasItem)sprite).Modulate = new Color(1.65f, 1.5f, 1.15f, 1f);
				sprite.SpeedScale = slamAnimSpeed;
				BattleMageAnim.PlayOneShotFromFrame(sprite, strikeAnim, 2);
				ActionSfxBank.TryPlayForAnim(strikeAnim, isHeavy: true);
				if (isHeavy)
				{
					VoiceBank.TryPlay("heavy", 1f, highPriority: true, "attack");
				}
			}
		})));
		val.TweenProperty(sprite, "position:y", overheadPos.Y - 22f, num6).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		val.TweenProperty(sprite, "position:y", strikeLocalPos.Y, num7).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.In);
		val.TweenCallback(Callable.From((Action)(() =>
		{
			if (GodotObject.IsInstanceValid(sprite) && session.Generation == gen && !BattleMageAnim.IsFallen(sprite))
			{
				((Node2D)sprite).Position = strikeLocalPos;
				((Node2D)sprite).Scale = GetOrientedScale(sprite);
				((CanvasItem)sprite).Modulate = Colors.White;
				sprite.SpeedScale = (fastMode ? 1.35f : 1f);
			}
		})));
		Tween val2 = ((Node)sprite).CreateTween();
		session.ActiveFlashTween = val2;
		val2.SetParallel(false);
		val2.TweenProperty(sprite, "modulate", new Color(1.85f, 1.65f, 1.15f, 0.18f), num4).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.In);
		val2.TweenProperty(sprite, "modulate", Colors.White, num5).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
		Tween val3 = ((Node)sprite).CreateTween();
		session.ActiveArcTween = val3;
		val3.SetParallel(false);
		val3.TweenInterval(num4);
		val3.TweenProperty(sprite, "scale", baseScale, num5).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
	}

	private static void ExecuteFaceTeleportAttack(AnimatedSprite2D sprite, Creature target, Vector2 strikeLocalPos, string strikeAnim, bool isHeavy)
	{
		MotionSession session = GetOrCreateSession(sprite);
		KillTween(session);
		int gen = ++session.Generation;
		session.Phase = MotionPhase.Striking;
		session.CurrentTarget = target;
		session.CurrentStrikeLocalPos = strikeLocalPos;
		session.PendingStrikeAnim = strikeAnim;
		session.PendingHeavyVoice = isHeavy;
		((CanvasItem)sprite).ZIndex = 1;
		((CanvasItem)sprite).Modulate = Colors.White;
		Vector2 baseScale = GetOrientedScale(sprite);
		((Node2D)sprite).Scale = baseScale;
		bool flag = GetSpeedScale() < 0.99f;
		float num = (flag ? 0.55f : 1f);
		float animSpeed = (flag ? 1.35f : 1f);
		double num2 = 0.05 * (double)num;
		double num3 = 0.045 * (double)num;
		sprite.Stop();
		sprite.SpeedScale = animSpeed;
		Tween val = ((Node)sprite).CreateTween();
		session.ActiveTween = val;
		val.SetParallel(false);
		val.TweenProperty(sprite, "scale", new Vector2(baseScale.X * 1.32f, baseScale.Y * 0.72f), num2).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.In);
		val.TweenCallback(Callable.From((Action)(() =>
		{
			if (GodotObject.IsInstanceValid(sprite) && session.Generation == gen && !BattleMageAnim.IsFallen(sprite))
			{
				((Node2D)sprite).Position = strikeLocalPos;
				((Node2D)sprite).Scale = new Vector2(baseScale.X * 0.8f, baseScale.Y * 1.18f);
				((CanvasItem)sprite).Modulate = new Color(1.75f, 1.55f, 1.15f, 1f);
				sprite.SpeedScale = animSpeed;
				BattleMageAnim.PlayOneShot(sprite, strikeAnim);
				ActionSfxBank.TryPlayForAnim(strikeAnim, isHeavy: true);
				if (isHeavy)
				{
					VoiceBank.TryPlay("heavy", 1f, highPriority: true, "attack");
				}
			}
		})));
		Tween val2 = ((Node)sprite).CreateTween();
		session.ActiveFlashTween = val2;
		val2.SetParallel(false);
		val2.TweenProperty(sprite, "modulate", new Color(1.85f, 1.65f, 1.15f, 0.16f), num2).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.In);
		val2.TweenProperty(sprite, "modulate", Colors.White, num3).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
		Tween val3 = ((Node)sprite).CreateTween();
		session.ActiveArcTween = val3;
		val3.SetParallel(false);
		val3.TweenInterval(num2);
		val3.TweenProperty(sprite, "scale", baseScale, num3).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
	}

	private static void ExecuteGroundApproachAttack(AnimatedSprite2D sprite, Creature target, Vector2 strikeLocalPos, string strikeAnim, string approachAnim, bool isHeavy, float approachSec)
	{
		MotionSession session = GetOrCreateSession(sprite);
		KillTween(session);
		int gen = ++session.Generation;
		session.CurrentTarget = target;
		session.CurrentStrikeLocalPos = strikeLocalPos;
		session.PendingStrikeAnim = strikeAnim;
		session.PendingHeavyVoice = isHeavy;
		((CanvasItem)sprite).ZIndex = 1;
		((CanvasItem)sprite).Modulate = Colors.White;
		((Node2D)sprite).Scale = GetOrientedScale(sprite);
		sprite.SpeedScale = 1f;
		Vector2 position = ((Node2D)sprite).Position;
		float num = position.DistanceTo(strikeLocalPos);
		if (num < 60f || approachSec <= 0.02f)
		{
			if (num > 2f)
			{
				Tween val = ((Node)sprite).CreateTween();
				session.ActiveTween = val;
				val.TweenProperty(sprite, "position", strikeLocalPos, 0.045).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
			}
			BeginStrikePhase(sprite, session, gen);
			return;
		}
		session.Phase = MotionPhase.Approaching;
		if (!string.IsNullOrEmpty(approachAnim) && sprite.SpriteFrames != null && sprite.SpriteFrames.HasAnimation(approachAnim))
		{
			BattleMageAnim.PlayOneShot(sprite, approachAnim);
			ActionSfxBank.TryPlayExactOnly(approachAnim);
		}
		bool flag = string.Equals(approachAnim, "53_vault_forward", StringComparison.OrdinalIgnoreCase);
		Vector2 position2 = ((Node2D)sprite).Position;
		float num2 = (flag ? 26f : 14f);
		float num3 = MathF.Min(position2.Y, strikeLocalPos.Y) - num2;
		double num4 = Mathf.Clamp(approachSec, 0.07f, 0.55f);
		double num5 = num4 * 0.48;
		double num6 = num4 - num5;
		Tween val2 = ((Node)sprite).CreateTween();
		session.ActiveTween = val2;
		val2.TweenProperty(sprite, "position:x", strikeLocalPos.X, num4).SetTrans((Tween.TransitionType)(flag ? 1 : 7)).SetEase(Tween.EaseType.Out);
		Tween val3 = ((Node)sprite).CreateTween();
		session.ActiveArcTween = val3;
		val3.TweenProperty(sprite, "position:y", num3, num5).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		val3.TweenProperty(sprite, "position:y", strikeLocalPos.Y, num6).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
		val2.Finished += () =>
		{
			if (GodotObject.IsInstanceValid(sprite) && session.Generation == gen && !BattleMageAnim.IsFallen(sprite))
			{
				((Node2D)sprite).Position = strikeLocalPos;
				BeginStrikePhase(sprite, session, gen);
			}
		};
	}

	private static void BeginStrikePhase(AnimatedSprite2D sprite, MotionSession session, int gen)
	{
		if (GodotObject.IsInstanceValid(sprite) && session.Generation == gen && !BattleMageAnim.IsFallen(sprite))
		{
			session.Phase = MotionPhase.Striking;
			sprite.SpeedScale = 1f;
			string pendingStrikeAnim = session.PendingStrikeAnim;
			BattleMageAnim.PlayOneShot(sprite, pendingStrikeAnim);
			ActionSfxBank.TryPlayForAnim(pendingStrikeAnim, session.PendingHeavyVoice);
			if (session.PendingHeavyVoice)
			{
				VoiceBank.TryPlay("heavy", 1f, highPriority: true, "attack");
			}
		}
	}

	internal static bool OnAnimationFinished(AnimatedSprite2D sprite)
	{
		if (sprite == null || !GodotObject.IsInstanceValid(sprite))
		{
			return false;
		}
		ulong instanceId = ((GodotObject)sprite).GetInstanceId();
		if (!Sessions.TryGetValue(instanceId, out var value))
		{
			return false;
		}
		if (value.Phase == MotionPhase.Approaching)
		{
			return true;
		}
		if (value.Phase == MotionPhase.Striking)
		{
			BeginRetreatPhase(sprite, value);
			return true;
		}
		if (value.Phase == MotionPhase.Retreating)
		{
			return true;
		}
		return false;
	}

	private static void BeginRetreatPhase(AnimatedSprite2D sprite, MotionSession session)
	{
		KillTween(session);
		int gen = ++session.Generation;
		session.Phase = MotionPhase.Retreating;
		session.CurrentTarget = null;
		sprite.SpeedScale = 1f;
		((Node2D)sprite).Scale = GetOrientedScale(sprite);
		((CanvasItem)sprite).Modulate = Colors.White;
		Vector2 homeLocalPos = GetHomeLocalPos(sprite);
		float speedScale = GetSpeedScale();
		Vector2 position = ((Node2D)sprite).Position;
		float num = position.DistanceTo(homeLocalPos);
		if (speedScale <= 0.01f || num < 12f)
		{
			FinishHomeReset(sprite, session);
			return;
		}
		string text = PickRetreatAnim(sprite.SpriteFrames);
		bool flag = string.Equals(text, "54_vault_backward", StringComparison.OrdinalIgnoreCase);
		if (!string.IsNullOrEmpty(text))
		{
			BattleMageAnim.PlayOneShot(sprite, text);
			ActionSfxBank.TryPlayExactOnly(text);
		}
		else
		{
			BattleMageAnim.PlayIdle(sprite);
		}
		Vector2 position2 = ((Node2D)sprite).Position;
		double num2 = Mathf.Clamp((flag ? Entry.Config.VaultRetreatSec : Entry.Config.JumpAttackRetreatSec) * speedScale, 0.1f, 0.85f);
		double num3 = num2 * 0.46;
		double num4 = num2 - num3;
		float num5 = MathF.Min(position2.Y, homeLocalPos.Y) - (flag ? 24f : 46f);
		Tween val = ((Node)sprite).CreateTween();
		session.ActiveTween = val;
		val.TweenProperty(sprite, "position:x", homeLocalPos.X, num2).SetTrans((Tween.TransitionType)(flag ? 1 : 7)).SetEase(Tween.EaseType.Out);
		Tween val2 = ((Node)sprite).CreateTween();
		session.ActiveArcTween = val2;
		val2.TweenProperty(sprite, "position:y", num5, num3).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		val2.TweenProperty(sprite, "position:y", homeLocalPos.Y, num4).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.In);
		val.Finished += () =>
		{
			if (GodotObject.IsInstanceValid(sprite) && session.Generation == gen && !BattleMageAnim.IsFallen(sprite))
			{
				FinishHomeReset(sprite, session);
			}
		};
	}

	private static void FinishHomeReset(AnimatedSprite2D sprite, MotionSession session)
	{
		KillTween(session);
		session.Phase = MotionPhase.IdleHome;
		session.CurrentTarget = null;
		((Node2D)sprite).Position = GetHomeLocalPos(sprite);
		((Node2D)sprite).Scale = GetOrientedScale(sprite);
		sprite.SpeedScale = 1f;
		((CanvasItem)sprite).ZIndex = 0;
		((CanvasItem)sprite).Modulate = Colors.White;
		BattleMageAnim.PlayIdle(sprite);
	}

	internal static void SnapHomeImmediate(AnimatedSprite2D sprite)
	{
		if (sprite != null && GodotObject.IsInstanceValid(sprite))
		{
			ulong instanceId = ((GodotObject)sprite).GetInstanceId();
			if (Sessions.TryGetValue(instanceId, out var value))
			{
				KillTween(value);
				value.Generation++;
				value.Phase = MotionPhase.IdleHome;
				value.CurrentTarget = null;
			}
			((Node2D)sprite).Position = GetHomeLocalPos(sprite);
			((Node2D)sprite).Scale = GetOrientedScale(sprite);
			sprite.SpeedScale = 1f;
			((CanvasItem)sprite).ZIndex = 0;
			((CanvasItem)sprite).Modulate = Colors.White;
		}
	}

	internal static void PlayGuardBlock(NCreature creatureNode)
	{
		AnimatedSprite2D sprite = BattleMageAnim.GetSprite(creatureNode);
		if (sprite == null || BattleMageAnim.IsFallen(sprite))
		{
			return;
		}
		SnapHomeImmediate(sprite);
		BattleMageAnim.PlayOneShot(sprite, "40_guard_stand");
		MotionSession session = GetOrCreateSession(sprite);
		KillTween(session);
		int gen = ++session.Generation;
		Vector2 home = GetHomeLocalPos(sprite);
		float facingSign = GetFacingSign(sprite);
		((CanvasItem)sprite).Modulate = new Color(0.88f, 1.08f, 1.25f, 1f);
		Tween val = ((Node)sprite).CreateTween();
		session.ActiveTween = val;
		val.SetParallel(false);
		val.TweenProperty(sprite, "position:x", home.X - 11f * facingSign, 0.045).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.Out);
		val.TweenProperty(sprite, "position:x", home.X, 0.095).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		Tween val2 = ((Node)sprite).CreateTween();
		session.ActiveFlashTween = val2;
		val2.TweenProperty(sprite, "modulate", Colors.White, 0.11).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		val.Finished += () =>
		{
			if (GodotObject.IsInstanceValid(sprite) && session.Generation == gen)
			{
				((Node2D)sprite).Position = home;
				((CanvasItem)sprite).Modulate = Colors.White;
			}
		};
		if (Entry.Config.GuardBlockPlayVoice)
		{
			VoiceBank.TryPlay("hurt");
		}
	}

	internal static void PlayTrueHurt(AnimatedSprite2D sprite)
	{
		if (sprite != null && GodotObject.IsInstanceValid(sprite) && !BattleMageAnim.IsFallen(sprite))
		{
			SnapHomeImmediate(sprite);
			string animName = ((sprite.SpriteFrames != null && sprite.SpriteFrames.HasAnimation("41_hurt_hit")) ? "41_hurt_hit" : "40_guard_stand");
			BattleMageAnim.PlayOneShot(sprite, animName);
			ActionSfxBank.TryPlayExactOnly("41_hurt_hit");
			VoiceBank.TryPlay("hurt");
		}
	}
}
