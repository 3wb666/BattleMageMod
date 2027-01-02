# BattleMageMod 改动交接记录（handoff.md）

> 用途：记录《杀戮尖塔2》战斗法师 MOD（`J:\STS2MOD\BattleMageMod`）在 2027-01-01 之后的多 agent 协作改动，供其他 agent 同步上下文。
> 规则：**只追加，不覆盖**。每个 agent 完成一次改动后，在文末「二、改动记录」追加一个新条目，并更新「一、当前基线」中受影响的数字。
> 最后更新：2027-01-02 21:13（GMT+8）

---

## 一、当前基线（最近一次验证后）

| 项 | 数值 |
|---|---|
| 工程根 | `J:\STS2MOD\BattleMageMod\`（同时是 Godot 工程根，`res://` ↔ 该目录） |
| 卡牌类总数 | **71**（卡池可获得 65 + 衍生 6） |
| 本地化键数（zhs/eng 对称） | `cards.json` 146、`powers.json` 74、`orbs.json` 15 |
| 编译基线 | **0 错误 / 200 唯一警告**（全部 CS86xx 可空性） |
| `BattleMageMod.dll` | 370,688 B |
| `BattleMageMod.pck` | 369,325,268 B（约 352.2 MiB） |
| 部署目录 | `J:\SteamLibrary\steamapps\common\Slay the Spire 2\mods\BattleMageMod\`（仅 dll / json / pck 三件） |

> 说明：原有《DNF战斗法师卡组_mod-R7.md》蓝图与 `J:\STS2MOD\卡牌ID清单.md` 为历史设计文档，**尚未同步**本次删卡（仍含 U-13 复活药水，清单仍写 72 张）。

---

## 二、改动记录

### 条目 #1 — 删除卡牌《复活药水》（U-13）

- 日期：2027-01-01
- 类型：删除卡牌（整卡下线，非仅移出卡池）
- 卡牌：U-13 复活药水 / `BATTLEMAGEMOD_RESURRECTION_POTION_CARD` / 类 `ResurrectionPotionCard`（罕见 / 技能 / 0 费 / 自身 / 消耗）
- 配套能力：`ResurrectionPotionPower`（`BATTLEMAGEMOD_RESURRECTION_POTION_POWER`）

#### 改动文件清单

| 文件 | 改动 |
|---|---|
| `BattleMageModCode\Cards\Batch4TransformationAndReviveCards.cs` | 删除 `ResurrectionPotionCard` 类及 XML 注释（原 217–234 行）。删后 `AbyssGrind` 注释从约 217 行起、类在 221 行 |
| `BattleMageModCode\Powers\Batch4Powers.cs` | 删除 `ResurrectionPotionPower` 类及注释（原 152–183 行）。删后 `ResurrectionCoinPower` 在 153 行 |
| `BattleMageModCode\Pools\BattleMageCardPool.cs` | 删除 `ModelDb.Card<ResurrectionPotionCard>(), // U-13 复活药水`；删后第 72 行为 `ModelDb.Card<AbyssGrind>()` |
| `BattleMageMod\localization\zhs\cards.json` | 删除 `BATTLEMAGEMOD_RESURRECTION_POTION_CARD.title` / `.description` |
| `BattleMageMod\localization\eng\cards.json` | 同上（英文条目） |
| `BattleMageMod\localization\zhs\powers.json` | 删除 `BATTLEMAGEMOD_RESURRECTION_POTION_POWER.title` / `.description` |
| `BattleMageMod\localization\eng\powers.json` | 同上（英文条目） |
| 已删除资源（不在改动文件外） | `BattleMageMod\images\powers\resurrection_potion_power.png`、`.import`、`.godot\imported\resurrection_potion_power.png-<hash>.ctex` |

#### 未动且确认无关

- 卡图立绘 `resurrection_potion_card.png` 改动前就不存在（卡图生产线刚定方案，尚未产图）。
- 《复活币》R-11（`ResurrectionCoin` / `ResurrectionCoinPower`）与其它复活逻辑**未受影响**。
- 无其它卡牌/遗物/药水/代码引用 `ResurrectionPotionCard` 或 `ResurrectionPotionPower`。
- 蓝图与 `J:\STS2MOD\卡牌ID清单.md` **未同步**（历史文档，按用户要求暂不改）。

#### 验证

- 全仓库检索 `ResurrectionPotion` / `RESURRECTION_POTION` / `复活药水` / `resurrection_potion`（.cs / .json / .import / .cfg / .godot）：**0 处**
- 本地化 JSON 解析通过、`zhs`/`eng` 键集合对称：`cards.json` 148→146，`powers.json` 76→74
- 全量重建（`dotnet build ... -t:Rebuild -v m --nologo`）：**exit=0，0 错误，200 唯一警告**（与改动前基线 200 持平，0 新增）
- 部署产物刷新：`BattleMageMod.dll` 369,152 B、`BattleMageMod.pck` 369,325,268 B（旧 369,330,568 B）
- 对部署 pck 检索 `RESURRECTION_POTION` / `resurrection_potion`：**0 次命中**

