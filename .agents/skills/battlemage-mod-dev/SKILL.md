---
name: battlemage-mod-dev
description: Development, maintenance, debugging, and Workshop compliance workflow for the Slay the Spire 2 BattleMageMod C#/Godot character mod built on STS2-RitsuLib. Trigger when modifying BattleMageMod cards, orbs, powers, relics, potions, pools, localization JSONs, sprite/animation layers, or auditing mod builds and blueprint diffs.
---

# BattleMageMod 开发与维护规范

适用于《杀戮尖塔2》独立角色 MOD `BattleMageMod`（基于 `STS2-RitsuLib`）。仅记录低频变动的架构机制、SOP 与踩坑结论；单卡实时数值一律以最新蓝图与源码为准。

## 1. 触发场景

在以下任务中启用本规范：

- 调整卡牌 / 炫纹 / 能力 / 遗物数值、词条、机制或双语文案
- 新增或删除卡牌、Token 衍生牌、能力（Power）或卡池条目
- 排查引擎钩子时序、临时属性回收、关键词失效、伤害预览副作用等 Bug
- 执行构建编译、本地化校验、创意工坊合规审查
- 接入新动作表现层（`.pck` / `res://` / 皮肤切换 / 变身特效）

## 2. 核心目录映射与固定技术栈

### 固定技术栈

- **游戏 / 引擎版本**：Slay the Spire 2（`min_game_version`: `v0.108.0`），Godot `4.5.1`（`Godot.NET.Sdk/4.5.1`）
- **语言与运行时**：`.NET 9.0`（`net9.0`），C# `14.0`（已移除 `AllowUnsafeBlocks`，保持无 `unsafe`）
- **核心依赖**：`STS2-RitsuLib`（`v0.6.16`）、`0Harmony.dll`、`sts2.dll`
- **清单声明**：`BattleMageMod.json`（`"has_pck": true`，`"has_dll": true`，`"affects_gameplay": true`）
- **仓库地址**：`https://github.com/3wb666/BattleMageMod`

### 核心目录映射

| 路径 | 用途 |
| :--- | :--- |
| `BattleMageMod.json` | Mod 清单与依赖声明（后续新增扩展包用 `extra_pcks`） |
| `BattleMageMod.csproj` | 构建配置、依赖引用与打包目标（不含 `AllowUnsafeBlocks`） |
| `MainFile.cs` | Mod 入口 |
| `BattleMageModCode/Character/` | 角色定义与初始档案（`BattleMageCharacter.cs`） |
| `BattleMageModCode/Registration/` | RitsuLib 内容注册入口（`BattleMageContentRegistration.cs`） |
| `BattleMageModCode/Pools/` | 卡池注册（`BattleMageCardPool.cs`） |
| `BattleMageModCode/Cards/` | 卡牌实现（含 `BattleMageCard.cs` 基类、各批次卡牌、`Batch5TokenCards.cs` 等） |
| `BattleMageModCode/Orbs/` | 炫纹基类与五系实现（`BattleMageChaserOrb.cs`、`ChaserOrbs.cs`） |
| `BattleMageModCode/Powers/` | 能力 / Buff / Debuff 与内部追踪器 |
| `BattleMageModCode/Relics/` | 遗物基类与实现（`BattleMageRelic.cs`、`BattleGloves.cs`、`NiuBattleGloves.cs`） |
| `BattleMageModCode/Potions/` | 专属药水 |
| `BattleMageModCode/Services/` | 跨卡共享服务与战斗追踪（`BattleMageCombatTracker.cs`、`BattleMageChaserService.cs`、`DisregardAllService.cs`） |
| `BattleMageModCode/Presentation/` | 动画、音频与 UI 加载层（`SpriteBank.cs`、`UiAssetBank.cs`、`ActionSfxBank.cs`、`VoiceBank.cs`） |
| `BattleMageMod/localization/zhs/` | 简中文本（`cards.json`、`powers.json`、`orbs.json`） |
| `BattleMageMod/localization/eng/` | 英文文本（与 `zhs` 键集合严格对称） |
| `frames/` `ui/` `sfx/` `voices/` `config.json` | 外部散文件素材（**计划在接入新表现层时统一迁入 `.pck` + `res://`**） |

## 3. 核心运转与注册链路

### 基类与注册入口

- **普通/罕见/稀有/基础卡牌**：继承 `BattleMageCard`，手动注册进 `BattleMageCardPool.cs`。
- **衍生牌 / Token**：继承 `BattleMageTokenCard`，由 `BattleMageContentRegistration.Register` 自动注册进 `TokenCardPool`，**不要混入 `BattleMageCardPool`**。
- **炫纹（Orbs）**：继承 `BattleMageChaserOrb`。统一通过 `DealChaserSingleDamage` / `DealChaserAoeDamage` 出口结算伤害与后置效果（确保《属性狂暴》等逐枚触发，并正确维护 `BattleMageChaserService.IsDealingChaserDamage` 标记）。
- **遗物（Relics）**：继承 `BattleMageRelic`，共享 `AfterCombatEnd` 等通用生命周期兜底。
- **能力（Powers）**：继承对应 Power 基类；内部追踪类（如临时集中衰减）设 `IsVisibleInternal => false`。

