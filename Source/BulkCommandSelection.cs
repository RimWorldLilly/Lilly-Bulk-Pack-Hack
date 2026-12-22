using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// Commands that can be included in the integrated bulk-command button.
    /// Names matching BulkActionKind are intentionally kept identical.
    /// </summary>
    public enum BulkCommandId
    {
        Pack,
        Hack,
        Mine,
        Deconstruct,
        Rescue,
        Arrest,
        FillIn,
        WoodHarvest,
        CropHarvest,
        OpenUnowned,
        ExecuteDowned,
        Hunt,
        Slaughter,
        Tame,
        Haul,
        EnableHandling,
        Claim,
        CutWeeds,
        Cancel,
        FishingZone,
        FertileGrowingZone,
        NormalGrowingZone,
        ExtinguishFires,
        PrioritizeExtinguishFires
    }

    internal static class BulkCommandSelectionUtility
    {
        private static readonly BulkCommandId[] allCommands =
        {
            BulkCommandId.Pack,
            BulkCommandId.Hack,
            BulkCommandId.Mine,
            BulkCommandId.Deconstruct,
            BulkCommandId.Rescue,
            BulkCommandId.Arrest,
            BulkCommandId.FillIn,
            BulkCommandId.WoodHarvest,
            BulkCommandId.CropHarvest,
            BulkCommandId.OpenUnowned,
            BulkCommandId.ExecuteDowned,
            BulkCommandId.Hunt,
            BulkCommandId.Slaughter,
            BulkCommandId.Tame,
            BulkCommandId.Haul,
            BulkCommandId.EnableHandling,
            BulkCommandId.Claim,
            BulkCommandId.CutWeeds,
            BulkCommandId.Cancel,
            BulkCommandId.FishingZone,
            BulkCommandId.FertileGrowingZone,
            BulkCommandId.NormalGrowingZone,
            BulkCommandId.ExtinguishFires,
            BulkCommandId.PrioritizeExtinguishFires
        };

        public static IReadOnlyList<BulkCommandId> AllCommands => allCommands;

        public static bool IsSelected(BulkCommandId command)
        {
            return ReadSelection().Contains(command);
        }

        public static int SelectedCount => ReadSelection().Count;

        public static string GetLabelKey(BulkCommandId command)
        {
            switch (command)
            {
                case BulkCommandId.Pack: return "Lilly_BPH_Pack";
                case BulkCommandId.Hack: return "Lilly_BPH_Hack";
                case BulkCommandId.OpenUnowned: return "Lilly_BPH_Open";
                case BulkCommandId.ExecuteDowned: return "Lilly_BPH_Execute";
                case BulkCommandId.EnableHandling: return "Lilly_BPH_Handling";
                case BulkCommandId.CutWeeds: return "Lilly_BPH_Weed";
                default: return "Lilly_BPH_" + command;
            }
        }

        public static void SetSelected(BulkCommandId command, bool selected, bool saveImmediately)
        {
            HashSet<BulkCommandId> selection = ReadSelection();
            if (selected)
            {
                selection.Add(command);
            }
            else
            {
                selection.Remove(command);
            }

            WriteSelection(selection);
            if (saveImmediately)
            {
                BulkPackHackMod.SaveSettingsNow();
            }
        }

        public static void Toggle(BulkCommandId command)
        {
            SetSelected(command, !IsSelected(command), true);
        }

        public static void SetAllSelected(bool selected)
        {
            HashSet<BulkCommandId> selection = selected
                ? new HashSet<BulkCommandId>(allCommands)
                : new HashSet<BulkCommandId>();

            WriteSelection(selection);
            BulkPackHackMod.SaveSettingsNow();
        }

        public static IEnumerable<FloatMenuOption> IndividualCommandOptions(BulkCommandId command)
        {
            yield return FloatMenuOption.CheckboxLabeled(
                GetLabelKey(command).Translate(),
                () => Toggle(command),
                IsSelected(command));
        }

        public static IEnumerable<FloatMenuOption> IntegratedCommandOptions()
        {
            yield return new FloatMenuOption(
                "Lilly_BPH_IntegratedSelectAll".Translate(),
                () => SetAllSelected(true));
            yield return new FloatMenuOption(
                "Lilly_BPH_IntegratedClearAll".Translate(),
                () => SetAllSelected(false));

            foreach (BulkCommandId command in allCommands)
            {
                yield return FloatMenuOption.CheckboxLabeled(
                    GetLabelKey(command).Translate(),
                    () => Toggle(command),
                    IsSelected(command));
            }
        }

        public static void ExecuteSelected(Map map)
        {
            if (map == null)
            {
                Messages.Message("Lilly_BPH_NoCurrentMap".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<BulkCommandId> selected = allCommands
                .Where(command => IsSelected(command) && IsAvailable(command))
                .OrderBy(ExecutionPriority)
                .ThenBy(command => Array.IndexOf(allCommands, command))
                .ToList();

            if (selected.Count == 0)
            {
                Messages.Message(
                    "Lilly_BPH_IntegratedNoCommands".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            foreach (BulkCommandId command in selected)
            {
                switch (command)
                {
                    case BulkCommandId.Pack:
                        BulkCommandUtility.QueuePackableUnownedAndHostile(map);
                        break;
                    case BulkCommandId.Hack:
                        BulkCommandUtility.HackAllOnCurrentMap(map);
                        break;
                    default:
                        BulkCommandUtility.Execute(
                            (BulkActionKind)Enum.Parse(typeof(BulkActionKind), command.ToString()),
                            map);
                        break;
                }
            }
        }

        private static int ExecutionPriority(BulkCommandId command)
        {
            // Clear old orders first. Hack before Pack because hackable buildings are
            // eligible for packing only after their CompHackable is marked as hacked.
            if (command == BulkCommandId.Cancel) return 0;
            if (command == BulkCommandId.Hack) return 1;
            if (command == BulkCommandId.Pack) return 2;
            return 3;
        }

        private static bool IsAvailable(BulkCommandId command)
        {
            if (command == BulkCommandId.ExecuteDowned)
            {
                return DefDatabase<DesignationDef>.GetNamedSilentFail("KAU_FinishOffDesignation") != null;
            }

            if (command == BulkCommandId.FishingZone)
            {
                if (!ModsConfig.OdysseyActive)
                {
                    return false;
                }

                if (DebugSettings.godMode)
                {
                    return true;
                }

                ResearchProjectDef fishingResearch =
                    DefDatabase<ResearchProjectDef>.GetNamedSilentFail("Fishing");
                return fishingResearch != null && fishingResearch.IsFinished;
            }

            return true;
        }

        private static HashSet<BulkCommandId> ReadSelection()
        {
            HashSet<BulkCommandId> result = new HashSet<BulkCommandId>();
            string stored = BulkPackHackMod.Settings?.IntegratedCommandSelection;
            if (string.IsNullOrWhiteSpace(stored))
            {
                return result;
            }

            foreach (string token in stored.Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (Enum.TryParse(token.Trim(), true, out BulkCommandId command) &&
                    Enum.IsDefined(typeof(BulkCommandId), command))
                {
                    result.Add(command);
                }
            }

            return result;
        }

        private static void WriteSelection(HashSet<BulkCommandId> selection)
        {
            if (BulkPackHackMod.Settings == null)
            {
                return;
            }

            BulkPackHackMod.Settings.IntegratedCommandSelection = string.Join(
                ",",
                allCommands.Where(selection.Contains).Select(command => command.ToString()));
        }
    }
}
