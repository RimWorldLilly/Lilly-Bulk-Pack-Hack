using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// Lets players choose pack-excluded buildings by their displayed names instead of typing ThingDef DefNames.
    /// </summary>
    internal sealed class Dialog_BulkPackDefPicker : Window
    {
        private const float RowHeight = 34f;
        private readonly BulkPackHackSettings settings;
        private readonly HashSet<string> defaultExclusions;
        private readonly List<ThingDef> packableBuildingDefs;
        private string searchText = string.Empty;
        private Vector2 scrollPosition;

        public override Vector2 InitialSize => new Vector2(720f, 680f);

        public Dialog_BulkPackDefPicker(BulkPackHackSettings settings, BulkActionExclusionConfig exclusionConfig)
        {
            this.settings = settings;
            defaultExclusions = exclusionConfig != null
                ? exclusionConfig.GetExcludedDefNames("BulkPack")
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            packableBuildingDefs = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.category == ThingCategory.Building && def.Minifiable)
                .OrderBy(def => def.LabelCap.ToString(), StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            forcePause = false;
            draggable = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.Label(new Rect(0f, 0f, 105f, 28f), "Lilly_BPH_DefPickerSearch".Translate());
            string newSearchText = Widgets.TextField(
                new Rect(110f, 0f, inRect.width - 110f, 28f), searchText);
            if (!string.Equals(newSearchText, searchText, StringComparison.Ordinal))
            {
                searchText = newSearchText;
                scrollPosition = Vector2.zero;
            }

            HashSet<string> additionalExclusions = settings.GetAdditionalExcludedPackDefNames();
            List<string> unavailableNames = additionalExclusions
                .Where(name => DefDatabase<ThingDef>.GetNamedSilentFail(name) == null && MatchesSearch(name, searchText))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            List<ThingDef> filteredDefs = packableBuildingDefs
                .Where(def => MatchesSearch(def.LabelCap.ToString() + " " + def.defName, searchText))
                .ToList();

            int totalRows = unavailableNames.Count + filteredDefs.Count;
            Rect outRect = new Rect(0f, 36f, inRect.width, inRect.height - 76f);
            float viewHeight = Math.Max(outRect.height, totalRows * RowHeight);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, viewHeight);

            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
            float y = 0f;
            foreach (string unavailableName in unavailableNames)
            {
                Rect rowRect = new Rect(0f, y, viewRect.width, RowHeight);
                string rowLabel = unavailableName + " — " + "Lilly_BPH_DefPickerUninstalled".Translate();
                if (Widgets.ButtonText(rowRect, rowLabel))
                {
                    settings.SetAdditionalExcludedPackDefName(unavailableName, false);
                    BulkPackHackMod.SaveSettingsNow();
                }
                y += RowHeight;
            }

            foreach (ThingDef def in filteredDefs)
            {
                Rect rowRect = new Rect(0f, y, viewRect.width, RowHeight);
                string displayName = def.LabelCap.ToString() + " (" + def.defName + ")";
                if (defaultExclusions.Contains(def.defName))
                {
                    Widgets.Label(rowRect, displayName + " — " + "Lilly_BPH_DefPickerDefault".Translate());
                }
                else
                {
                    bool isExcluded = additionalExclusions.Contains(def.defName);
                    string actionLabel = isExcluded
                        ? "Lilly_BPH_DefPickerRemove".Translate()
                        : "Lilly_BPH_DefPickerAdd".Translate();
                    if (Widgets.ButtonText(rowRect, displayName + " — " + actionLabel))
                    {
                        settings.SetAdditionalExcludedPackDefName(def.defName, !isExcluded);
                        BulkPackHackMod.SaveSettingsNow();
                    }
                }
                y += RowHeight;
            }

            if (totalRows == 0)
            {
                Widgets.Label(new Rect(0f, 0f, viewRect.width, RowHeight),
                    "Lilly_BPH_DefPickerNoResults".Translate());
            }
            Widgets.EndScrollView();
            Widgets.Label(
                new Rect(0f, inRect.height - 32f, inRect.width, 28f),
                "Lilly_BPH_DefPickerStatus".Translate(totalRows, settings.GetAdditionalExcludedPackDefNames().Count));
        }

        private static bool MatchesSearch(string value, string search)
        {
            return string.IsNullOrWhiteSpace(search) ||
                   (!string.IsNullOrEmpty(value) &&
                    value.IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}
