using Godot;
using STS2RitsuLib.Scaffolding.Content;

namespace BattleMageMod.BattleMageModCode.Potions;

public abstract class BattleMagePotion : ModPotionTemplate
{
    public override PotionAssetProfile AssetProfile
    {
        get
        {
            var rawName = Id.Entry.Replace(MainFile.PublicPrefix, string.Empty).ToLowerInvariant();
            var icon = $"res://BattleMageMod/images/potions/{rawName}.png";
            var outline = $"res://BattleMageMod/images/potions/{rawName}_outline.png";
            var finalIcon = ResourceLoader.Exists(icon) ? icon : "res://BattleMageMod/images/relics/relic.png";
            var finalOutline = ResourceLoader.Exists(outline) ? outline : "res://BattleMageMod/images/relics/relic_outline.png";
            return new PotionAssetProfile(ImagePath: finalIcon, OutlinePath: finalOutline);
        }
    }
}