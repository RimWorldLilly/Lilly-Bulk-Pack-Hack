# AI 작업 가이드

## 프로젝트
- 모드 이름: Lilly Bulk Pack & Hack
- PackageId: `lilly.bulkpackhack`
- Harmony ID: `lilly.bulkpackhack`
- 대상: RimWorld 1.7

## 기능
- `DesignationCategoryDef.ResolveDesignators` Postfix에서 `defName == "Orders"`인 카테고리의 `AllResolvedDesignators`에 `Designator_BulkPack`과 `Designator_BulkHack` 인스턴스를 직접 추가한다. 바닐라가 목록을 Clear/재생성한 직후이므로 실제 Architect 표시 목록에 반영된다.
- 두 Designator의 표시 순서는 `Order = -100f`, `-99f`로 바닐라 기본 명령 앞쪽에 둔다. 두 Designator는 영역 지정 도구가 아닌 즉시 실행 명령이다. `CanDesignateCell`은 false를 반환하고 `ProcessInput`에서 현재 `Find.CurrentMap`을 처리한다.
- 일괄 포장은 현재 맵의 `map.listerThings.AllThings`를 순회하고 `ThingRequest.ForGroup(ThingRequestGroup.HaulableEver).Accepts(thing)`로 바닐라 운반 지시 가능 여부를 판정한다. 소유 세력이 없거나 플레이어에게 적대적인 객체만 대상이다.
- Pawn, `MapPortal`, `PocketMapExit`를 항상 제외한다. 고대 저장고 사다리도 `PocketMapExit`/`MapPortal`이므로 제외된다.
- 신규 대상끼리 `TransferableOneWay`로 묶고 `portal.leftToLoad`에 직접 별도 그룹으로 추가한다. `MapPortal.AddToTheToLoadList`는 같은 종류의 기존 Transferable에 먼저 합친 후 수량 상한을 검사하므로, 가득 찬 그룹에 새 대상을 추가하면 선택 수량 증가가 거부될 수 있다. 기존 그룹과 분리하여 등록한다. 기존 대기 목록은 지우지 않으며 이미 들어 있는 Thing은 다시 추가하지 않는다.
- 포장 시 `Dialog_EnterPortal`, `CalculateAndRecacheTransferables`, `TryAccept`, `EnterPortalUtility.MakeLordsAsAppropriate`를 호출하지 않는다. 바닐라 포장 창이나 Pawn 선택을 만들지 않는다. 대상 목록 추가만 수행한다.
- 현재 맵에 여러 MapPortal이 있으면 `LoadInProgress`인 포털을 먼저, 그다음 `PocketMapExit`를 우선한다. 고대 저장고 Def 이름을 검사하지 않는다.
- 일괄 해킹은 현재 맵의 모든 `CompHackable` 중 아직 해킹되지 않았고 잠금이 아니며 원격 전용이 아닌 객체를 `HackNow()`로 처리한다. MapPortal/PocketMapExit는 건너뛴다.

## 중요 제외 조건
포털/출구 자체는 `ThingDef.EverHaulable`이 true로 판정되더라도 포장 대상에 포함하지 않는다. 특히 고대 저장고 출구 사다리가 포장 목록에 들어가지 않도록 `thing is MapPortal`과 `thing is PocketMapExit` 검사를 유지한다.

## 빌드 규칙
- 모든 C# 코드는 `Source/` 아래에 둔다.
- `Assembly-CSharp.dll`은 RimWorld 설치 루트에 있다. `RimWorldWin64_Data/Managed`를 사용하지 않는다.
- `UnityStubs.dll`도 RimWorld 설치 루트에서 참조한다.
- Harmony는 `2009463077/1.7/Assemblies/0Harmony.dll`을 사용한다.
- 모드 루트의 `Build.bat`을 실행한다. 게임 루트는 모드 폴더 기준 `..\..`이다.
- MSBuild로 전달하는 `GameRoot`와 `HarmonyPath`는 절대 경로로 정규화한다.
- SDK 10 또는 11로 `net10.0`을 빌드한다.

## 원본 API 참고
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/MapPortal.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/TransferableOneWay.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/TransferableUtility.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/CompHackable.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/DesignationCategoryDef.cs
- https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD

## 검증
- 게임 DLL이 없는 환경에서 컴파일/인게임 테스트 완료라고 주장하지 않는다.
- Architect > Orders의 두 명령 표시 여부를 확인한다.
- 포장: 소유권 없음/적대 객체 포함, 플레이어/중립/우호 객체 제외, Pawn 제외, 포털/출구/고대 저장고 사다리 제외, 기존 포장 대기 목록 보존 확인.
- `MapPortal.leftToLoad`에만 항목이 추가되고, 포장 창이나 Pawn 선택이 자동으로 발생하지 않는지 확인.
- 해킹: 미해킹/비잠금/비원격 객체만 해킹되는지 확인.

## 중복 클래스 방지
- `BulkCommandUtility` 구현은 `Source/BulkCommandUtility.cs` 한 곳에만 둔다.
- `Mod.csproj`는 SDK 기본 Compile glob으로 `Source/` 아래의 C# 파일을 자동 포함한다. 같은 구현을 `Source/Utilities/` 등 다른 폴더에 복사하지 않는다.
- 기존 Designator의 호출 메서드(`QueuePackableUnownedAndHostile`, `HackAllOnCurrentMap`)와 이름을 맞춘다.

- 버튼 등록은 `ResolveReferences`의 `specialDesignatorClasses` 사전 변경에 의존하지 않는다. `ResolveDesignators` Postfix에서 최종 표시 목록에 직접 추가한다. 바닐라 또는 다른 모드가 목록을 재생성하면 Postfix가 다시 등록한다.

- 실행 결과 메시지에는 포장 지시 가능 물체를 소유 세력별(플레이어/적대/중립·우호/무소유)로 나눈 수와 실제 대상/신규 등록/이미 등록 수, 제외 Pawn/포털 수 및 선택된 포털 이름을 표시한다.