#### 复制/验证命令（PowerShell）

```powershell
# 快速编译（不导出 pck）
dotnet build 'J:\STS2MOD\BattleMageMod\BattleMageMod.csproj' -t:Rebuild -v m --nologo -p:IsInnerGodotExport=true

# 全量：编译 + 部署 + 导出 pck（约 6~8 分钟）
dotnet build 'J:\STS2MOD\BattleMageMod\BattleMageMod.csproj' -t:Rebuild -v m --nologo
```

---

### 条目 #2 — 71 张卡牌定格帧底图批产（Blender 机位导出）

- 日期：2027-01-01 深夜～01-02 凌晨
- 类型：美术资产生产（卡图透明底图，**不影响 MOD 构建产物**，dll/pck 无变化）
- 产出根目录：`J:\AIoffice\WorkBuddy\output\card_poses\`
  - `cards\<snake>.png` × 71：1920×1440 RGBA 透明底定格帧；命名 = 卡牌ID 去 `BATTLEMAGEMOD_` 前缀转小写（与 `card_portraits/` 命名规则一致）
  - `poses\pose_19A_*_idx*.png/.json` × 71 组：唯一 pose 及其相机/光照/包围盒参数
  - `card_pose_map.json`：卡 → 中文名 / 动作 / idx / Blender帧 / 类别 / 形态 / 文件路径 完整映射
  - `contact_sheet_cards_9x8.png`：9×8 总览质检图
- 工具与权威定义：`J:\AIoffice\WorkBuddy\blender_camera_export.py`（`--preset cards`）；脚本内 `CARD_POSES` 表即 71 张卡的 (动作, idx, 类别) 权威定义，改动作/帧号以它为准

#### 姿势与机位依据

- 22 张专属动作卡：`config.json` 的 `card_anim_overrides`（如 强袭流星打=19A_320 idx16、魔法盾=19A_041 idx14，两个用户既定机位参数锁定）
- 49 张通用卡：按 `BattleMageAnim.cs` 动作组语义分配（攻击 19A_200/210/330、施法 19A_220/501、防御 19A_041、待机 19A_000），idx 由 `exports/raw` 逐帧总览图人工挑选；**71 张 pose 互不重复**
- 相机/光照按 8 类预设（attack_heavy / attack_melee / attack_ranged / cast / guard / power / transform / status）：Sun 能量+色温 + 背后轮廓光 `ShotRimLight`；锁定机位外加 ±6° 确定性方位抖动
- 特例：《使徒化身》必须用 **`mage_awakened.blend`** + awakened 形态渲染（mage_tuned.blend 里 awakened 网格在该动作帧会塌缩成一小团）

#### 验证

- 71/71 张 alpha 体检通过：RGBA、1920×1440、非全透明、四边留白 ≥40px
- 首轮有 6 张出画（细长枪尖/拖尾被裁）——已修复脚本取景逻辑（**全量顶点 numpy 向量化投影**，均匀抽样会漏细长网格）并重渲
- 全部 72 个 JSON 可解析、`card_pose_map.json` 中路径全部存在

#### 复现命令（PowerShell）

```powershell
& 'J:\Program Files\Blender Foundation\Blender 4.5\blender.exe' --background `
    --python 'J:\AIoffice\WorkBuddy\blender_camera_export.py' -- --preset cards --skip-existing
```

#### 未同步项 / 遗留

