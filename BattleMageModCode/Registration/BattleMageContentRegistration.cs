using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MegaCrit.Sts2.Core.Models.CardPools;
using STS2RitsuLib.Content;
using BattleMageMod.BattleMageModCode.Cards;
using BattleMageMod.BattleMageModCode.Character;
using BattleMageMod.BattleMageModCode.Orbs;
using BattleMageMod.BattleMageModCode.Potions;
using BattleMageMod.BattleMageModCode.Powers;
using BattleMageMod.BattleMageModCode.Relics;

namespace BattleMageMod.BattleMageModCode.Registration;

internal static class BattleMageContentRegistration
{
    private static readonly MethodInfo ApplyFixedPublicEntryForModelMethod =
        typeof(ModContentRegistry).GetMethod(
            "ApplyFixedPublicEntryForModel",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new MissingMethodException(
            typeof(ModContentRegistry).FullName,
            "ApplyFixedPublicEntryForModel");

    public static void Register(Assembly assembly)
    {
        var registry = ModContentRegistry.For(MainFile.ModId);

        ApplyLegacyPublicEntry(registry, typeof(BattleMageCharacter));
        registry.RegisterCharacter<BattleMageCharacter>();

        foreach (var type in GetConcreteTypes(assembly))
        {
            if (typeof(BattleMageTokenCard).IsAssignableFrom(type))
            {
                registry.RegisterCard(typeof(TokenCardPool), type, LegacyPublicEntry(type));
                continue;
            }

            if (typeof(BattleMageCard).IsAssignableFrom(type))
            {
                registry.RegisterCard(typeof(BattleMageCardPool), type, LegacyPublicEntry(type));
                continue;
            }

            if (typeof(BattleMageRelic).IsAssignableFrom(type))
            {
                registry.RegisterRelic(typeof(BattleMageRelicPool), type, LegacyPublicEntry(type));
                continue;
            }

            if (typeof(BattleMagePotion).IsAssignableFrom(type))
            {
                registry.RegisterPotion(typeof(BattleMagePotionPool), type, LegacyPublicEntry(type));
                continue;
            }

            if (typeof(BattleMageChaserOrb).IsAssignableFrom(type))
            {
                ApplyLegacyPublicEntry(registry, type);
                registry.RegisterOrb(type);
                continue;
            }

            if (typeof(BattleMagePower).IsAssignableFrom(type))
            {
                ApplyLegacyPublicEntry(registry, type);
                registry.RegisterPower(type);
            }
        }
    }

    private static IEnumerable<Type> GetConcreteTypes(Assembly assembly) =>
        assembly.GetTypes().Where(static type => type is { IsAbstract: false, IsInterface: false });

    private static ModelPublicEntryOptions LegacyPublicEntry(Type type)
    {
        var stem = ModContentRegistry.NormalizePublicStem(type.Name);
        return ModelPublicEntryOptions.FromFullPublicEntry($"{MainFile.PublicPrefix}{stem}");
    }

    private static void ApplyLegacyPublicEntry(ModContentRegistry registry, Type type) =>
        ApplyFixedPublicEntryForModelMethod.Invoke(registry, [type, LegacyPublicEntry(type)]);
}