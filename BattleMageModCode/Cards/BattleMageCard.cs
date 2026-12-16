using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Relics;
using BattleMageMod.BattleMageModCode.Services;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Scaffolding.Content;
using System.Collections.Generic;
using System.Threading.Tasks;
using BattleMageMod.BattleMageModCode.Powers;

namespace BattleMageMod.BattleMageModCode.Cards;

public abstract class BattleMageCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : ModCardTemplate(cost, type, rarity, target)
{
    public override string? CustomPortraitPath
    {
        get
        {
            var rawName = Id.Entry.Replace(MainFile.PublicPrefix, string.Empty).ToLowerInvariant();
            var candidate = $"res://BattleMageMod/images/card_portraits/{rawName}.png";
            return ResourceLoader.Exists(candidate) ? candidate : "res://BattleMageMod/images/card_portraits/card.png";
        }
    }

    public override string? CustomBetaPortraitPath => null;

    protected override void AddExtraArgsToDescription(LocString description)
    {
        DynamicVars.AddTo(description);
    }

    protected override IEnumerable<IHoverTip> AdditionalHoverTips
    {
        get
        {
            string rawText = Description.GetRawText();

            // 1. 五种炫纹自动提示（直接复用 orbs.json 中的标题与打出描述）
            // 无属性炫纹暂无对应卡牌文本，提示先关闭（素材到位后再启用）
            //if (rawText.Contains("无属性炫纹"))
            //    yield return HoverTipFactory.FromOrb<NeutralChaserOrb>();
            if (rawText.Contains("冰属性炫纹"))
                yield return HoverTipFactory.FromOrb<IceChaserOrb>();
            if (rawText.Contains("火属性炫纹"))
                yield return HoverTipFactory.FromOrb<FireChaserOrb>();
            if (rawText.Contains("光属性炫纹"))
                yield return HoverTipFactory.FromOrb<LightChaserOrb>();
            if (rawText.Contains("暗属性炫纹"))
                yield return HoverTipFactory.FromOrb<DarkChaserOrb>();

            // 2. 战斗状态与属性词条自动提示
            if (rawText.Contains("摧残"))
                yield return HoverTipFactory.FromPower<DebilitatePower>();
            if (rawText.Contains("虚弱"))
                yield return HoverTipFactory.FromPower<WeakPower>();
            if (rawText.Contains("易伤"))
                yield return HoverTipFactory.FromPower<VulnerablePower>();
            if (rawText.Contains("力量"))
                yield return HoverTipFactory.FromPower<StrengthPower>();
            if (rawText.Contains("敏捷"))
                yield return HoverTipFactory.FromPower<DexterityPower>();
            if (rawText.Contains("集中"))
                yield return HoverTipFactory.FromPower<FocusPower>();

            // 3. 关联遗物提示（如《炫纹发射》提及的战斗手套）
            if (rawText.Contains("战斗手套"))
            {
                foreach (var tip in HoverTipFactory.FromRelic<BattleGloves>())
                    yield return tip;
            }
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player == Owner)
        {
            Batch2CombatTracker.OnTurnStart(CombatState, player);
            ApostleTransformationTracker.ResetTurnHits(CombatState);
        }
    }
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await base.AfterCardPlayed(choiceContext, cardPlay);
        if (cardPlay.Card.Owner == Owner)
        {
            Batch2CombatTracker.RecordCardPlayed(CombatState, Owner, cardPlay);

            // [R6 #11] 记录《炫纹发射》的打出次数：每打出2次，将《炫纹聚合》从卡组放入手牌。
            // 注意计数的是《炫纹发射》"卡牌"的打出次数，而非单次发射的炫纹数量。
            if (cardPlay.Card is ChaserLauncher)
            {
                await BattleMageChaserService.HandleChaserLauncherPlayedAsync(choiceContext, Owner);
            }
        }
    }
}

public abstract class BattleMageTokenCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : BattleMageCard(cost, type, rarity, target);