- R7 蓝图与 `卡牌ID清单.md` 仍为历史文档（含已删的复活药水），未改
- `19A_530_1`（双重锤击在图集里的插值变体）在 Blender 中不存在，双重锤击/落花掌用 `19A_530` 不同帧代替
- 正式卡图美术化（按 生图方案_3 风格化重绘）尚未开始；本批仅为构图底图
- `output\card_poses\_copies\` 下有两个摆好机位的副本工程（mage_tuned / mage_awakened），可用 Blender GUI 直接微调

---

### 条目 #3 — `AttackDeck` 移除 `19A_210`

- 日期：2027-01-02
- 类型：表现层随机动作牌组调整（不改卡牌数值/逻辑、不改动作绑定）
- 涉及机制：`BattleMageAnim.AttackDeck`（无专属绑定的单体普攻牌随机动作池）

#### 改动文件清单

| 文件 | 改动 |
|---|---|
| `BattleMageModCode\Presentation\BattleMageAnim.cs` | 第 13 行 `AttackDeck`：`new ActionDeck("19A_200", "19A_210", "19A_330")` → `new ActionDeck("19A_200", "19A_330")`。`MultiHitAttackDeck`（200/210）未动 |

#### 行为变化

- 无专属绑定的单体普攻牌（基础打击 `StrikeBattleMage`、龙牙 `DragonFang`、魔法飞弹 `MagicMissile`、落花掌 `PalmBlast`、额外连击 `ExtraCombo`）随机动作池由 200/210/330（各约 1/3）变为 200/330（各约 1/2）；`randomize_action_variants=false` 时仍恒取第一个 `19A_200`。
- 改后 `19A_210` 在游戏内的触发来源只剩：
  | 来源 | 触发卡牌 | 条件 |
  |---|---|---|
  | `MultiHitAttackDeck`（200/210） | 当前**无卡牌命中**（多段攻击牌全有专属绑定：苍天击 340、双重锤击 530_1、炫纹爆弹/融合 330 等） | 仅未来新增「多段 + 无绑定」攻击牌时生效 |
  | `GroundApproachDeck`（200/210）冲刺接近、`RetreatDeck`（210/200）收招回位 | 强袭流星打 `MeteorAssault`（320）、流星闪影击 `MeteorDash`（540）、流星雷连击 `MeteorThunderCombo`（540） | `enable_jump_attack=true` 且目标距离 ≥60px、目标存活、非随机多目标、`speedScale>0.01`；随机 1/2，作为过渡动作播放 |
  | 直接绑定 `card_anim_overrides` | **无** | — |

#### 验证

- 全量重建：**exit=0，0 错误，200 唯一警告**（= 基线）；`BattleMageMod.dll` 369,152 B、`BattleMageMod.pck` 369,325,268 B
- 部署 pck 内字符串检索：`"QuasarExplosion": "19A_550"` 1 次、`"QuasarExplosion": "19A_210"` 0 次
- `config.json` 与运行期持久化配置均解析通过、`card_anim_overrides` 22 项、两边一致；`19A_550` 绑定三卡（星纹陨爆、天地碎霸、一骑当千碎霸），`19A_210` 无直接绑定
- `BattleMageAnim.cs` 四个 `ActionDeck` 常量为 200/330、200/210、320/540/550、220/501
- 卡图底图与运行期一致：`quasar_explosion` = `19A_550 idx27`（`card_poses\cards\quasar_explosion.png` 与之对应）

#### 未同步项 / 遗留

- `BattleMageMod 动画动作与卡牌绑定表_R1.md` 第 85 行由用户本人改为 `19A_210`，与当前运行期不一致，本次未改该文件
- 未实机验证随机动作池变化后的观感

### 条目 #4 — 开发用卡牌动作同步与《天地碎霸》改绑

- 日期：2027-01-02
- 类型：表现层配置调整
- 涉及机制：`CardAnimOverrides`；天地碎霸 / `QuasarExplosion`（`19A_550` → `19A_210`）

#### 改动文件清单

| 文件 | 改动 |
|---|---|
| `BattleMageModCode\Presentation\ModConfig.cs` | `Load()` 增加开发用同步开关 `SyncCardAnimOverridesFromRes=true`，从 `res://config.json` 读取并整体替换运行期动作映射，保留存档中其他设置；读取失败时保留原映射。默认字典的 `QuasarExplosion` 改为 `SpriteBank.AnimAttackB`。 |
| `config.json` | `card_anim_overrides.QuasarExplosion` 从 `19A_550` 改为 `19A_210`。 |

#### 验证

- 全量重建与 PCK 导出完成，exit=0，0 错误，200 唯一 CS 警告，与基线一致。
- 部署 `BattleMageMod.dll` 370,688 B，`BattleMageMod.pck` 369,325,268 B。
- 部署 PCK 中检出 `QuasarExplosion=19A_210`。
- 未手动修改或删除 ModStorage 存档；同步发生在加载时的内存中，正常保存设置时仍走原有保存流程。

#### 未同步项 / 遗留

- 游戏内动作与音效尚未实测，重启游戏后验证。
- 卡面插画由独立流程维护，本次未改 Blender 定格映射或美术资源。
- 开发同步开关当前开启，发布前需决定是否关闭。

---

## 三、其他 agent 同步规则

1. 动手前先读本文件「一、当前基线」与最近条目，避免基于过期状态判断。
2. 改动完成并重建通过后，在「二、改动记录」**末尾追加**新条目（编号 +1），不要改写旧条目。
3. 若改动影响卡牌数 / 本地化键数 / 编译警告数 / dll 与 pck 体积，同步更新「一、当前基线」对应行。
4. 每条记录至少包含：日期、改动摘要、涉及文件（具体到类/键名/行号锚点）、已删除资源、验证结果、已知未同步项。
5. 遵循 `J:\STS2MOD\BattleMageMod\交接.md` 的合规红线（禁 `System.IO`、禁运行时绝对路径、禁 Repeat UV、`CacheMode.Ignore`、不加回 `AllowUnsafeBlocks`）。

### 追加模板

```markdown
### 条目 #N — <一句话摘要>

- 日期：YYYY-MM-DD
- 类型：<新增卡牌 / 删除卡牌 / 数值调整 / Bug 修复 / 资源替换 / 构建配置>
- 涉及卡牌或机制：<中文名 / 卡牌ID / 类名>

#### 改动文件清单

| 文件 | 改动 |
|---|---|
| `...` | `...` |

#### 验证

- <检索 / JSON 解析 / 编译结果 / pck 校验>

#### 未同步项 / 遗留

- <历史文档未改、待实机验证项等>
```
