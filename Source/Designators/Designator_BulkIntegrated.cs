using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// Executes the bulk commands selected by the player.
    /// Left-click runs the selected commands; right-click edits the selection.
    /// </summary>
    public sealed class Designator_BulkIntegrated : Designator
    {
        public Designator_BulkIntegrated()
        {
            defaultLabel = "Lilly_BPH_Integrated".Translate();
            defaultDesc = "Lilly_BPH_IntegratedDesc".Translate();
            icon = ContentFinder<Texture2D>.Get("UI/Designators/BulkHandling", true);
            Order = -101f;
            isOrder = true;
        }

        public override string TopRightLabel
        {
            get { return BulkCommandSelectionUtility.SelectedCount.ToString(); }
        }

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                foreach (FloatMenuOption option in base.RightClickFloatMenuOptions)
                {
                    yield return option;
                }

                foreach (FloatMenuOption option in BulkCommandSelectionUtility.IntegratedCommandOptions())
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
            BulkCommandSelectionUtility.ExecuteSelected(Find.CurrentMap);
        }
    }
}
