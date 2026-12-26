using Godot;
using MegaCrit.Sts2.Core.Models;
using BattleMageMod.BattleMageModCode.Cards;

namespace BattleMageMod.BattleMageModCode.Pools;

public class BattleMageCardPool : CardPoolModel
{
    public override string Title => "BattleMage";
    public override string EnergyColorName => "defect";
    public override bool IsColorless => false;
    public override Color DeckEntryCardColor => new(0.95f, 0.72f, 0.25f);
    public override string CardFrameMaterialPath => "res://materials/cards/card_frame_defect.tres";

    protected override CardModel[] GenerateAllCards()
    {
        return
        [
            // 基础（4）
            ModelDb.Card<StrikeBattleMage>(),
            ModelDb.Card<DefendBattleMage>(),
            ModelDb.Card<DragonFang>(),
            ModelDb.Card<ChaserLauncher>(),

            // 普通（6）
            ModelDb.Card<SkyAssault>(),
            ModelDb.Card<PuntoWave>(),
            ModelDb.Card<PalmBlast>(),
            ModelDb.Card<ChaserFusion>(),
            ModelDb.Card<FullSwing>(),
            ModelDb.Card<AutoChaser>(),
            ModelDb.Card<MagicMissile>(),        // C-01 魔法弹
            ModelDb.Card<Lash>(),                // C-05 鞭挞
            ModelDb.Card<DoubleHammer>(),        // C-06 双重锤击
            ModelDb.Card<MagicBook>(),           // C-13 魔法书
            ModelDb.Card<SummonShururu>(),       // C-17 召唤舒露露
            ModelDb.Card<Dispel>(),              // C-19 驱散
            ModelDb.Card<ChaserBomb>(),              // C-07 炫纹爆弹
        　　ModelDb.Card<ChaserHighPressure>(),      // C-10 炫纹强压
       　　 ModelDb.Card<ElementalMastery>(),        // C-21 元素精通
          　ModelDb.Card<MagicShield>(),             // C-11 魔法盾
 　　       ModelDb.Card<SubstituteGrassFigurine>(), // C-14 替身草人
  　　      ModelDb.Card<QuickRebound>(),            // C-15 受身蹲伏
  　　      ModelDb.Card<Backstep>(),                // C-16 后跳
      　　  ModelDb.Card<MagicFestival>(),           // C-18 魔法秀
     　　   ModelDb.Card<Leap>(),                    // C-20 跃翔
            
                        ModelDb.Card<ChaserBurn>(),              // C-23 炫纹燃烧
                        ModelDb.Card<ChaserCombo>(),             // C-24 炫纹连击
                        ModelDb.Card<ChaserSustain>(),           // C-25 炫纹续航
                        ModelDb.Card<ExtraCombo>(),               // C-26 额外连击

            // 罕见（4）
            ModelDb.Card<MeteorDash>(),
            ModelDb.Card<MeteorAssault>(),
            ModelDb.Card<BellatrixTransformation>(),
            ModelDb.Card<ChaserPress>(),
            ModelDb.Card<MeteorThunderCombo>(),  // U-10 流星雷连击
        　　ModelDb.Card<FateCoin>(),            // U-12 命运硬币
       　　 ModelDb.Card<HasteSpirit>(),         // U-14 加速精灵
       　　 ModelDb.Card<HealSpirit>(),          // U-15 恢复精灵
      　    ModelDb.Card<BrilliantDragonCrescent>(), // U-03 煌龙偃月
     　　   ModelDb.Card<BrilliantDragonDance>(),    // U-04 煌龙乱舞
     　　   ModelDb.Card<ChaserGuard>(),             // U-06 炫纹守护
     　　   ModelDb.Card<BattleManiac>(),            // U-07 战斗狂
     　　   ModelDb.Card<FixedDamageReforge>(),      // U-17 固伤锻造
     　　   ModelDb.Card<WeaponReinforce>(),         // U-18 武器强化
          　ModelDb.Card<EnhancedMagicShield>(),     // U-08 强化魔法盾
  　　      ModelDb.Card<CounterStrike>(),           // U-11 破招
   　　     ModelDb.Card<PoleMastery>(),             // U-16 棍棒精通
    　　    ModelDb.Card<BattleIntuition>(),         // U-20 战斗直觉
            ModelDb.Card<ResurrectionPotionCard>(), // U-13 复活药水
            ModelDb.Card<AbyssGrind>(),             // U-19 刷深渊
                        ModelDb.Card<ChaserCorrosion>(),         // U-21 炫纹腐蚀
                        ModelDb.Card<BattleForesight>(),         // U-22 战斗预知
                        ModelDb.Card<ChaserFocus>(),              // U-23 炫纹集中

            // 稀有（2）
            ModelDb.Card<ChaserConvergence>(),
            ModelDb.Card<ChaserCluster>(),
            ModelDb.Card<ElectricCollider>(),    // R-09 魔道学者支援：电鳗碰撞机
            ModelDb.Card<StarChaserMeteor>(),        // R-01 星纹陨爆
  　　      ModelDb.Card<ChaserEvolution>(),         // R-02 炫纹进化
    　　    ModelDb.Card<ApostleDance>(),            // R-05 使徒之舞
          　ModelDb.Card<OblivionBlackHole>(),       // R-07 元素师支援：湮灭黑洞
     　　   ModelDb.Card<ArcticFeast>(),             // R-08 元素师支援：极冰盛宴
    　　    ModelDb.Card<AntiGravityDevice>(),       // R-10 魔道学者支援：反重力装置
            ModelDb.Card<ApostleIncarnation>(),     // R-04 使徒化身
            ModelDb.Card<ResurrectionCoin>(),       // R-11 复活币
                        ModelDb.Card<ChargeUp>(),                // R-12 蓄力
                        ModelDb.Card<StrengthFrenzy>(),          // R-12 力量狂暴
                        ModelDb.Card<ElementalFrenzy>(),          // R-13 属性狂暴（R7 新增）

        ];
    }
}