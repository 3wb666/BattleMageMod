using System;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using BattleMageMod.BattleMageModCode.Character;

namespace BattleMageMod.BattleMageModCode.Presentation; // 表现层命名文件夹

internal static class BattleMageTarget
{
    internal static bool IsTarget(CharacterModel? model)
        => model is BattleMageCharacter;

    internal static bool IsTarget(Player? player)
        => IsTarget(player?.Character);

    internal static bool IsTarget(Creature? creature)
        => IsTarget(creature?.Player);

    internal static bool MatchesName(string? nameOrPath)
        => !string.IsNullOrEmpty(nameOrPath)
           && nameOrPath.IndexOf(BattleMageCharacter.CharacterId, StringComparison.OrdinalIgnoreCase) >= 0;
}