using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.Sound;

namespace Lilly.BulkPackHack
{
    /// <summary>
    /// 현재 맵에서 Architect 일괄 포장/해킹 명령을 실행한다.
    /// AncientHatch, AncientHatchExit, Dialog_EnterPortal의 비공개 메서드에는 의존하지 않는다.
    /// </summary>
    internal static class BulkCommandUtility
    {
        /// <summary>
        /// 현재 맵의 무소유 또는 플레이어 적대 세력 소유 haulable 객체를 포털의 적재 목록에 직접 추가한다.
        /// </summary>
        public static void PackUnownedOrHostile(Map map)
        {
            if (map == null)
            {
                Messages.Message(
                    "Lilly_BPH_NoCurrentMap".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            MapPortal portal = FindPortal(map);
            if (portal == null)
            {
                Messages.Message(
                    "Lilly_BPH_NoPortal".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            // 저장 구역/홈 영역/예약/고대 저장고 Def 검사 없이 현재 맵의 모든 Thing을 직접 검사한다.
            List<Thing> targets = map.listerThings.AllThings
                .Where(thing => IsPackTarget(thing, map))
                .ToList();

            if (targets.Count == 0)
            {
                Messages.Message(
                    "Lilly_BPH_NoPackTargets".Translate(),
                    portal,
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            // 바닐라 Dialog_EnterPortal의 후보 수집을 사용하지 않는다.
            // Transferable 그룹을 직접 만들고 MapPortal 공개 API로 대기 목록에 넣는다.
            List<TransferableOneWay> transferables = new List<TransferableOneWay>();
            foreach (Thing thing in targets)
            {
                TransferableOneWay transferable = TransferableUtility.TransferableMatching<TransferableOneWay>(
                    thing,
                    transferables,
                    TransferAsOneMode.PodsOrCaravanPacking);

                if (transferable == null)
                {
                    transferable = new TransferableOneWay();
                    transferables.Add(transferable);
                }

                if (!transferable.things.Contains(thing))
                {
                    transferable.things.Add(thing);
                }
            }

            int queuedThingCount = 0;
            foreach (TransferableOneWay transferable in transferables)
            {
                if (transferable == null || !transferable.HasAnyThing)
                {
                    continue;
                }

                transferable.AdjustTo(transferable.GetMaximumToTransfer());
                int count = transferable.CountToTransfer;
                if (count <= 0)
                {
                    continue;
                }

                portal.AddToTheToLoadList(transferable, count);
                queuedThingCount += transferable.things.Count;
            }

            if (portal.leftToLoad != null)
            {
                // 기존 적재 목록의 Pawn을 그대로 보존한다. 잘못된 저장 데이터가 있어도 인덱스 오류가 나지 않게 직접 수집한다.
                List<Pawn> selectedPawns = new List<Pawn>();
                foreach (TransferableOneWay queued in portal.leftToLoad)
                {
                    if (queued == null || queued.things == null || queued.CountToTransfer <= 0)
                    {
                        continue;
                    }

                    int selectedCount = Math.Min(queued.CountToTransfer, queued.things.Count);
                    for (int i = 0; i < selectedCount; i++)
                    {
                        Pawn pawn = queued.things[i] as Pawn;
                        if (pawn != null && !selectedPawns.Contains(pawn))
                        {
                            selectedPawns.Add(pawn);
                        }
                    }
                }

                EnterPortalUtility.MakeLordsAsAppropriate(selectedPawns, portal);
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera(null);
            Messages.Message(
                "Lilly_BPH_PackStarted".Translate(queuedThingCount),
                portal,
                MessageTypeDefOf.PositiveEvent,
                false);
        }

        /// <summary>
        /// 현재 맵의 아직 해킹되지 않았고 잠금 상태가 아닌 비원격 해킹 대상을 즉시 해킹한다.
        /// </summary>
        public static void HackAll(Map map)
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
            int failedCount = 0;
            List<Thing> things = map.listerThings.AllThings.ToList();

            foreach (Thing thing in things)
            {
                if (thing == null || thing.Destroyed || !thing.Spawned || thing.Map != map || thing is MapPortal)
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

                try
                {
                    hackable.HackNow();
                    hackedCount++;
                }
                catch (Exception exception)
                {
                    failedCount++;
                    Log.Error("[Lilly Bulk Pack & Hack] Failed to hack " + thing + ": " + exception);
                }
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera(null);
            if (hackedCount > 0)
            {
                Messages.Message(
                    failedCount > 0
                        ? "Lilly_BPH_HackCompletedWithErrors".Translate(hackedCount, failedCount)
                        : "Lilly_BPH_HackCompleted".Translate(hackedCount),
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

        private static MapPortal FindPortal(Map map)
        {
            return map.listerThings.AllThings
                .OfType<MapPortal>()
                .Where(portal => portal != null && !portal.Destroyed && portal.Spawned && portal.Map == map)
                .OrderByDescending(portal => portal.LoadInProgress)
                .ThenByDescending(portal => portal.Faction == null || portal.Faction == Faction.OfPlayer)
                .ThenByDescending(portal => portal is PocketMapExit)
                .FirstOrDefault();
        }

        private static bool IsPackTarget(Thing thing, Map map)
        {
            if (thing == null ||
                thing.Destroyed ||
                !thing.Spawned ||
                thing.Map != map ||
                thing is Pawn ||
                thing is MapPortal ||
                thing.def == null ||
                !thing.def.EverHaulable)
            {
                return false;
            }

            // 소유권이 없거나 플레이어에게 적대적인 세력이 소유한 객체만 포장한다.
            return thing.Faction == null || thing.Faction.HostileTo(Faction.OfPlayer);
        }
    }
}
