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
        /// 바닐라의 HaulableEver 그룹을 기준으로 포장 가능한 물체를 찾는다.
        /// 소유자 없음/적대 세력 소유 대상만 기존 포털의 포장 대기 목록에 추가한다.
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

            MapPortal portal = FindPortal(map);
            List<Thing> allThings = map.listerThings.AllThings.ToList();

            int playerOwnedCount = 0;
            int hostileOwnedCount = 0;
            int neutralOwnedCount = 0;
            int unownedCount = 0;
            int excludedPawnCount = 0;
            int excludedPortalCount = 0;

            List<Thing> eligibleTargets = new List<Thing>();

            // ThingRequestGroup.HaulableEver는 바닐라 운반 지시에서 사용하는 실제 그룹이다.
            ThingRequest haulableRequest = ThingRequest.ForGroup(ThingRequestGroup.HaulableEver);

            foreach (Thing thing in allThings)
            {
                if (thing == null || thing.Destroyed || !thing.Spawned || thing.Map != map)
                {
                    continue;
                }

                if (thing is Pawn)
                {
                    excludedPawnCount++;
                    continue;
                }

                // 고대 저장고 사다리를 포함한 모든 맵 이동용 포털/출구는
                // EverHaulable로 표시되어 있더라도 절대 포장하지 않는다.
                if (thing is MapPortal || thing is PocketMapExit)
                {
                    excludedPortalCount++;
                    continue;
                }

                if (thing.def == null || !haulableRequest.Accepts(thing))
                {
                    continue;
                }

                Faction owner = thing.Faction;
                if (owner == null)
                {
                    unownedCount++;
                    eligibleTargets.Add(thing);
                }
                else if (owner == Faction.OfPlayer)
                {
                    playerOwnedCount++;
                }
                else if (owner.HostileTo(Faction.OfPlayer))
                {
                    hostileOwnedCount++;
                    eligibleTargets.Add(thing);
                }
                else
                {
                    // 중립 및 우호 세력 소유 물체는 통계에만 포함하고 포장하지 않는다.
                    neutralOwnedCount++;
                }
            }

            int alreadyQueuedCount = 0;
            int newlyQueuedCount = 0;

            if (portal != null)
            {
                // 기존 포털 대기 목록을 보존하고, 같은 Thing 참조는 중복 등록하지 않는다.
                HashSet<Thing> alreadyQueued = new HashSet<Thing>();
                if (portal.leftToLoad != null)
                {
                    foreach (TransferableOneWay queued in portal.leftToLoad)
                    {
                        if (queued?.things == null)
                        {
                            continue;
                        }

                        foreach (Thing queuedThing in queued.things)
                        {
                            if (queuedThing != null)
                            {
                                alreadyQueued.Add(queuedThing);
                            }
                        }
                    }
                }

                List<Thing> newTargets = new List<Thing>();
                foreach (Thing target in eligibleTargets)
                {
                    if (alreadyQueued.Contains(target))
                    {
                        alreadyQueuedCount++;
                    }
                    else
                    {
                        newTargets.Add(target);
                    }
                }

                if (newTargets.Count > 0)
                {
                    // 중요: MapPortal.AddToTheToLoadList는 같은 종류의 기존 Transferable에
                    // 먼저 합친 뒤 수량 상한을 검사한다. 이미 가득 찬 묶음이면 새 물체가
                    // 선택 수량에 들어가지 않는 문제가 생길 수 있다.
                    // 새 대상끼리만 Transferable을 구성하고 leftToLoad에 별도 묶음으로 추가한다.
                    List<TransferableOneWay> pending = new List<TransferableOneWay>();
                    foreach (Thing thing in newTargets)
                    {
                        TransferableOneWay transferable =
                            TransferableUtility.TransferableMatching<TransferableOneWay>(
                                thing,
                                pending,
                                TransferAsOneMode.PodsOrCaravanPacking);

                        if (transferable == null)
                        {
                            transferable = new TransferableOneWay();
                            pending.Add(transferable);
                        }

                        if (!transferable.things.Contains(thing))
                        {
                            transferable.things.Add(thing);
                        }
                    }

                    if (portal.leftToLoad == null)
                    {
                        portal.leftToLoad = new List<TransferableOneWay>();
                    }

                    foreach (TransferableOneWay transferable in pending)
                    {
                        if (transferable == null || !transferable.HasAnyThing)
                        {
                            continue;
                        }

                        transferable.AdjustTo(transferable.GetMaximumToTransfer());
                        portal.leftToLoad.Add(transferable);
                        newlyQueuedCount += transferable.things.Count;
                    }
                }
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera(null);

            string portalLabel = portal != null
                ? portal.LabelCap
                : "Lilly_BPH_NoPortalShort".Translate();

            string report = "Lilly_BPH_PackReport".Translate(
                allThings.Count,
                playerOwnedCount + hostileOwnedCount + neutralOwnedCount + unownedCount,
                playerOwnedCount,
                hostileOwnedCount,
                neutralOwnedCount,
                unownedCount,
                eligibleTargets.Count,
                newlyQueuedCount,
                alreadyQueuedCount,
                excludedPawnCount,
                excludedPortalCount,
                portalLabel);

            MessageTypeDef messageType =
                portal == null || newlyQueuedCount == 0
                    ? MessageTypeDefOf.RejectInput
                    : MessageTypeDefOf.PositiveEvent;

            Messages.Message(report, portal, messageType, false);
        }

        /// <summary>
        /// 기존 포장 대기 목록이 있는 포털을 우선 선택하고, 그다음 포켓 맵 출구를 선택한다.
        /// 고대 저장고의 특정 Def 이름은 검사하지 않는다.
        /// </summary>
        private static MapPortal FindPortal(Map map)
        {
            return map.listerThings.AllThings
                .OfType<MapPortal>()
                .Where(portal => portal.Spawned && portal.Map == map)
                .OrderByDescending(portal => portal.LoadInProgress)
                .ThenBy(portal => portal is PocketMapExit ? 0 : 1)
                .FirstOrDefault();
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
                    !thing.Spawned ||
                    thing is MapPortal ||
                    thing is PocketMapExit)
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