### 动态变量与本地化 Key 映射

- 动态数值通过 `CanonicalVars` 声明（如 `DamageVar`、`BlockVar` 等），升级变动写在 `OnUpgrade()` 中。
- 本地化 Key 前缀由 RitsuLib `NormalizePublicStem` 根据类名自动归一化生成（如 `BATTLEMAGEMOD_<SNAKE_CASE_NAME>`），与 JSON 键严格一一对应。
- 本地化文件必须保持 **CRLF 行尾、无 BOM**，`zhs/` 与 `eng/` 的 `cards.json`、`powers.json`、`orbs.json` 键集合完全对称。

### 跨卡状态追踪约定

- **战斗级计数 / 标记**：统一放在 `BattleMageCombatTracker.CombatStats`，每回合重置放 `ResetTurn`；**不同语义的标记必须独立字段**，避免互相污染（如 `TurnHitCount` 仅用于累计命中，`ChaserLauncherReady` 专用于《炫纹发射》门控）。
- **临时属性回收**：
  - 按属性分字段独立追踪（力量 / 敏捷 / 集中互不干扰）。
  - 回收前必须用 `Math.Min(到期额度, Math.Max(0, currentAmount))` 做防倒扣钳制。
  - 若存在外部提前消耗某属性的卡牌（如《炫纹强压》清空集中），必须同步抵扣待回收队列中的对应额度。
- **临时最大生命值变动**：以 `Player` 为 key（`ConditionalWeakTable<Player, ...>`）追踪，并在遗物和卡牌的 `AfterCombatEnd` 中双保险幂等还原。

## 4. SOP 与硬性约束

### 常见变更操作清单

| 操作类型 | 必须同步修改的位置 |
| :--- | :--- |
| **调数值 / 改时机** | 对应 `.cs` 实现（加注释注明需求编号与变更） + `zhs/` 与 `eng/` 对应 JSON 文案 |
| **改描述** | `localization/zhs/*.json` 与 `localization/eng/*.json` 同步修改（禁止手写自动渲染关键词） |
| **加新卡** | 对应批次 `Cards/*.cs`（+ 必要 `Powers/*.cs` / `Services/*.cs`） → 非衍生牌注册 `BattleMageCardPool.cs` → 补齐 `zhs/eng` 的 `cards.json`（+ `powers.json`） |
| **删卡** | 移除卡牌类 → 从 `BattleMageCardPool.cs` 移除 → 检索清理 `Services/`、`Relics/`、`Cards/` 中的引用 → 同步删除 `zhs/eng` 对应键 |

### 硬性红线（关键词 / 命名 / 创意工坊合规）

1. **关键词硬规则**：
   - 无条件静态关键词 → `CanonicalKeywords => [CardKeyword.Retain]` 等常量。
   - 随升级/状态变化的关键词 → **只能在 `OnUpgrade()` 中调用 `AddKeyword(...)` / 运行时 `RemoveKeyword(...)`**，**严禁**在 `CanonicalKeywords` 里写 `IsUpgraded ? ... : ...`。
   - 卡面描述**严禁手写**「保留 / 消耗 / 不可打出 / 固有 / 虚无 / 永久」等词条（引擎自动从 `Keywords` 渲染到 `beforeDescription` / `afterDescription`）。
2. **注释规范**：每次按蓝图修改代码时，在修改行上方注明蓝图版本号、编号、卡牌名及改动摘要（防止后续回退或误判）。
3. **创意工坊合规红线**：
   - 禁用 P/Invoke（`DllImport`/`LibraryImport`）、`Assembly.LoadFrom`、`ProjectSettings.LoadResourcePack`、`DynamicMethod`、`Roslyn`、`Process.Start` 及代码混淆。
   - 禁用 `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`。
   - 代码中**严禁硬编码本地绝对路径**（如 `J:\...`）。
   - 后续新表现层完成后，须将散文件素材迁入 `.pck`（`res://` + `ResourceLoader` / `DirAccess`），存档/配置迁移至 `ModStorage` API，避免全局 `System.IO` 读写。
4. **动画与换色规范（规划锁定）**：
   - Godot 原生不支持直接播放 GIF/APNG/动态 WebP；角色动画统一使用切分/图集 PNG 序列帧。
   - 每帧需保留足够透明边距以防发光描边被裁边；运行时只加载当前选中皮肤的常态帧，觉醒帧按需加载、退出/退变身及时释放（显存常驻严格 `≤ 2` 套）。

### 编译与自检标准

```powershell
dotnet build 'BattleMageMod.csproj' -t:Rebuild -v m --nologo
```

