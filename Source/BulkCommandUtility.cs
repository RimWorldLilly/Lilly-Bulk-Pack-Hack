using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// 현재 보고 있는 맵에 대한 일괄 명령과 일괄 구역 생성을 처리한다.
    /// </summary>
    internal static class BulkCommandUtility
    {
        public static void Execute(BulkActionKind action, Map map)
        {
            if (map == null)
            {
                Messages.Message("Lilly_BPH_NoCurrentMap".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }

            switch (action)
            {
                case BulkActionKind.Mine:
                    MineAllOnCurrentMap(map);
                    break;
                case BulkActionKind.Deconstruct:
                    DeconstructBuildings(map);
                    break;
                case BulkActionKind.WoodHarvest:
                    HarvestMatureTrees(map);
                    break;
                case BulkActionKind.CropHarvest:
                    HarvestMatureCrops(map);
                    break;
                case BulkActionKind.OpenUnowned:
                    OpenEligibleObjects(map);
                    break;
                case BulkActionKind.ExecuteDowned:
                    ExecuteDownedHostiles(map);
                    break;
                case BulkActionKind.Rescue:
                    QueueRescueJobs(map);
                    break;
                case BulkActionKind.Arrest:
                    QueueArrestJobs(map);
                    break;
                case BulkActionKind.ExtinguishFires:
                    QueueFireExtinguishingJobs(map);
                    break;
                case BulkActionKind.PrioritizeExtinguishFires:
                    PrioritizeFireExtinguishingJobs(map);
                    break;
                case BulkActionKind.FillIn:
                    FillAllCraters(map);
                    break;
                case BulkActionKind.Hunt:
                    DesignateHunt(map);
                    break;
                case BulkActionKind.Slaughter:
                    DesignateSlaughter(map);
                    break;
                case BulkActionKind.Tame:
                    DesignateTame(map);
                    break;
                case BulkActionKind.Haul:
                    DesignateHaul(map);
                    break;
                case BulkActionKind.EnableHandling:
                    EnableHandlingForColonists(map);
                    break;
                case BulkActionKind.Claim:
                    ClaimClaimableThings(map);
                    break;
                case BulkActionKind.CutWeeds:
                    DesignateWeedsForCutting(map);
                    break;
                case BulkActionKind.Cancel:
                    CancelAllCancelableOrders(map);
                    break;
                case BulkActionKind.FishingZone:
                    CreateFishingZones(map);
                    break;
                case BulkActionKind.FertileGrowingZone:
                    CreateGrowingZones(map, true);
                    break;
                case BulkActionKind.NormalGrowingZone:
                    CreateGrowingZones(map, false);
                    break;
            }
        }

        /// <summary>
        /// Minifiable 건물에 바닐라 Uninstall 지시만 추가한다.
        /// 실제 포장 작업은 바닐라 WorkGiver_Uninstall이 림에게 배정한다.
        /// </summary>
        public static void QueuePackableUnownedAndHostile(Map map)
        {
            if (map == null)
            {
                Messages.Message("Lilly_BPH_NoCurrentMap".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<Thing> allThings = map.listerThings.AllThings.ToList();
            List<Building> eligibleTargets = new List<Building>();
            HashSet<string> excludedPackDefNames = BulkPackHackMod.Settings != null
                ? BulkPackHackMod.Settings.GetExcludedPackDefNames()
                : BulkPackHackMod.ExclusionConfig != null
                    ? BulkPackHackMod.ExclusionConfig.GetExcludedDefNames("BulkPack")
                    : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int minifiableBuildingCount = 0;
            int excludedByDefNameCount = 0;
            int excludedNotHackedCount = 0;
            int playerOwnedCount = 0;
            int hostileOwnedCount = 0;
            int neutralOwnedCount = 0;
            int unownedCount = 0;
            int excludedNotClaimableCount = 0;
            int excludedUnopenedCrateCount = 0;
            int excludedZeroMarketValueCount = 0;
            int excludedNoWorkCount = 0;
            int alreadyDesignatedCount = 0;
            int deconstructConflictCount = 0;
            int newlyDesignatedCount = 0;

            foreach (Thing thing in allThings)
            {
                if (thing == null ||
                    thing.Destroyed ||
                    !thing.Spawned ||
                    thing.Map != map ||
                    thing is not Building building ||
                    building.def == null ||
                    !building.def.Minifiable)
                {
                    continue;
                }

                minifiableBuildingCount++;

                // Hackable buildings must be fully hacked before they can be packed.
                // This check comes before ownership/claimability so always-uninstallable
                // and hostile-owned buildings cannot bypass the hack requirement.
                CompHackable hackable = building.TryGetComp<CompHackable>();
                if (hackable != null && !hackable.IsHacked)
                {
                    excludedNotHackedCount++;
                    continue;
                }

                // Loot crates must not be packed while they still contain unknown/unopened contents.
                // Building_Casket.ClaimableBy returns false until those contents have been revealed.
                if (building is Building_Crate lootCrate &&
                    lootCrate.HasAnyContents &&
                    !lootCrate.ClaimableBy(Faction.OfPlayer).Accepted)
                {
                    excludedNotClaimableCount++;
                    excludedUnopenedCrateCount++;
                    continue;
                }

                Faction owner = building.Faction;
                bool eligibleOwner = false;

                if (owner == null)
                {
                    unownedCount++;

                    // Match vanilla Designator_Uninstall.CanDesignateThing:
                    // unowned buildings must be claimable unless their Def is always uninstallable.
                    bool alwaysUninstallable = building.def.building != null &&
                                               building.def.building.alwaysUninstallable;
                    eligibleOwner = alwaysUninstallable ||
                                    building.ClaimableBy(Faction.OfPlayer).Accepted;

                    if (!eligibleOwner)
                    {
                        excludedNotClaimableCount++;
                    }
                }
                else if (owner == Faction.OfPlayer)
                {
                    playerOwnedCount++;
                }
                else if (owner.HostileTo(Faction.OfPlayer))
                {
                    hostileOwnedCount++;
                    eligibleOwner = true;
                }
                else
                {
                    neutralOwnedCount++;
                }

                if (!eligibleOwner)
                {
                    continue;
                }

                // 기본 및 사용자 설정 DefName 제외 목록에 포함된 건물은 포장 후보에서 제외한다.
                if (excludedPackDefNames.Contains(building.def.defName))
                {
                    excludedByDefNameCount++;
                    continue;
                }

                // Keep the existing option behavior: all zero/negative-market-value buildings are skipped.
                if (BulkPackHackMod.Settings != null &&
                    BulkPackHackMod.Settings.SkipZeroMarketValueBuildings &&
                    building.MarketValue <= 0f)
                {
                    excludedZeroMarketValueCount++;
                    continue;
                }

                // 바닐라 Uninstall 지정자는 Frame 또는 작업량 0인 대상은 즉시 처리한다.
                // 이 명령은 림에게 작업을 맡기므로 이러한 대상은 제외한다.
                if (building.def.IsFrame ||
                    building.GetStatValue(StatDefOf.WorkToBuild, true, -1) <= 0f)
                {
                    excludedNoWorkCount++;
                    continue;
                }

                eligibleTargets.Add(building);
            }

            foreach (Building building in eligibleTargets)
            {
                if (map.designationManager.DesignationOn(building, DesignationDefOf.Uninstall) != null)
                {
                    alreadyDesignatedCount++;
                    continue;
                }

                if (map.designationManager.DesignationOn(building, DesignationDefOf.Deconstruct) != null)
                {
                    deconstructConflictCount++;
                    continue;
                }

                // 바닐라 Designator_Uninstall.DesignateThing과 동일한 소유권 처리.
                if (building.Faction != Faction.OfPlayer)
                {
                    building.SetFaction(Faction.OfPlayer, null);
                }

                map.designationManager.AddDesignation(
                    new Designation(building, DesignationDefOf.Uninstall, null));
                newlyDesignatedCount++;
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera(null);
            string report = "Lilly_BPH_PackReport".Translate(
                allThings.Count,
                minifiableBuildingCount,
                playerOwnedCount,
                hostileOwnedCount,
                neutralOwnedCount,
                unownedCount,
                eligibleTargets.Count,
                newlyDesignatedCount,
                alreadyDesignatedCount,
                excludedNoWorkCount,
                deconstructConflictCount,
                excludedByDefNameCount,
                excludedNotClaimableCount,
                excludedZeroMarketValueCount,
                excludedNotHackedCount);

            Messages.Message(
                report,
                newlyDesignatedCount > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput,
                false);
        }

        /// <summary>
        /// 현재 맵의 해킹 가능한 객체를 즉시 해킹한다.
        /// </summary>
        public static void HackAllOnCurrentMap(Map map)
        {
            if (map == null)
            {
                Messages.Message("Lilly_BPH_NoCurrentMap".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }

            int hackedCount = 0;
            foreach (Thing thing in map.listerThings.AllThings.ToList())
            {
                if (thing == null || thing.Destroyed || !thing.Spawned)
                {
                    continue;
                }

                CompHackable hackable = thing.TryGetComp<CompHackable>();
                if (hackable == null ||
                    hackable.IsHacked ||
                    hackable.LockedOut ||
                    hackable.Props.onlyRemotelyHackable)
                {
                    continue;
                }

                hackable.HackNow();
                hackedCount++;
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera(null);
            if (hackedCount > 0)
            {
                Messages.Message(
                    "Lilly_BPH_HackQueued".Translate(hackedCount),
                    MessageTypeDefOf.PositiveEvent,
                    false);
            }
            else
            {
                Messages.Message(
                    "Lilly_BPH_NoHackTargets".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
            }
        }

        /// <summary>
        /// 현재 맵의 모든 채굴 가능 객체에 바닐라 Mine 지시를 셀 단위로 추가한다.
        /// </summary>
        private static void MineAllOnCurrentMap(Map map)
        {
            HashSet<IntVec3> visitedCells = new HashSet<IntVec3>();
            List<IntVec3> newCells = new List<IntVec3>();
            int mineableCount = 0;
            int alreadyMineCount = 0;
            int mineVeinCount = 0;
            int duplicateCellCount = 0;

            foreach (Thing thing in map.listerThings.AllThings.ToList())
            {
                if (thing == null || thing.Destroyed || !thing.Spawned ||
                    thing.Map != map || thing.def == null || !thing.def.mineable)
                {
                    continue;
                }

                mineableCount++;
                IntVec3 cell = thing.Position;
                if (!visitedCells.Add(cell))
                {
                    duplicateCellCount++;
                    continue;
                }

                if (map.designationManager.DesignationAt(cell, DesignationDefOf.Mine) != null)
                {
                    alreadyMineCount++;
                    continue;
                }

                if (map.designationManager.DesignationAt(cell, DesignationDefOf.MineVein) != null)
                {
                    mineVeinCount++;
                    continue;
                }

                newCells.Add(cell);
            }

            foreach (IntVec3 cell in newCells)
            {
                map.designationManager.AddDesignation(
                    new Designation(cell, DesignationDefOf.Mine, null));
                map.designationManager.TryRemoveDesignation(cell, DesignationDefOf.SmoothWall);
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera(null);
            Messages.Message(
                "Lilly_BPH_MineReport".Translate(
                    mineableCount,
                    visitedCells.Count,
                    newCells.Count,
                    alreadyMineCount,
                    mineVeinCount,
                    duplicateCellCount),
                newCells.Count > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput,
                false);
        }

        /// <summary>
        /// 성숙한 나무에 바닐라 HarvestPlant(목재 수확) 지시를 추가한다.
        /// </summary>
        private static void HarvestMatureTrees(Map map)
        {
            int found = 0;
            int already = 0;
            int added = 0;
            int protectedCount = 0;

            foreach (Plant plant in GetSpawnedPlants(map))
            {
                if (plant.def.plant == null ||
                    !plant.def.plant.IsTree ||
                    plant.def.plant.isStump ||
                    plant.LifeStage != PlantLifeStage.Mature ||
                    !plant.HarvestableNow)
                {
                    continue;
                }

                found++;
                if (IsPreventCutting(plant))
                {
                    protectedCount++;
                    continue;
                }

                if (map.designationManager.DesignationOn(plant, DesignationDefOf.HarvestPlant) != null)
                {
                    already++;
                    continue;
                }

                map.designationManager.AddDesignation(
                    new Designation(plant, DesignationDefOf.HarvestPlant, null));
                added++;
            }

            Report("Lilly_BPH_WoodHarvestReport", new object[] { found, added, already, protectedCount }, added);
        }

        /// <summary>
        /// 수확 가능한 Standard 작물 중 성장 단계가 Mature인 작물에 HarvestPlant 지시를 추가한다.
        /// </summary>
        private static void HarvestMatureCrops(Map map)
        {
            int found = 0;
            int already = 0;
            int added = 0;
            int noYield = 0;
            int protectedCount = 0;

            foreach (Plant plant in GetSpawnedPlants(map))
            {
                if (plant.def.plant == null ||
                    plant.def.plant.harvestTag != "Standard" ||
                    plant.LifeStage != PlantLifeStage.Mature ||
                    !plant.HarvestableNow)
                {
                    continue;
                }

                found++;
                if (IsPreventCutting(plant))
                {
                    protectedCount++;
                    continue;
                }

                if (!plant.CanYieldNow())
                {
                    noYield++;
                    continue;
                }

                if (map.designationManager.DesignationOn(plant, DesignationDefOf.HarvestPlant) != null)
                {
                    already++;
                    continue;
                }

                map.designationManager.AddDesignation(
                    new Designation(plant, DesignationDefOf.HarvestPlant, null));
                added++;
            }

            Report("Lilly_BPH_CropHarvestReport", new object[] { found, added, already, noYield, protectedCount }, added);
        }

        /// <summary>
        /// 실제로 열 수 있는 객체에 Open 지시를 추가한다.
        /// 일반 객체는 무소유만 대상으로 하며, 관/매장 시설은 플레이어 소유인 경우에만 제외한다.
        /// </summary>
        private static void OpenEligibleObjects(Map map)
        {
            int openableFound = 0;
            int ownedSkipped = 0;
            int casketSkipped = 0;
            int already = 0;
            int added = 0;

            foreach (Thing thing in map.listerThings.AllThings.ToList())
            {
                if (thing == null || thing.Destroyed || !thing.Spawned)
                {
                    continue;
                }

                IOpenable openable = thing as IOpenable;
                if (openable == null || !openable.CanOpen)
                {
                    continue;
                }

                openableFound++;

                // Only actual corpse/cryptosleep caskets are treated as caskets here.
                // Building_Crate also inherits Building_Casket, so checking the base type
                // would incorrectly classify reward crates as burial facilities.
                bool isCasketOrBurial = thing is Building_CorpseCasket ||
                                        thing is Building_CryptosleepCasket;

                // Player-owned caskets and burial structures are protected from bulk opening.
                // Unowned or non-player-owned caskets remain eligible.
                if (isCasketOrBurial && thing.Faction == Faction.OfPlayer)
                {
                    casketSkipped++;
                    continue;
                }

                // Preserve the factionless-only rule for ordinary containers.
                // Caskets/burial structures have the separate player-ownership rule above.
                if (!isCasketOrBurial && thing.Faction != null)
                {
                    ownedSkipped++;
                    continue;
                }

                if (map.designationManager.DesignationOn(thing, DesignationDefOf.Open) != null)
                {
                    already++;
                    continue;
                }

                map.designationManager.AddDesignation(
                    new Designation(thing, DesignationDefOf.Open, null));
                added++;
            }

            Report(
                "Lilly_BPH_OpenReport",
                new object[] { openableFound, added, already, ownedSkipped, casketSkipped },
                added);
        }

        /// <summary>
        /// 쓰러진 적대 Pawn에 Allow Tool의 확인 사살 작업 표식만 추가한다.
        /// 실제 작업자 선택과 작업 배정은 Allow Tool이 처리한다.
        /// </summary>
        private static void ExecuteDownedHostiles(Map map)
        {
            // Keyz' Allow Utilities provides KAU_FinishOffDesignation and WorkGiver_FinishOff.
            // Only add the marker here; let its work system choose and assign colonists.
            DesignationDef finishOffDesignation =
                DefDatabase<DesignationDef>.GetNamedSilentFail("KAU_FinishOffDesignation");

            if (finishOffDesignation == null)
            {
                Messages.Message(
                    "Lilly_BPH_FinishOffRequiresAllowTool".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            List<Pawn> targets = map.listerThings.AllThings
                .OfType<Pawn>()
                .Where(p => p.Spawned &&
                            p.Downed &&
                            !p.Dead &&
                            p.Faction != null &&
                            p.Faction.HostileTo(Faction.OfPlayer))
                .ToList();

            int added = 0;
            int alreadyDesignated = 0;

            foreach (Pawn target in targets)
            {
                if (map.designationManager.DesignationOn(target, finishOffDesignation) != null)
                {
                    alreadyDesignated++;
                    continue;
                }

                map.designationManager.AddDesignation(
                    new Designation(target, finishOffDesignation, null));
                added++;
            }

            Report(
                "Lilly_BPH_ExecuteReport",
                new object[] { targets.Count, added, alreadyDesignated },
                added);
        }

        /// <summary>
        /// 현재 맵의 플레이어 세력 다운 Pawn을 바닐라 Rescue 작업으로 구조하도록 정착민 대기열에 추가한다.
        /// TryTakeOrderedJob의 requestQueueing을 사용해 기존 작업을 강제로 중단하지 않는다.
        /// </summary>
        private static void QueueRescueJobs(Map map)
        {
            // Keep the full downed list for diagnostics. Candidate eligibility follows
            // FloatMenuOptionProvider_RescuePawn, not a player-faction-only restriction.
            List<Pawn> downedPawns = map.mapPawns.SpawnedDownedPawns
                .Where(target => target != null && target.Spawned && !target.Dead)
                .ToList();
            List<Pawn> targets = downedPawns
                .Where(IsVanillaRescueTarget)
                .ToList();

            List<Pawn> rescuers = GetBulkActionWorkers(map);
            Dictionary<Pawn, int> assignedJobs = rescuers.ToDictionary(pawn => pawn, pawn => 0);

            int queued = 0;
            int alreadyRescuing = 0;
            int noAvailableRescuer = 0;
            int noSuitableBed = 0;
            int queueRejected = 0;

            foreach (Pawn target in targets)
            {
                if (HasActiveJobTargetingPawn(map, JobDefOf.Rescue, target))
                {
                    alreadyRescuing++;
                    continue;
                }

                bool foundRescuer = false;
                bool foundBed = false;
                bool assigned = false;

                foreach (Pawn rescuer in rescuers.OrderBy(pawn => assignedJobs[pawn]))
                {
                    // A player-issued rescue uses forced=true, which permits rescuing
                    // non-hostile pawns belonging to another faction. Recheck reachability
                    // and reservation explicitly before queueing the job.
                    if (!HealthAIUtility.CanRescueNow(rescuer, target, true) ||
                        !rescuer.CanReach(target, PathEndMode.OnCell, Danger.Deadly, false, false, TraverseMode.ByPawn) ||
                        !rescuer.CanReserve(target, 1, -1, null, false))
                    {
                        continue;
                    }

                    foundRescuer = true;

                    // Match the vanilla rescue float-menu bed lookup.
                    Building_Bed bed = RestUtility.FindBedFor(
                        target,
                        rescuer,
                        false,
                        false,
                        null);

                    if (bed == null)
                    {
                        bed = RestUtility.FindBedFor(
                            target,
                            rescuer,
                            false,
                            true,
                            null);
                    }

                    if (bed == null)
                    {
                        continue;
                    }

                    foundBed = true;
                    Job job = JobMaker.MakeJob(JobDefOf.Rescue, target, bed);
                    job.count = 1;

                    // Queue after the rescuer's current work; never forcibly interrupt it.
                    if (rescuer.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), true))
                    {
                        assignedJobs[rescuer]++;
                        queued++;
                        assigned = true;
                        break;
                    }

                }

                if (assigned)
                {
                    continue;
                }

                if (!foundRescuer)
                {
                    noAvailableRescuer++;
                }
                else if (!foundBed)
                {
                    noSuitableBed++;
                }
                else
                {
                    queueRejected++;
                }
            }

            Report(
                "Lilly_BPH_RescueReport",
                new object[] { downedPawns.Count, targets.Count, queued, alreadyRescuing, noAvailableRescuer, noSuitableBed, queueRejected },
                queued);
        }

        /// <summary>
        /// Mirrors the vanilla manual Rescue float-menu eligibility for the target pawn.
        /// Friendly and allied factions are accepted; hostile factions and pawns handled by
        /// other systems (prisoners, slaves, colony mechs, suckling babies) are excluded.
        /// </summary>
        private static bool IsVanillaRescueTarget(Pawn target)
        {
            if (target == null ||
                !target.Spawned ||
                target.Dead ||
                !HealthAIUtility.WantsToBeRescued(target) ||
                target.mindState.WillJoinColonyIfRescued ||
                target.IsPrisonerOfColony ||
                target.IsSlaveOfColony ||
                target.IsColonyMech ||
                (target.Faction != null && target.Faction.HostileTo(Faction.OfPlayer)))
            {
                return false;
            }

            ChildcareUtility.BreastfeedFailReason? breastfeedFailReason;
            if (ChildcareUtility.CanSuckle(target, out breastfeedFailReason))
            {
                return false;
            }

            if (!HealthAIUtility.ShouldSeekMedicalRest(target) &&
                target.ageTracker.CurLifeStage.alwaysDowned)
            {
                return false;
            }

            return target.playerSettings == null ||
                   target.playerSettings.medCare != MedicalCareCategory.NoCare;
        }

        /// <summary>
        /// 적대 세력 Pawn만 바닐라 Arrest 작업으로 체포하도록 정착민 대기열에 추가한다.
        /// </summary>
        /// <summary>
        /// 현재 맵의 모든 화재를 확인해 소방이 가능한 정착민에게 바닐라 BeatFire 작업을 대기열로 추가한다.
        /// 기존 작업은 강제로 중단하지 않으며, 현재 작업/대기열에 이미 포함된 화재는 중복 등록하지 않는다.
        /// </summary>
        private static void QueueFireExtinguishingJobs(Map map)
        {
            List<Fire> fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire)
                .OfType<Fire>()
                .Where(fire => fire != null &&
                               fire.Spawned &&
                               !fire.Destroyed &&
                               fire.Map == map)
                .ToList();

            List<Pawn> firefighters = GetBulkActionWorkers(map)
                .Where(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Firefighter))
                .ToList();
            Dictionary<Pawn, int> assignedJobs = firefighters.ToDictionary(pawn => pawn, pawn => 0);

            int queued = 0;
            int alreadyHandled = 0;
            int noAvailableFirefighter = 0;

            foreach (Fire fire in fires)
            {
                if (HasActiveOrQueuedFireJob(map, fire))
                {
                    alreadyHandled++;
                    continue;
                }

                bool assigned = false;
                foreach (Pawn firefighter in firefighters.OrderBy(pawn => assignedJobs[pawn]))
                {
                    if (!CanPrioritizeFire(firefighter, fire))
                    {
                        continue;
                    }

                    Job job = JobMaker.MakeJob(JobDefOf.BeatFire, fire);
                    // 요청 대기열을 사용해 현재 작업을 강제로 끊지 않는다.
                    if (firefighter.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), true))
                    {
                        assignedJobs[firefighter]++;
                        queued++;
                        assigned = true;
                        break;
                    }
                }

                if (!assigned)
                {
                    noAvailableFirefighter++;
                }
            }

            Report(
                "Lilly_BPH_ExtinguishFiresReport",
                new object[] { fires.Count, queued, alreadyHandled, noAvailableFirefighter },
                queued);
        }

        /// <summary>
        /// Immediately prioritizes one vanilla BeatFire job per available firefighter.
        /// Existing queued jobs are temporarily saved and restored after the urgent fire job.
        /// </summary>
        private static void PrioritizeFireExtinguishingJobs(Map map)
        {
            List<Fire> fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire)
                .OfType<Fire>()
                .Where(fire => fire != null &&
                               fire.Spawned &&
                               !fire.Destroyed &&
                               fire.Map == map)
                .ToList();

            List<Pawn> firefighters = GetBulkActionWorkers(map)
                .Where(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Firefighter))
                .ToList();
            HashSet<Pawn> assignedFirefighters = new HashSet<Pawn>();

            int prioritized = 0;
            int alreadyHandled = 0;
            int noImmediatelyAvailableFirefighter = 0;

            foreach (Fire fire in fires)
            {
                // Skip fires already being handled or included in a queued multi-fire job.
                // A queued single-fire BeatFire is promoted to this urgent assignment below.
                if (HasActiveFireJob(map, fire) || HasQueuedNearbyFireJob(map, fire))
                {
                    alreadyHandled++;
                    continue;
                }

                bool assigned = false;
                foreach (Pawn firefighter in firefighters)
                {
                    if (assignedFirefighters.Contains(firefighter) ||
                        firefighter.CurJobDef == JobDefOf.BeatFire ||
                        firefighter.CurJobDef == JobDefOf.ExtinguishFiresNearby ||
                        !CanPrioritizeFire(firefighter, fire))
                    {
                        continue;
                    }

                    Job currentJob = firefighter.CurJob;
                    if (currentJob != null &&
                        !currentJob.def.isIdle &&
                        (!firefighter.jobs.IsCurrentJobPlayerInterruptible() ||
                         currentJob.def.forceCompleteBeforeNextJob))
                    {
                        continue;
                    }

                    // TryTakeOrderedJob(false) clears the pawn's existing job queue before
                    // taking over an interruptible current job. Save it so non-fire work
                    // remains queued behind this urgent firefighting job.
                    JobQueue previousQueue = firefighter.jobs.CaptureAndClearJobQueue();
                    Job job = JobMaker.MakeJob(JobDefOf.BeatFire, fire);
                    bool accepted = firefighter.jobs.TryTakeOrderedJob(
                        job,
                        new JobTag?(JobTag.Misc),
                        false);

                    if (accepted)
                    {
                        // Remove only the old queued single-fire order for this fire.
                        // Keep and restore all unrelated work after the urgent job.
                        previousQueue.RemoveAll(
                            firefighter,
                            queuedJob => queuedJob != null &&
                                         queuedJob.def == JobDefOf.BeatFire &&
                                         queuedJob.AnyTargetIs(fire));
                        firefighter.jobs.RestoreCapturedJobs(previousQueue);
                        RemoveQueuedBeatFireJobs(map, fire, firefighter);

                        assignedFirefighters.Add(firefighter);
                        prioritized++;
                        assigned = true;
                        break;
                    }

                    firefighter.jobs.RestoreCapturedJobs(previousQueue);
                }

                if (!assigned)
                {
                    noImmediatelyAvailableFirefighter++;
                }
            }

            Report(
                "Lilly_BPH_PrioritizeExtinguishFiresReport",
                new object[] { fires.Count, prioritized, alreadyHandled, noImmediatelyAvailableFirefighter },
                prioritized);
        }

        private static bool HasActiveFireJob(Map map, Fire fire)
        {
            foreach (Pawn pawn in GetSpawnedPawns(map))
            {
                if (IsFireJobTargeting(pawn.CurJob, fire))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasQueuedNearbyFireJob(Map map, Fire fire)
        {
            foreach (Pawn pawn in GetSpawnedPawns(map))
            {
                foreach (QueuedJob queuedJob in pawn.jobs.jobQueue)
                {
                    if (queuedJob != null &&
                        queuedJob.job != null &&
                        queuedJob.job.def == JobDefOf.ExtinguishFiresNearby &&
                        queuedJob.job.AnyTargetIs(fire))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void RemoveQueuedBeatFireJobs(Map map, Fire fire, Pawn assignedFirefighter)
        {
            foreach (Pawn pawn in GetSpawnedPawns(map))
            {
                if (pawn == assignedFirefighter)
                {
                    continue;
                }

                pawn.jobs.jobQueue.RemoveAll(
                    pawn,
                    job => job != null &&
                           job.def == JobDefOf.BeatFire &&
                           job.AnyTargetIs(fire));
            }
        }

        /// <summary>
        /// Mirrors the manual vanilla firefighting order: respects Firefighter work incapability,
        /// the pawn's allowed area, reachability, and faction restrictions for fires attached to pawns.
        /// </summary>
        private static bool CanPrioritizeFire(Pawn firefighter, Fire fire)
        {
            if (firefighter == null ||
                fire == null ||
                !firefighter.Spawned ||
                firefighter.Dead ||
                firefighter.Downed ||
                firefighter.WorkTypeIsDisabled(WorkTypeDefOf.Firefighter) ||
                !fire.Position.InAllowedArea(firefighter))
            {
                return false;
            }

            Pawn burningPawn = fire.parent as Pawn;
            if (burningPawn != null)
            {
                if (burningPawn == firefighter)
                {
                    return false;
                }

                if ((burningPawn.Faction == null || burningPawn.Faction != firefighter.Faction) &&
                    (burningPawn.HostFaction == null ||
                     (burningPawn.HostFaction != firefighter.Faction &&
                      burningPawn.HostFaction != firefighter.HostFaction)))
                {
                    return false;
                }

                if (!fire.Map.areaManager.Home[fire.Position] &&
                    IntVec3Utility.ManhattanDistanceFlat(firefighter.Position, burningPawn.Position) > 15)
                {
                    return false;
                }

                return firefighter.CanReach(
                    burningPawn,
                    PathEndMode.Touch,
                    Danger.Deadly,
                    false,
                    false,
                    TraverseMode.ByPawn);
            }

            return firefighter.CanReach(
                fire,
                PathEndMode.Touch,
                Danger.Deadly,
                false,
                false,
                TraverseMode.ByPawn);
        }

        private static bool HasActiveOrQueuedFireJob(Map map, Fire fire)
        {
            foreach (Pawn pawn in GetSpawnedPawns(map))
            {
                if (IsFireJobTargeting(pawn.CurJob, fire))
                {
                    return true;
                }

                foreach (QueuedJob queuedJob in pawn.jobs.jobQueue)
                {
                    if (queuedJob != null && IsFireJobTargeting(queuedJob.job, fire))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsFireJobTargeting(Job job, Fire fire)
        {
            return job != null &&
                   (job.def == JobDefOf.BeatFire || job.def == JobDefOf.ExtinguishFiresNearby) &&
                   job.AnyTargetIs(fire);
        }

        private static void QueueArrestJobs(Map map)
        {
            List<Pawn> hostileTargets = GetSpawnedPawns(map)
                .Where(target => target.Faction != null &&
                                 target.Faction.HostileTo(Faction.OfPlayer))
                .ToList();

            List<Pawn> arrestors = GetBulkActionWorkers(map);
            Dictionary<Pawn, int> assignedJobs = arrestors.ToDictionary(pawn => pawn, pawn => 0);

            int queued = 0;
            int alreadyArresting = 0;
            int downedGuiltySkipped = 0;
            int noAvailableArrestor = 0;
            int noPrisonerBed = 0;
            int queueRejected = 0;

            foreach (Pawn target in hostileTargets)
            {
                if (HasActiveJobTargetingPawn(map, JobDefOf.Arrest, target))
                {
                    alreadyArresting++;
                    continue;
                }

                // Match the vanilla Arrest float-menu restriction for guilty downed pawns.
                if (target.Downed && target.guilt.IsGuilty)
                {
                    downedGuiltySkipped++;
                    continue;
                }

                bool foundArrestor = false;
                bool foundPrisonerBed = false;
                bool assigned = false;

                foreach (Pawn arrestor in arrestors.OrderBy(pawn => assignedJobs[pawn]))
                {
                    if (!target.CanBeArrestedBy(arrestor) ||
                        !arrestor.CanReach(target, PathEndMode.OnCell, Danger.Deadly, false, false, TraverseMode.ByPawn) ||
                        !arrestor.CanReserve(target, 1, -1, null, false))
                    {
                        continue;
                    }

                    foundArrestor = true;

                    Thing prisonerBed;
                    if (!CaptureUtility.TryGetBed(arrestor, target, out prisonerBed))
                    {
                        continue;
                    }

                    foundPrisonerBed = true;
                    Job job = JobMaker.MakeJob(JobDefOf.Arrest, target, prisonerBed);
                    job.count = 1;

                    // Queue after the arrestor's current work; do not interrupt it.
                    if (arrestor.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), true))
                    {
                        assignedJobs[arrestor]++;
                        queued++;
                        assigned = true;
                        break;
                    }

                }

                if (assigned)
                {
                    continue;
                }

                if (!foundArrestor)
                {
                    noAvailableArrestor++;
                }
                else if (!foundPrisonerBed)
                {
                    noPrisonerBed++;
                }
                else
                {
                    queueRejected++;
                }
            }

            Report(
                "Lilly_BPH_ArrestReport",
                new object[] { hostileTargets.Count, queued, alreadyArresting, downedGuiltySkipped, noAvailableArrestor, noPrisonerBed, queueRejected },
                queued);
        }

        /// <summary>
        /// 구조/구속 작업을 수행할 수 있는 플레이어 소유 자유 정착민을 반환한다.
        /// </summary>
        private static List<Pawn> GetBulkActionWorkers(Map map)
        {
            return map.mapPawns.FreeColonistsSpawned
                .Where(pawn => pawn != null &&
                               pawn.Spawned &&
                               !pawn.Dead &&
                               !pawn.Downed &&
                               pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
                .ToList();
        }

        private static bool HasActiveJobTargetingPawn(Map map, JobDef jobDef, Pawn target)
        {
            foreach (Pawn pawn in GetSpawnedPawns(map))
            {
                if (pawn.CurJobDef == jobDef &&
                    pawn.CurJob != null &&
                    pawn.CurJob.AnyTargetIs(target))
                {
                    return true;
                }
            }

            return false;
        }

        private static void DesignateHunt(Map map)
        {
            int eligible = 0;
            int added = 0;
            int already = 0;

            foreach (Pawn pawn in GetSpawnedPawns(map))
            {
                if (!pawn.AnimalOrWildMan() ||
                    pawn.IsPrisonerInPrisonCell() ||
                    (pawn.Faction != null && pawn.Faction.def.humanlikeFaction))
                {
                    continue;
                }

                eligible++;
                if (map.designationManager.DesignationOn(pawn, DesignationDefOf.Hunt) != null)
                {
                    already++;
                    continue;
                }

                map.designationManager.RemoveAllDesignationsOn(pawn, false);
                map.designationManager.AddDesignation(
                    new Designation(pawn, DesignationDefOf.Hunt, null));
                added++;
            }

            Report("Lilly_BPH_HuntReport", new object[] { eligible, added, already }, added);
        }

        /// <summary>
        /// 바닐라 Designator_Slaughter와 같은 플레이어 소유 동물 조건으로 Slaughter 지시를 추가한다.
        /// </summary>
        private static void DesignateSlaughter(Map map)
        {
            int eligible = 0;
            int added = 0;
            int already = 0;

            foreach (Pawn pawn in GetSpawnedPawns(map))
            {
                if (!pawn.IsAnimal ||
                    pawn.Faction != Faction.OfPlayer ||
                    pawn.InAggroMentalState)
                {
                    continue;
                }

                eligible++;
                if (map.designationManager.DesignationOn(pawn, DesignationDefOf.Slaughter) != null)
                {
                    already++;
                    continue;
                }

                map.designationManager.AddDesignation(
                    new Designation(pawn, DesignationDefOf.Slaughter, null));
                map.designationManager.TryRemoveDesignationOn(pawn, DesignationDefOf.ReleaseAnimalToWild);
                added++;
            }

            Report("Lilly_BPH_SlaughterReport", new object[] { eligible, added, already }, added);
        }

        /// <summary>
        /// 바닐라 Designator_Tame과 동일한 TameUtility 조건으로 Tame 지시를 추가한다.
        /// </summary>
        private static void DesignateTame(Map map)
        {
            int eligible = 0;
            int added = 0;
            int already = 0;

            foreach (Pawn pawn in GetSpawnedPawns(map))
            {
                if (!TameUtility.CanTame(pawn))
                {
                    continue;
                }

                eligible++;
                if (map.designationManager.DesignationOn(pawn, DesignationDefOf.Tame) != null)
                {
                    already++;
                    continue;
                }

                map.designationManager.RemoveAllDesignationsOn(pawn, false);
                map.designationManager.AddDesignation(
                    new Designation(pawn, DesignationDefOf.Tame, null));
                added++;
            }

            Report("Lilly_BPH_TameReport", new object[] { eligible, added, already }, added);
        }

        /// <summary>
        /// 바닐라 Designator_Haul과 같은 designateHaulable/유효 저장고 조건으로 Haul 지시를 추가한다.
        /// </summary>
        private static void DesignateHaul(Map map)
        {
            int haulable = 0;
            int inStorage = 0;
            int already = 0;
            int added = 0;

            foreach (Thing thing in map.listerThings.AllThings.ToList())
            {
                if (thing == null || thing.Destroyed || !thing.Spawned || !thing.def.designateHaulable)
                {
                    continue;
                }

                haulable++;
                if (thing.IsInValidStorage())
                {
                    inStorage++;
                    continue;
                }

                if (map.designationManager.DesignationOn(thing, DesignationDefOf.Haul) != null)
                {
                    already++;
                    continue;
                }

                map.designationManager.AddDesignation(
                    new Designation(thing, DesignationDefOf.Haul, null));
                added++;
            }

            Report("Lilly_BPH_HaulReport", new object[] { haulable, added, already, inStorage }, added);
        }

        /// <summary>
        /// 현재 맵의 자유 정착민에게 동물 취급 작업을 기본 우선순위로 허용한다.
        /// </summary>
        private static void EnableHandlingForColonists(Map map)
        {
            int colonists = 0;
            int enabled = 0;
            int already = 0;
            int disabledByPawn = 0;

            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned.ToList())
            {
                if (pawn.workSettings == null)
                {
                    continue;
                }

                colonists++;
                if (pawn.WorkTypeIsDisabled(WorkTypeDefOf.Handling))
                {
                    disabledByPawn++;
                    continue;
                }

                if (pawn.workSettings.GetPriority(WorkTypeDefOf.Handling) > 0)
                {
                    already++;
                    continue;
                }

                pawn.workSettings.SetPriority(WorkTypeDefOf.Handling, Pawn_WorkSettings.DefaultPriority);
                enabled++;
            }

            Report(
                "Lilly_BPH_HandlingReport",
                new object[] { colonists, enabled, already, disabledByPawn },
                enabled);
        }

        /// <summary>
        /// 바닐라 Designator_Claim과 같이 플레이어가 Claimable한 객체를 즉시 플레이어 소유로 만든다.
        /// </summary>
        private static void ClaimClaimableThings(Map map)
        {
            int checkedThings = 0;
            int alreadyPlayerOwned = 0;
            int added = 0;

            foreach (Thing thing in map.listerThings.AllThings.ToList())
            {
                if (thing == null || thing.Destroyed || !thing.Spawned)
                {
                    continue;
                }

                if (thing.Faction == Faction.OfPlayer)
                {
                    alreadyPlayerOwned++;
                    continue;
                }

                checkedThings++;
                if (!thing.ClaimableBy(Faction.OfPlayer).Accepted)
                {
                    continue;
                }

                thing.SetFaction(Faction.OfPlayer, null);
                foreach (IntVec3 cell in thing.OccupiedRect())
                {
                    FleckMaker.ThrowMetaPuffs(new TargetInfo(cell, map, false));
                }

                added++;
            }

            Report("Lilly_BPH_ClaimReport", new object[] { checkedThings, added, alreadyPlayerOwned }, added);
        }

        /// <summary>
        /// 재배 작물은 보존하고, 야생 비수목 식물에 CutPlant 지시를 추가한다.
        /// </summary>
        private static void DesignateWeedsForCutting(Map map)
        {
            int wildPlants = 0;
            int added = 0;
            int already = 0;
            int protectedCount = 0;

            foreach (Plant plant in GetSpawnedPlants(map))
            {
                if (plant.def.plant == null ||
                    plant.def.plant.IsTree ||
                    plant.sown ||
                    (plant.HarvestableNow && plant.def.plant.harvestTag == "Standard"))
                {
                    continue;
                }

                wildPlants++;
                if (IsPreventCutting(plant))
                {
                    protectedCount++;
                    continue;
                }

                if (map.designationManager.DesignationOn(plant, DesignationDefOf.CutPlant) != null)
                {
                    already++;
                    continue;
                }

                map.designationManager.AddDesignation(
                    new Designation(plant, DesignationDefOf.CutPlant, null));
                added++;
            }

            Report("Lilly_BPH_WeedReport", new object[] { wildPlants, added, already, protectedCount }, added);
        }

        /// <summary>
        /// 바닐라 Designator_Deconstruct의 대상 조건을 따라 현재 맵의 건물에 해체 지시만 추가한다.
        /// 프레임이나 작업량 0인 대상은 바닐라 지정자가 즉시 파괴하므로 일괄 명령에서는 건너뛴다.
        /// </summary>
        private static void DeconstructBuildings(Map map)
        {
            int buildingCount = 0;
            int playerOwnedSkipped = 0;
            int added = 0;
            int already = 0;
            int uninstallConflict = 0;
            int notDeconstructible = 0;
            int skippedImmediateDestroy = 0;

            foreach (Thing thing in map.listerThings.AllThings.ToList())
            {
                if (thing == null ||
                    thing.Destroyed ||
                    !thing.Spawned ||
                    thing.Map != map ||
                    thing.def == null)
                {
                    continue;
                }

                // Vanilla Designator_Deconstruct also accepts minified buildings by checking their inner Thing.
                Building building = thing.GetInnerIfMinified() as Building;
                if (building == null ||
                    building.def == null ||
                    building.def.category != ThingCategory.Building)
                {
                    continue;
                }

                buildingCount++;

                // Never bulk-deconstruct buildings owned by the player faction.
                if (building.Faction == Faction.OfPlayer)
                {
                    playerOwnedSkipped++;
                    continue;
                }

                // Keep the vanilla faction/permission rules for all remaining owners.
                if (!building.DeconstructibleBy(Faction.OfPlayer).Accepted)
                {
                    notDeconstructible++;
                    continue;
                }

                // Vanilla Designator_Deconstruct destroys these immediately instead of queuing work.
                // The bulk command intentionally never destroys objects directly.
                if (thing.def.IsFrame ||
                    building.GetStatValue(StatDefOf.WorkToBuild, true, -1) == 0f)
                {
                    skippedImmediateDestroy++;
                    continue;
                }

                if (map.designationManager.DesignationOn(thing, DesignationDefOf.Deconstruct) != null)
                {
                    already++;
                    continue;
                }

                if (map.designationManager.DesignationOn(thing, DesignationDefOf.Uninstall) != null)
                {
                    uninstallConflict++;
                    continue;
                }

                map.designationManager.AddDesignation(
                    new Designation(thing, DesignationDefOf.Deconstruct, null));
                added++;
            }

            Report(
                "Lilly_BPH_DeconstructReport",
                new object[] { buildingCount, playerOwnedSkipped, added, already, uninstallConflict, notDeconstructible, skippedImmediateDestroy },
                added);
        }

        /// <summary>
        /// 현재 맵의 Crater와 PitBurrow에 바닐라 FillIn 지시를 추가한다.
        /// 실제 메우기와 제거는 바닐라 WorkGiver_FillIn/JobDriver_FillIn이 수행한다.
        /// </summary>
        private static void FillAllCraters(Map map)
        {
            int craterCount = 0;
            int alreadyDesignated = 0;
            int added = 0;

            foreach (Crater crater in map.listerThings.AllThings.OfType<Crater>().ToList())
            {
                if (crater == null ||
                    crater.Destroyed ||
                    !crater.Spawned ||
                    crater.Map != map)
                {
                    continue;
                }

                craterCount++;

                // Match vanilla Designator_FillIn.CanDesignateThing.
                if (map.designationManager.DesignationOn(crater, DesignationDefOf.FillIn) != null)
                {
                    alreadyDesignated++;
                    continue;
                }

                map.designationManager.AddDesignation(
                    new Designation(crater, DesignationDefOf.FillIn, null));
                added++;
            }

            Report(
                "Lilly_BPH_FillInReport",
                new object[] { craterCount, added, alreadyDesignated },
                added);
        }

        /// <summary>
        /// 바닐라 취소 지정자와 동일하게 취소 가능한 지시 및 플레이어 소유 Blueprint/Frame만 취소한다.
        /// Zone 및 일반 건물/물체는 삭제하지 않는다.
        /// </summary>
        private static void CancelAllCancelableOrders(Map map)
        {
            List<Designation> designations = map.designationManager.AllDesignations.ToList();
            int cancelable = 0;
            foreach (Designation designation in designations)
            {
                if (designation == null || !designation.def.designateCancelable)
                {
                    continue;
                }

                map.designationManager.RemoveDesignation(designation);
                cancelable++;
            }

            int blueprintsAndFrames = 0;
            foreach (Thing thing in map.listerThings.AllThings.ToList())
            {
                if ((thing is Blueprint || thing is Frame) &&
                    thing.Faction == Faction.OfPlayer)
                {
                    thing.Destroy(DestroyMode.Cancel);
                    blueprintsAndFrames++;
                }
            }

            Report(
                "Lilly_BPH_CancelReport",
                new object[] { cancelable, blueprintsAndFrames },
                cancelable + blueprintsAndFrames);
        }

        /// <summary>
        /// Odyssey 낚시 해금 이후 현재 맵의 모든 적합한 담수/해수 셀로 낚시 구역을 만든다.
        /// </summary>
        private static void CreateFishingZones(Map map)
        {
            if (!ModLister.CheckOdyssey("Fishing"))
            {
                return;
            }

            int fishableCells = 0;
            int createdZones = 0;
            int alreadyZoned = 0;
            foreach (WaterBodyType waterType in new[] { WaterBodyType.Freshwater, WaterBodyType.Saltwater })
            {
                HashSet<IntVec3> cells = new HashSet<IntVec3>();
                foreach (IntVec3 cell in AllMapCells(map))
                {
                    if (cell.GetWaterBodyType(map) != waterType)
                    {
                        continue;
                    }

                    TerrainDef terrain = cell.GetTerrain(map);
                    if (terrain == null ||
                        !terrain.IsWater ||
                        terrain.passability == Traversability.Impassable ||
                        !map.waterBodyTracker.AnyFishPopulationAt(cell))
                    {
                        continue;
                    }

                    if (map.zoneManager.ZoneAt(cell) != null)
                    {
                        alreadyZoned++;
                        continue;
                    }

                    if (!Designator_ZoneAdd.IsZoneableCell(cell, map).Accepted)
                    {
                        continue;
                    }

                    cells.Add(cell);
                }

                fishableCells += cells.Count;
                createdZones += RegisterConnectedZones(
                    map,
                    cells,
                    () => new Zone_Fishing(map.zoneManager));
            }

            Report(
                "Lilly_BPH_FishingZoneReport",
                new object[] { fishableCells, createdZones, alreadyZoned },
                createdZones);
        }

        /// <summary>
        /// 현재 맵 전체를 바닐라 비옥도 최소값으로 검사하고, 비옥한 토양(>1.0)과 일반 토양(<=1.0)을 분리해 재배 구역을 만든다.
        /// </summary>
        private static void CreateGrowingZones(Map map, bool fertileOnly)
        {
            float minimumFertility = ModsConfig.BiotechActive
                ? 0.5f
                : ThingDefOf.Plant_Potato.plant.fertilityMin;

            if (ModsConfig.IdeologyActive &&
                BuildCopyCommandUtility.FindAllowedDesignator(TerrainDefOf.FungalGravel, true) != null)
            {
                minimumFertility = Mathf.Min(
                    minimumFertility,
                    ThingDefOf.Plant_Nutrifungus.plant.fertilityMin);
            }

            HashSet<IntVec3> cells = new HashSet<IntVec3>();
            int alreadyZoned = 0;
            int protectedPlantCells = 0;
            foreach (IntVec3 cell in AllMapCells(map))
            {
                if (HasPreventCuttingPlantAt(map, cell))
                {
                    protectedPlantCells++;
                    continue;
                }

                float fertility = cell.GetFertility(map);
                if (fertility < minimumFertility ||
                    (fertileOnly ? fertility <= 1f : fertility > 1f))
                {
                    continue;
                }

                if (map.zoneManager.ZoneAt(cell) != null)
                {
                    alreadyZoned++;
                    continue;
                }

                if (!Designator_ZoneAdd.IsZoneableCell(cell, map).Accepted)
                {
                    continue;
                }

                cells.Add(cell);
            }

            int createdZones = RegisterConnectedZones(
                map,
                cells,
                () => new Zone_Growing(map.zoneManager));

            Report(
                fertileOnly ? "Lilly_BPH_FertileGrowingZoneReport" : "Lilly_BPH_NormalGrowingZoneReport",
                new object[] { cells.Count, createdZones, alreadyZoned, minimumFertility, protectedPlantCells },
                createdZones);
        }

        private static int RegisterConnectedZones(Map map, HashSet<IntVec3> cells, Func<Zone> zoneFactory)
        {
            int created = 0;
            HashSet<IntVec3> remaining = new HashSet<IntVec3>(cells);

            while (remaining.Count > 0)
            {
                IntVec3 start = remaining.First();
                Queue<IntVec3> queue = new Queue<IntVec3>();
                List<IntVec3> component = new List<IntVec3>();

                remaining.Remove(start);
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    IntVec3 current = queue.Dequeue();
                    component.Add(current);

                    for (int i = 0; i < GenAdj.CardinalDirections.Length; i++)
                    {
                        IntVec3 neighbor = current + GenAdj.CardinalDirections[i];
                        if (remaining.Remove(neighbor))
                        {
                            queue.Enqueue(neighbor);
                        }
                    }
                }

                if (component.Count == 0)
                {
                    continue;
                }

                Zone zone = zoneFactory();
                map.zoneManager.RegisterZone(zone);
                foreach (IntVec3 cell in component)
                {
                    zone.AddCell(cell);
                }

                if (zone.CellCount > 0)
                {
                    zone.CheckContiguous();
                    created++;
                }
                else
                {
                    zone.Deregister();
                }
            }

            return created;
        }

        private static IEnumerable<IntVec3> AllMapCells(Map map)
        {
            for (int z = 0; z < map.Size.z; z++)
            {
                for (int x = 0; x < map.Size.x; x++)
                {
                    yield return new IntVec3(x, 0, z);
                }
            }
        }

        private static List<Plant> GetSpawnedPlants(Map map)
        {
            return map.listerThings.AllThings
                .OfType<Plant>()
                .Where(p => p.Spawned && !p.Destroyed && p.Map == map)
                .ToList();
        }

        private static List<Pawn> GetSpawnedPawns(Map map)
        {
            return map.listerThings.AllThings
                .OfType<Pawn>()
                .Where(p => p.Spawned && !p.Destroyed && p.Map == map)
                .ToList();
        }

        private static bool IsPreventCutting(Plant plant)
        {
            CompPlantPreventCutting preventCutting = plant.TryGetComp<CompPlantPreventCutting>();
            return preventCutting != null && preventCutting.PreventCutting;
        }

        /// <summary>
        /// 보호 식물이 차지한 셀은 재배 구역에 포함하지 않는다.
        /// 여러 셀을 차지하는 식물도 해당 셀마다 검사한다.
        /// </summary>
        private static bool HasPreventCuttingPlantAt(Map map, IntVec3 cell)
        {
            List<Thing> things = map.thingGrid.ThingsListAt(cell);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Plant plant && IsPreventCutting(plant))
                {
                    return true;
                }
            }

            return false;
        }

        private static void Report(string key, object[] args, int successes)
        {
            SoundDefOf.Tick_High.PlayOneShotOnCamera(null);
            NamedArgument[] namedArgs = args
                .Select((arg, index) => new NamedArgument(arg, index.ToString()))
                .ToArray();

            Messages.Message(
                key.Translate(namedArgs),
                successes > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput,
                false);
        }
    }
}
