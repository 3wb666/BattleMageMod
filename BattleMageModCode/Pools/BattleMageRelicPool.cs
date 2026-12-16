using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using BattleMageMod.BattleMageModCode.Relics;

namespace BattleMageMod.BattleMageModCode.Pools;

public class BattleMageRelicPool : RelicPoolModel
{
    public override string EnergyColorName => "defect";

    protected override IEnumerable<RelicModel> GenerateAllRelics()
    {
        return
        [
            ModelDb.Relic<BattleGloves>(),
            ModelDb.Relic<ChaserMasterEmblem>(),
            ModelDb.Relic<ApostleSpear>(),
            ModelDb.Relic<ElementalPendulum>()
        ];
    }
}