- **通过标准**：`exit=0`，**`errors=0`**，警告数不高于基线（仅允许既有 CS86xx 可空性警告，**0 新增**）。
- **本地化校验**：`zhs` 与 `eng` 下 6 个 JSON 全部可解析、键集合完全对称、无重复键、CRLF 行尾且无 BOM。
- **关键词残留校验**：检索 `localization/{zhs,eng}` 确认无 `[gold]保留[/gold]`、`[gold]Retain[/gold]`、`[gold]不可打出[/gold]`、`[gold]Unplayable[/gold]` 等手写重复词条。

## 5. 踩坑清单与代码样例

### 高频踩坑清单

1. **条件式 `CanonicalKeywords` 必然失效**：`CardModel` 的 `_keywords` 是只求值一次、永不失效的惰性缓存；卡牌实例化（`ToMutable()` → `DeepCloneFields()`）直接冻结复制未升级原型的关键词，导致 `IsUpgraded ? [Retain] : []` 永远为 `false`。
2. **描述文本手写关键词导致重复显示**：`Retain`/`Innate`/`Unplayable`/`Ethereal`/`Sly` 会自动插入描述顶部，`Exhaust`/`Eternal` 自动插入底部；手写会渲染两次。
3. **`ModifyDamageMultiplicative` 写入副作用导致卡死**：该钩子在意图/伤害预览阶段也可能被调用；在此处写实例拦截标记会让标记提前锁死而后续无法触发。必须保持 `ModifyDamageMultiplicative` 为纯函数，把弃牌/抽牌等副作用移到真实受击钩子（并注意在 `BeforeDamageReceived` 移牌与 `ModifyDamageMultiplicative` 检查 `PileType.Hand` 之间的执行顺序）。
4. **`CardCmd.AutoPlay` 不自动扣能量**：`CardCmd.AutoPlay` 内部 `EnergySpent = 0`。需要耗能的自动打出牌必须在触发前显式调用 `PlayerCmd.LoseEnergy(Math.Min(cost, currentEnergy), Owner)`。
5. **共享计数器被误扣**：《炫纹发射》若直接复用并判断 `TurnHitCount > 0`，会导致单次命中后本回合无限打出；若直接扣减 `TurnHitCount`，又会破坏其他依赖累计命中的牌。必须使用独立门控标记 `ChaserLauncherReady`。
6. **提前清空属性导致临时增益倒扣成负数**：《斗神意志》或《炫纹集中》与《炫纹强压》（清空 `FocusPower`）叠加时，必须分属性追踪、联动抵扣，并在回收前做 `Math.Min(expired, current)` 钳制。
7. **临时生命上限漏还原**：若仅在卡牌出牌/消耗钩子里恢复 `MaxHp`，未打出的手牌在战斗结束时不会还原。必须以 `Player` 为 key 追踪，并在 `AfterCombatEnd` 幂等返还。
8. **WebP 只省 `.pck` 磁盘体积，不省 GPU 显存**：WebP 解码后在显存里仍是完整 RGBA8；真正降显存靠**逐帧裁透明白边打图集 + 两级按需加载/及时释放**。
9. **延时标记误推迟一回合**：给敌人挂「下回合开始结算」的 Debuff 时，不要多加首次跳过标记（如多余的 `_armed`），否则玩家回合挂上的效果会被延后整整一轮敌方回合。

### 代表性卡牌样例（结构范式，具体数值以最新蓝图为准）

以下以「动态变量 + 升级获得保留关键词」的典型写法为例：

```csharp
/// <summary>C-10 炫纹强压（结构样例：升级后通过 AddKeyword 获得保留）</summary>
public class ChaserHighPressure() : BattleMageCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    // 仅在存在无条件静态关键词时覆写 CanonicalKeywords；
    // 升级才获得的关键词不要写在这里！
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 1. 若消耗 FocusPower，先同步抵扣 BattleWillPower 等临时集中待回收额度
        // 2. 通过 BattleMageChaserService / BattleMageChaserOrb 统一出口结算炫纹伤害
        await Task.CompletedTask;
    }

    protected override void OnUpgrade()
    {
        // [规范] 升级获得关键词必须在 OnUpgrade() 中调用 AddKeyword（引擎仅在此路径正确更新并刷新卡面）
        AddKeyword(CardKeyword.Retain);
    }
}
```

对应本地化片段（`localization/zhs/cards.json` 与 `localization/eng/cards.json`，注意**不手写** `[gold]保留[/gold]`）：

```json
{
  "BATTLEMAGEMOD_CHASER_HIGH_PRESSURE.title": "炫纹强压",
  "BATTLEMAGEMOD_CHASER_HIGH_PRESSURE.description": "消耗所有炫纹与集中并触发炫纹效果，对所有敌人造成相当于消耗炫纹总伤害×（集中层数+1）的伤害。该卡牌造成的伤害为炫纹伤害。"
}
```

```json
{
  "BATTLEMAGEMOD_CHASER_HIGH_PRESSURE.title": "Chaser High Pressure",
  "BATTLEMAGEMOD_CHASER_HIGH_PRESSURE.description": "Evoke all Chasers and consume all Focus. Deal Chaser damage to all enemies equal to the total evoked Chaser damage × (Focus stacks + 1)."
}
```