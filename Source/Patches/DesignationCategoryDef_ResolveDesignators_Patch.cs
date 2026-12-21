using System;
using System.Linq;
using HarmonyLib;
using Verse;

namespace Lilly.BulkPackHack.Patches
{
    /// <summary>
    /// Add command instances after vanilla has rebuilt the final resolved designator lists.
    /// </summary>
    [HarmonyPatch(typeof(DesignationCategoryDef), "ResolveDesignators")]
    internal static class DesignationCategoryDef_ResolveDesignators_Patch
    {
        private static void Postfix(DesignationCategoryDef __instance)
        {
            if (__instance == null)
            {
                return;
            }

            var resolved = __instance.AllResolvedDesignators;
            if (resolved == null)
            {
                Log.Error("[Lilly Bulk Pack & Hack] A designation category has no resolved designator list.");
                return;
            }

            if (__instance.defName == "LillyBulkOrders")
            {
                AddIfMissing<Designator_BulkIntegrated>(resolved, () => new Designator_BulkIntegrated());
                AddIfMissing<Designator_BulkPack>(resolved, () => new Designator_BulkPack());
                AddIfMissing<Designator_BulkHack>(resolved, () => new Designator_BulkHack());

                foreach (BulkActionKind action in Enum.GetValues(typeof(BulkActionKind)))
                {
                    if (action == BulkActionKind.FishingZone ||
                        action == BulkActionKind.FertileGrowingZone ||
                        action == BulkActionKind.NormalGrowingZone)
                    {
                        continue;
                    }

                    if (!resolved.Any(d => d is Designator_BulkAction bulk && bulk.Action == action))
                    {
                        resolved.Add(new Designator_BulkAction(action));
                    }
                }

                Log.Message("[Lilly Bulk Pack & Hack] Registered bulk commands in Architect > Bulk Orders.");
            }
            else if (__instance.defName == "Zone")
            {
                foreach (BulkActionKind action in new[]
                {
                    BulkActionKind.FishingZone,
                    BulkActionKind.FertileGrowingZone,
                    BulkActionKind.NormalGrowingZone
                })
                {
                    if (!resolved.Any(d => d is Designator_BulkAction bulk && bulk.Action == action))
                    {
                        resolved.Add(new Designator_BulkAction(action));
                    }
                }

                Log.Message("[Lilly Bulk Pack & Hack] Registered bulk zone commands in Architect > Zones.");
            }
        }

        private static void AddIfMissing<T>(System.Collections.Generic.List<Designator> resolved, Func<T> factory)
            where T : Designator
        {
            if (!resolved.Any(d => d is T))
            {
                resolved.Add(factory());
            }
        }
    }
}
