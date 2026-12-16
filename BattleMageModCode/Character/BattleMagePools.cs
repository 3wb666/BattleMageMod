using Godot;
using STS2RitsuLib.Scaffolding.Content;

namespace BattleMageMod.BattleMageModCode.Character;

public class BattleMageCardPool : TypeListCardPoolModel
{
    public override string Title => BattleMageCharacter.CharacterId;
    public override string EnergyColorName => "defect";
    public override Color DeckEntryCardColor => BattleMageCharacter.ThemeColor;
    public override bool IsColorless => false;
}

public class BattleMageRelicPool : TypeListRelicPoolModel
{
    public override string EnergyColorName => "defect";
}

public class BattleMagePotionPool : TypeListPotionPoolModel
{
    public override string EnergyColorName => "defect";
}