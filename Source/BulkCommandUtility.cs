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
        /// 현재 맵에서 무소유 또는 적대 세력 소유의 포장 가능 객체를 찾아
        /// 현재 맵의 MapPortal 포장 대기 목록에만 추가한다.
        /// 바닐라 선택 창, 후보 수집, Pawn 선택, 포장 작업 시작은 호출하지 않는다.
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
            if (portal == null)
            {
                Messages.Message(
                    "Lilly_BPH_NoPortal".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            // 이미 포장 대기 목록에 있는 객체는 다시 추가하지 않는다.
            // AddToTheToLoadList는 전달된 수량을 기존 수량에 더하므로 중복 추가를 막아야 한다.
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

            List<Thing> targets = map.listerThings.AllThings
                .ToList()
                .Where(thing => IsPackTarget(thing, map) && !alreadyQueued.Contains(thing))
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

            // 먼저 포장 가능한 객체들을 Transferable 단위로 묶는다.
            // Portal.AddToTheToLoadList는 기존 대기 목록을 유지하면서 항목을 합친다.
            List<TransferableOneWay> pending = new List<TransferableOneWay>();
            foreach (Thing thing in targets)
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

            foreach (TransferableOneWay transferable in pending)
            {
                transferable.AdjustTo(transferable.GetMaximumToTransfer());
                portal.AddToTheToLoadList(transferable, transferable.CountToTransfer);
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera(null);
            Messages.Message(
                "Lilly_BPH_PackQueued".Translate(targets.Count),
                portal,
                MessageTypeDefOf.PositiveEvent,
                false);
        }

        /// <summary>
        /// 포장 대상 필터. 무소유/적대 세력 물체만 허용하고 Pawn 및 맵 이동용 포털은 제외한다.
        /// </summary>
        private static bool IsPackTarget(Thing thing, Map map)
        {
            if (thing == null ||
                thing.Destroyed ||
                !thing.Spawned ||
                thing.Map != map ||
                thing.def == null ||
                thing is Pawn ||
                thing is MapPortal ||
                thing is PocketMapExit ||
                !thing.def.EverHaulable)
            {
                return false;
            }

            Faction owner = thing.Faction;
            return owner == null || owner.HostileTo(Faction.OfPlayer);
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
