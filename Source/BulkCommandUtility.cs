using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.Sound;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// 현재 보고 있는 맵에 대한 일괄 포장/해킹 명령을 처리한다.
    /// </summary>
    internal static class BulkCommandUtility
    {
        /// <summary>
        /// Minifiable 건물에 바닐라 Uninstall 지시만 추가한다.
        /// 실제 포장 작업은 바닐라 WorkGiver_Uninstall이 림에게 배정한다.
        /// </summary>
        public static void QueuePackableUnownedAndHostile(Map map)
        {
            if (map == null)
            {
                Messages.Message(
                    "Lilly_BPH_NoCurrentMap".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            List<Thing> allThings = map.listerThings.AllThings.ToList();
            List<Building> eligibleTargets = new List<Building>();

            int minifiableBuildingCount = 0;
            int playerOwnedCount = 0;
            int hostileOwnedCount = 0;
            int neutralOwnedCount = 0;
            int unownedCount = 0;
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

                // MinifyEverything처럼 ThingDef.Minifiable을 기준으로 판단한다.
                // Minifiable은 ThingDef.minifiedDef가 설정된 경우 true가 된다.
                minifiableBuildingCount++;

                Faction owner = building.Faction;
                bool eligibleOwner = false;

                if (owner == null)
                {
                    unownedCount++;
                    eligibleOwner = true;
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
                    // 중립 및 우호 세력의 건물은 통계에만 포함하고 지시하지 않는다.
                    neutralOwnedCount++;
                }

                if (!eligibleOwner)
                {
                    continue;
                }

                // 바닐라 Designator_Uninstall은 작업량이 0이거나 Frame이면
                // 림에게 맡기지 않고 즉시 Uninstall()을 실행한다.
                // 이 명령은 림에게 작업을 맡기는 것이 목적이므로 해당 건물은 제외한다.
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

                // 철거 지시와 설치 해제 지시가 겹치지 않도록 한다.
                if (map.designationManager.DesignationOn(building, DesignationDefOf.Deconstruct) != null)
                {
                    deconstructConflictCount++;
                    continue;
                }

                // 바닐라 Designator_Uninstall.DesignateThing과 동일하게
                // 비플레이어 소유 건물은 플레이어 소유로 바꾼 뒤 Uninstall 지시를 추가한다.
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
                deconstructConflictCount);

            MessageTypeDef messageType = newlyDesignatedCount > 0
                ? MessageTypeDefOf.PositiveEvent
                : MessageTypeDefOf.RejectInput;

            Messages.Message(report, messageType, false);
        }

        /// <summary>
        /// 현재 맵의 해킹 가능한 객체를 즉시 해킹한다.
        /// </summary>
        public static void HackAllOnCurrentMap(Map map)
        {
            if (map == null)
            {
                Messages.Message(
                    "Lilly_BPH_NoCurrentMap".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            int hackedCount = 0;
            foreach (Thing thing in map.listerThings.AllThings.ToList())
            {
                if (thing == null ||
                    thing.Destroyed ||
                    !thing.Spawned)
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
    }
}
