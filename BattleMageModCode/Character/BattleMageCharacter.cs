using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Scaffolding.Characters;
using BattleMageMod.BattleMageModCode.Cards;
using BattleMageMod.BattleMageModCode.Relics;
using BattleMageMod.BattleMageModCode.Pools;

namespace BattleMageMod.BattleMageModCode.Character;

public class BattleMageCharacter : ModCharacterTemplate<BattleMageCardPool, BattleMageRelicPool, BattleMagePotionPool>
{
    public const string CharacterId = "BattleMage";
    public static readonly Color ThemeColor = new("9B59B6");

    public override Color NameColor => ThemeColor;

    public override CharacterGender Gender => CharacterGender.Feminine;

    public override float AttackAnimDelay => 0.15f;

    public override float CastAnimDelay => 0.25f;

    public override int StartingHp => 70;

    public override int StartingGold => 99;

    protected override IEnumerable<CardModel> LocalStartingDeck =>
    [
        ModelDb.Card<StrikeBattleMage>(),
        ModelDb.Card<StrikeBattleMage>(),
        ModelDb.Card<StrikeBattleMage>(),
        ModelDb.Card<StrikeBattleMage>(),
        ModelDb.Card<DefendBattleMage>(),
        ModelDb.Card<DefendBattleMage>(),
        ModelDb.Card<DefendBattleMage>(),
        ModelDb.Card<DefendBattleMage>(),
        ModelDb.Card<DragonFang>(),
        ModelDb.Card<ChaserLauncher>()
    ];

    protected override IEnumerable<RelicModel> LocalStartingRelics =>
    [
        ModelDb.Relic<BattleGloves>()
    ];

    public override List<string> GetArchitectAttackVfx() => [];
}