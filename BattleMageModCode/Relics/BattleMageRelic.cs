using BattleMageMod.BattleMageModCode.Services;
using Godot;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace BattleMageMod.BattleMageModCode.Relics;

public abstract class BattleMageRelic : ModRelicTemplate
{
    public override RelicAssetProfile AssetProfile
    {
        get
        {
            var rawName = Id.Entry.Replace(MainFile.PublicPrefix, string.Empty).ToLowerInvariant();
            var icon = $"res://BattleMageMod/images/relics/{rawName}.png";
            var outline = $"res://BattleMageMod/images/relics/{rawName}_outline.png";
            var finalIcon = ResourceLoader.Exists(icon) ? icon : "res://BattleMageMod/images/relics/relic.png";
            var finalOutline = ResourceLoader.Exists(outline) ? outline : "res://BattleMageMod/images/relics/relic_outline.png";
            return new RelicAssetProfile(IconPath: finalIcon, IconOutlinePath: finalOutline, BigIconPath: finalIcon);
        }
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        // [R6 #14] 战斗结束时自动返还《不顾一切》临时扣减的生命上限。
        // 本基类同时被初始遗物《战斗手套》与 Boss 替换遗物《尼乌的战斗手套》继承，一次覆盖两者；
        // RestoreOnCombatEnd 内部已把 AppliedReduction 置 0，重复调用是安全的。
        await DisregardAllService.RestoreOnCombatEnd(Owner);
    }
}