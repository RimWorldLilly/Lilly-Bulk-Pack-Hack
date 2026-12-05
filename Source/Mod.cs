using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace Lilly.BulkPackHack
{
    public sealed class BulkPackHackMod : Mod
    {
        public static BulkPackHackSettings Settings { get; private set; }

        public BulkPackHackMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<BulkPackHackSettings>();

            var harmony = new Harmony("lilly.bulkpackhack");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
        }

        public override string SettingsCategory()
        {
            return "Lilly_BPH_SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label("Lilly_BPH_SettingsHeader".Translate());
            listing.Label("Lilly_BPH_SettingsDescription".Translate());
            listing.Label("Lilly_BPH_SettingsBuiltInExclusions".Translate());
            listing.Gap(8f);
            listing.Label("Lilly_BPH_SettingsAdditionalExclusions".Translate());
            Settings.AdditionalExcludedPackDefNames = listing.TextEntry(
                Settings.AdditionalExcludedPackDefNames ?? string.Empty,
                8);
            listing.Label("Lilly_BPH_SettingsInputHint".Translate());

            listing.End();
        }
    }

    /// <summary>
    /// Stores additional ThingDef DefNames excluded by the Bulk Pack command.
    /// The built-in exclusions are always active and cannot be removed in settings.
    /// </summary>
    public sealed class BulkPackHackSettings : ModSettings
    {
        public static readonly string[] DefaultExcludedPackDefNames =
        {
            "AncientHatch",
            "AncientHatchExit"
        };

        public string AdditionalExcludedPackDefNames = string.Empty;

        public HashSet<string> GetExcludedPackDefNames()
        {
            HashSet<string> result = new HashSet<string>(
                DefaultExcludedPackDefNames,
                StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(AdditionalExcludedPackDefNames))
            {
                return result;
            }

            string[] entries = AdditionalExcludedPackDefNames.Split(
                new[] { '\\r', '\\n', ',', ';' },
                StringSplitOptions.RemoveEmptyEntries);

            foreach (string entry in entries)
            {
                string defName = entry.Trim();
                if (!string.IsNullOrWhiteSpace(defName))
                {
                    result.Add(defName);
                }
            }

            return result;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(
                ref AdditionalExcludedPackDefNames,
                "additionalExcludedPackDefNames",
                string.Empty);

            base.ExposeData();
        }
    }
}
