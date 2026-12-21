using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// Architect > Bulk Orders의 즉시 실행 일괄 포장 명령.
    /// </summary>
    public sealed class Designator_BulkPack : Designator
    {
        public Designator_BulkPack()
        {
            defaultLabel = "Lilly_BPH_Pack".Translate();
            defaultDesc = "Lilly_BPH_PackDesc".Translate();
            icon = ContentFinder<Texture2D>.Get("UI/Commands/ExitCave", true);
            Order = -100f;
            isOrder = true;
        }

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                foreach (FloatMenuOption option in base.RightClickFloatMenuOptions)
                {
                    yield return option;
                }

                foreach (FloatMenuOption option in BulkCommandSelectionUtility.IndividualCommandOptions(
                    BulkCommandId.Pack))
                {
                    yield return option;
                }
            }
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc)
        {
            return false;
        }

        public override void ProcessInput(Event ev)
        {
            BulkCommandUtility.QueuePackableUnownedAndHostile(Find.CurrentMap);
        }
    }
}
