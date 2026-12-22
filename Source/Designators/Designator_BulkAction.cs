using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// Architect의 Bulk Actions 탭에 배치되는 즉시 실행 일괄 명령 및 구역 생성 도구.
    /// </summary>
    public sealed class Designator_BulkAction : Designator
    {
        public BulkActionKind Action { get; private set; }
        public bool IsZoneAction
        {
            get
            {
                return Action == BulkActionKind.FishingZone ||
                       Action == BulkActionKind.FertileGrowingZone ||
                       Action == BulkActionKind.NormalGrowingZone;
            }
        }

        public Designator_BulkAction(BulkActionKind action)
        {
            Action = action;

            switch (action)
            {
                case BulkActionKind.Mine:
                    Configure("Lilly_BPH_Mine", "UI/Designators/Mine", -98f);
                    break;
                case BulkActionKind.Deconstruct:
                    Configure("Lilly_BPH_Deconstruct", "UI/Designators/Deconstruct", -85f);
                    break;
                case BulkActionKind.Rescue:
                    Configure("Lilly_BPH_Rescue", "UI/Icons/Trainables/Rescue", -84f);
                    break;
                case BulkActionKind.Arrest:
                    Configure("Lilly_BPH_Arrest", "UI/Designators/Claim", -83f);
                    break;
                case BulkActionKind.FillIn:
                    Configure("Lilly_BPH_FillIn", "UI/Designators/FillCrater", -82f);
                    break;
                case BulkActionKind.WoodHarvest:
                    Configure("Lilly_BPH_WoodHarvest", "UI/Designators/HarvestWood", -97f);
                    break;
                case BulkActionKind.CropHarvest:
                    Configure("Lilly_BPH_CropHarvest", "UI/Designators/Harvest", -96f);
                    break;
                case BulkActionKind.OpenUnowned:
                    Configure("Lilly_BPH_Open", "UI/Designators/Open", -95f);
                    break;
                case BulkActionKind.ExecuteDowned:
                    Configure("Lilly_BPH_Execute", "UI/Designators/BulkConfirmKill", -94f);
                    break;
                case BulkActionKind.Hunt:
                    Configure("Lilly_BPH_Hunt", "UI/Designators/Hunt", -93f);
                    break;
                case BulkActionKind.Slaughter:
                    Configure("Lilly_BPH_Slaughter", "UI/Designators/Slaughter", -92f);
                    break;
                case BulkActionKind.Tame:
                    Configure("Lilly_BPH_Tame", "UI/Designators/Tame", -91f);
                    break;
                case BulkActionKind.Haul:
                    Configure("Lilly_BPH_Haul", "UI/Designators/Haul", -90f);
                    break;
                case BulkActionKind.EnableHandling:
                    Configure("Lilly_BPH_Handling", "UI/Designators/BulkHandling", -89f);
                    break;
                case BulkActionKind.Claim:
                    Configure("Lilly_BPH_Claim", "UI/Designators/Claim", -88f);
                    break;
                case BulkActionKind.CutWeeds:
                    Configure("Lilly_BPH_Weed", "UI/Designators/CutPlants", -87f);
                    break;
                case BulkActionKind.Cancel:
                    Configure("Lilly_BPH_Cancel", "UI/Designators/Cancel", -86f);
                    break;
                case BulkActionKind.FishingZone:
                    Configure("Lilly_BPH_FishingZone", "UI/Designators/ZoneCreate_Fishing", -100f);
                    break;
                case BulkActionKind.FertileGrowingZone:
                    Configure("Lilly_BPH_FertileGrowingZone", "UI/Designators/ZoneCreate_Growing", -99f);
                    break;
                case BulkActionKind.NormalGrowingZone:
                    Configure("Lilly_BPH_NormalGrowingZone", "UI/Designators/ZoneCreate_Growing", -98f);
                    break;
                case BulkActionKind.ExtinguishFires:
                    Configure("Lilly_BPH_ExtinguishFires", ThingDefOf.Fire.uiIcon, -81f);
                    break;
                case BulkActionKind.PrioritizeExtinguishFires:
                    Configure("Lilly_BPH_PrioritizeExtinguishFires", ThingDefOf.Fire.uiIcon, -80f);
                    break;
            }

            isOrder = true;
        }

        private void Configure(string translationKey, string iconPath, float order)
        {
            defaultLabel = translationKey.Translate();
            defaultDesc = (translationKey + "Desc").Translate();
            icon = ContentFinder<Texture2D>.Get(iconPath, true);
            Order = order;
        }

        private void Configure(string translationKey, Texture2D iconTexture, float order)
        {
            defaultLabel = translationKey.Translate();
            defaultDesc = (translationKey + "Desc").Translate();
            icon = iconTexture;
            Order = order;
        }

        public override bool Visible
        {
            get
            {
                // Keyz' Allow Utilities가 제공하는 KAU_FinishOffDesignation이 없으면 확인 사살 명령을 표시하지 않는다.
                if (Action == BulkActionKind.ExecuteDowned &&
                    DefDatabase<DesignationDef>.GetNamedSilentFail("KAU_FinishOffDesignation") == null)
                {
                    return false;
                }

                if (Action == BulkActionKind.FishingZone)
                {
                    if (!ModsConfig.OdysseyActive)
                    {
                        return false;
                    }

                    if (DebugSettings.godMode)
                    {
                        return true;
                    }

                    // Fishing research is supplied by Odyssey and is not exposed by every game's ResearchProjectDefOf build.
                    ResearchProjectDef fishingResearch =
                        DefDatabase<ResearchProjectDef>.GetNamedSilentFail("Fishing");
                    return fishingResearch != null && fishingResearch.IsFinished;
                }

                return true;
            }
        }

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                foreach (FloatMenuOption option in base.RightClickFloatMenuOptions)
                {
                    yield return option;
                }

                foreach (FloatMenuOption option in BulkCommandSelectionUtility.IndividualCommandOptions(
                    (BulkCommandId)System.Enum.Parse(typeof(BulkCommandId), Action.ToString())))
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
            BulkCommandUtility.Execute(Action, Find.CurrentMap);
        }
    }

    public enum BulkActionKind
    {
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
}
