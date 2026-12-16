using Godot;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Scaffolding.Content;

namespace BattleMageMod.BattleMageModCode.Powers;

public abstract class BattleMagePower : ModPowerTemplate
{
    public override LocString Description => AddPowerDescriptionArgs(base.Description);

    public override PowerAssetProfile AssetProfile
    {
        get
        {
            var rawName = Id.Entry.Replace(MainFile.PublicPrefix, string.Empty).ToLowerInvariant();
            var icon = $"res://BattleMageMod/images/powers/{rawName}.png";
            var finalIcon = ResourceLoader.Exists(icon) ? icon : "res://BattleMageMod/images/powers/power.png";
            return new PowerAssetProfile(IconPath: finalIcon, BigIconPath: finalIcon);
        }
    }

    protected LocString AddPowerDescriptionArgs(LocString description)
    {
        DynamicVars.AddTo(description);
        description.Add("Amount", Amount);
        description.Add("DisplayAmount", DisplayAmount);
        return description;
    }
}