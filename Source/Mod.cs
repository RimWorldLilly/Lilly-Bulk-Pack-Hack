using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace Lilly.BulkPackHack
{
    public sealed class BulkPackHackMod : Mod
    {
        public static BulkPackHackSettings Settings { get; private set; }
        internal static BulkActionExclusionConfig ExclusionConfig { get; private set; }

        public BulkPackHackMod(ModContentPack content) : base(content)
        {
            ExclusionConfig = BulkActionExclusionConfig.Load(content);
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
            listing.Label("Lilly_BPH_SettingsYamlFile".Translate());
            listing.Label("Lilly_BPH_SettingsCurrentDefaults".Translate());
            if (ExclusionConfig != null)
            {
                listing.Label(string.Join(", ", ExclusionConfig.GetExcludedDefNames("BulkPack")));
            }

            listing.Gap(8f);
            listing.Label("Lilly_BPH_SettingsAdditionalExclusions".Translate());
            Settings.AdditionalExcludedPackDefNames = listing.TextEntry(
                Settings.AdditionalExcludedPackDefNames ?? string.Empty,
                8);
            listing.Label("Lilly_BPH_SettingsInputHint".Translate());

            listing.Gap(12f);
            listing.Label("Lilly_BPH_SettingsPackOptionsHeader".Translate());
            listing.CheckboxLabeled(
                "Lilly_BPH_SkipZeroMarketValue".Translate(),
                ref Settings.SkipZeroMarketValueBuildings,
                "Lilly_BPH_SkipZeroMarketValueTip".Translate());

            listing.End();
        }
    }

    /// <summary>
    /// Stores user-added exclusions. Default exclusions are loaded from Config/BulkActionExclusions.yml.
    /// </summary>
    public sealed class BulkPackHackSettings : ModSettings
    {
        public string AdditionalExcludedPackDefNames = string.Empty;

        // Enabled by default: do not bulk-pack buildings with no market value.
        public bool SkipZeroMarketValueBuildings = true;

        public HashSet<string> GetExcludedPackDefNames()
        {
            HashSet<string> result = BulkPackHackMod.ExclusionConfig != null
                ? BulkPackHackMod.ExclusionConfig.GetExcludedDefNames("BulkPack")
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(AdditionalExcludedPackDefNames))
            {
                string[] entries = AdditionalExcludedPackDefNames.Split(
                    new[] { '\r', '\n', ',', ';' },
                    StringSplitOptions.RemoveEmptyEntries);

                foreach (string entry in entries)
                {
                    string defName = entry.Trim();
                    if (!string.IsNullOrWhiteSpace(defName))
                    {
                        result.Add(defName);
                    }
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
            Scribe_Values.Look(
                ref SkipZeroMarketValueBuildings,
                "skipZeroMarketValueBuildings",
                true);

            base.ExposeData();
        }
    }
}
