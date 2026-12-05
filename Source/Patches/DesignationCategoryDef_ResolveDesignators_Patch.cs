using System.Linq;
using HarmonyLib;
using Verse;

namespace Lilly.BulkPackHack.Patches
{
    /// <summary>
    /// Vanilla ResolveReferences schedules ResolveDesignators for later execution.
    /// Add the commands after vanilla has rebuilt its resolved designator list,
    /// so Architect > Orders receives the actual command instances.
    /// </summary>
    [HarmonyPatch(typeof(DesignationCategoryDef), "ResolveDesignators")]
    internal static class DesignationCategoryDef_ResolveDesignators_Patch
    {
        private static void Postfix(DesignationCategoryDef __instance)
        {
            if (__instance == null || __instance.defName != "Orders")
            {
                return;
            }

            var resolved = __instance.AllResolvedDesignators;
            if (resolved == null)
            {
                Log.Error("[Lilly Bulk Pack & Hack] Orders has no resolved designator list.");
                return;
            }

            if (!resolved.Any(designator => designator is Designator_BulkPack))
            {
                Designator_BulkPack pack = new Designator_BulkPack
                {
                    isOrder = true
                };
                resolved.Add(pack);
            }

            if (!resolved.Any(designator => designator is Designator_BulkHack))
            {
                Designator_BulkHack hack = new Designator_BulkHack
                {
                    isOrder = true
                };
                resolved.Add(hack);
            }

            Log.Message("[Lilly Bulk Pack & Hack] Registered bulk pack and bulk hack commands in Architect > Orders.");
        }
    }
}
