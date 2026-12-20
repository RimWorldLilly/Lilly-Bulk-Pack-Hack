using UnityEngine;
using Verse;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// Architect > Bulk Orders의 즉시 실행 일괄 해킹 명령.
    /// </summary>
    public sealed class Designator_BulkHack : Designator
    {
        public Designator_BulkHack()
        {
            defaultLabel = "Lilly_BPH_Hack".Translate();
            defaultDesc = "Lilly_BPH_HackDesc".Translate();
            icon = ContentFinder<Texture2D>.Get("UI/Commands/Hack", true);
            Order = -99f;
            isOrder = true;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc)
        {
            return false;
        }

        public override void ProcessInput(Event ev)
        {
            BulkCommandUtility.HackAllOnCurrentMap(Find.CurrentMap);
        }
    }
}
