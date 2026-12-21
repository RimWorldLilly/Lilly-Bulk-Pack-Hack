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
        private static BulkPackHackMod instance;
        private static Vector2 settingsScrollPosition;

        public static BulkPackHackSettings Settings { get; private set; }
        internal static BulkActionExclusionConfig ExclusionConfig { get; private set; }

        public BulkPackHackMod(ModContentPack content) : base(content)
        {
            instance = this;
            ExclusionConfig = BulkActionExclusionConfig.Load(content);
            Settings = GetSettings<BulkPackHackSettings>();

            var harmony = new Harmony("lilly.bulkpackhack");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
        }

        public override string SettingsCategory()
        {
            return "Lilly_BPH_SettingsCategory".Translate();
        }

        internal static void SaveSettingsNow()
        {
            instance?.WriteSettings();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Rect viewRect = new Rect(
                0f,
                0f,
                Mathf.Max(0f, inRect.width - 16f),
                Mathf.Max(inRect.height + 650f, 1250f));

            Widgets.BeginScrollView(inRect, ref settingsScrollPosition, viewRect, true);
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(viewRect);

            listing.Label("Lilly_BPH_SettingsHeader".Translate());
            listing.Label("Lilly_BPH_SettingsDescription".Translate());

            listing.Gap(12f);
            listing.Label("Lilly_BPH_IntegratedSettingsHeader".Translate());
            listing.Label("Lilly_BPH_IntegratedSettingsDescription".Translate());
            foreach (BulkCommandId command in BulkCommandSelectionUtility.AllCommands)
            {
                bool currentValue = BulkCommandSelectionUtility.IsSelected(command);
                bool newValue = currentValue;
                listing.CheckboxLabeled(
                    BulkCommandSelectionUtility.GetLabelKey(command).Translate(),
                    ref newValue);
                if (newValue != currentValue)
                {
                    BulkCommandSelectionUtility.SetSelected(command, newValue, false);
                }
            }

            listing.Gap(16f);
            listing.Label("Lilly_BPH_SettingsPackSectionHeader".Translate());
            listing.Label("Lilly_BPH_SettingsYamlFile".Translate());
            listing.Label("Lilly_BPH_SettingsCurrentDefaults".Translate());
            if (ExclusionConfig != null)
            {
                listing.Label(FormatDefNames(ExclusionConfig.GetExcludedDefNames("BulkPack")));
            }

            listing.Gap(8f);
            listing.Label("Lilly_BPH_SettingsAdditionalExclusions".Translate());
            listing.Label("Lilly_BPH_SettingsAdditionalCount".Translate(
                Settings.GetAdditionalExcludedPackDefNames().Count));
            if (Widgets.ButtonText(listing.GetRect(32f), "Lilly_BPH_SettingsOpenPicker".Translate()))
            {
                Find.WindowStack.Add(new Dialog_BulkPackDefPicker(Settings, ExclusionConfig));
            }

            listing.Gap(12f);
            listing.Label("Lilly_BPH_SettingsPackOptionsHeader".Translate());
            listing.CheckboxLabeled(
                "Lilly_BPH_SkipZeroMarketValue".Translate(),
                ref Settings.SkipZeroMarketValueBuildings,
                "Lilly_BPH_SkipZeroMarketValueTip".Translate());

            listing.End();
            Widgets.EndScrollView();
        }

        private static string FormatDefNames(IEnumerable<string> defNames)
        {
            return string.Join(", ", defNames
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .Select(name =>
                {
                    ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                    return def != null ? def.LabelCap.ToString() + " (" + name + ")" : name;
                }));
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

        // Comma-separated BulkCommandId values selected for the integrated command.
        public string IntegratedCommandSelection = string.Empty;

        internal HashSet<string> GetAdditionalExcludedPackDefNames()
        {
            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(AdditionalExcludedPackDefNames)) return result;

            string[] entries = AdditionalExcludedPackDefNames.Split(
                new[] { '\r', '\n', ',', ';' },
                StringSplitOptions.RemoveEmptyEntries);
            foreach (string entry in entries)
            {
                string defName = entry.Trim();
                if (!string.IsNullOrWhiteSpace(defName)) result.Add(defName);
            }
            return result;
        }

        internal void SetAdditionalExcludedPackDefName(string defName, bool excluded)
        {
            if (string.IsNullOrWhiteSpace(defName)) return;
            HashSet<string> names = GetAdditionalExcludedPackDefNames();
            if (excluded) names.Add(defName.Trim());
            else names.Remove(defName.Trim());
            AdditionalExcludedPackDefNames = string.Join(
                "\n", names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase));
        }

        public HashSet<string> GetExcludedPackDefNames()
        {
            HashSet<string> result = BulkPackHackMod.ExclusionConfig != null
                ? BulkPackHackMod.ExclusionConfig.GetExcludedDefNames("BulkPack")
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string defName in GetAdditionalExcludedPackDefNames()) result.Add(defName);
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
            Scribe_Values.Look(
                ref IntegratedCommandSelection,
                "integratedCommandSelection",
                string.Empty);

            base.ExposeData();
        }
    }
}
