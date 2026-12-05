using System;
using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace Lilly.BulkPackHack.Patches
{
    /// <summary>
    /// Architect > Orders에 일괄 포장 및 일괄 해킹 명령을 등록한다.
    /// </summary>
    [HarmonyPatch(typeof(DesignationCategoryDef), nameof(DesignationCategoryDef.ResolveReferences))]
    internal static class DesignationCategoryDef_ResolveReferences_Patch
    {
        private static void Prefix(DesignationCategoryDef __instance)
        {
            if (__instance == null || __instance.defName != "Orders")
            {
                return;
            }

            if (__instance.specialDesignatorClasses == null)
            {
                __instance.specialDesignatorClasses = new List<Type>();
            }

            AddDesignator(typeof(Designator_BulkPack), __instance.specialDesignatorClasses);
            AddDesignator(typeof(Designator_BulkHack), __instance.specialDesignatorClasses);
        }

        private static void AddDesignator(Type type, List<Type> designators)
        {
            if (!designators.Contains(type))
            {
                designators.Add(type);
            }
        }
    }
}
