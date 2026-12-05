# AI 작업 가이드

## 프로젝트
- 모드 이름: Lilly Bulk Pack & Hack
- PackageId: `lilly.bulkpackhack`
- Harmony ID: `lilly.bulkpackhack`
- 대상: RimWorld 1.7

## 기능
- `DesignationCategoryDef.ResolveDesignators` Postfix에서 `defName == "Orders"`인 카테고리의 `AllResolvedDesignators`에 `Designator_BulkPack`과 `Designator_BulkHack` 인스턴스를 직접 추가한다. 바닐라가 목록을 Clear/재생성한 직후이므로 실제 Architect 표시 목록에 반영된다.
- 두 Designator의 표시 순서는 `Order = -100f`, `-99f`로 바닐라 기본 명령 앞쪽에 둔다. 두 Designator는 영역 지정 도구가 아닌 즉시 실행 명령이다. `CanDesignateCell`은 false를 반환하고 `ProcessInput`에서 현재 `Find.CurrentMap`을 처리한다.
- 일괄 포장은 현재 맵의 `map.listerThings.AllThings`에서 `Building`을 찾고 `building.def.Minifiable`이 true인 건물만 후보로 삼는다. `ThingDef.Minifiable`은 `minifiedDef != null` 여부다. `HaulableEver` 또는 운반 가능 여부로 판별하지 않는다.
- 추가로 작업량(`StatDefOf.WorkToBuild`)이 0보다 크고 Frame이 아닌 건물만 림 작업 지시 대상으로 삼는다. 바닐라 `Designator_Uninstall.DesignateThing`은 작업량이 0이거나 Frame이면 즉시 `Uninstall()`을 호출하므로, 림이 직접 처리하도록 하는 이 명령에서는 제외한다.
- 소유자 없음 또는 `Faction.HostileTo(Faction.OfPlayer)`인 건물만 대상으로 한다. 플레이어 소유 및 중립/우호 소유 건물은 통계에만 포함하고 지시하지 않는다.
- 지시 대상의 소유자가 플레이어가 아니면 `building.SetFaction(Faction.OfPlayer, null)`을 호출한다. 이는 바닐라 `Designator_Uninstall.DesignateThing`의 동작과 일치하며, `WorkGiver_Uninstall`의 소유 세력 검사에서 플레이어 림이 해당 건물을 처리할 수 있도록 한다.
- 기존 `DesignationDefOf.Uninstall` 지시가 있으면 중복 추가하지 않는다. `DesignationDefOf.Deconstruct` 지시가 있으면 충돌 방지를 위해 건너뛴다.
- 실제 지시는 `map.designationManager.AddDesignation(new Designation(building, DesignationDefOf.Uninstall, null))`로 추가한다. 포장 완료, 운반, 작업 예약/할당을 직접 실행하지 않는다. 실제 작업은 바닐라 `WorkGiver_Uninstall`과 `JobDefOf.Uninstall`이 맡는다.
- 포장 처리에 `MapPortal`, `PocketMapExit`, `TransferableOneWay`, `leftToLoad`, `AddToTheToLoadList`, `Dialog_EnterPortal`를 사용하지 않는다. 포털/적재 목록 기반 코드는 이전 구현이며 잘못된 접근이므로 복원하지 않는다.
- 일괄 해킹은 현재 맵의 모든 Thing 중 `CompHackable`이 있고, 아직 해킹되지 않았으며 잠금 상태가 아니고 원격 전용이 아닌 객체를 `HackNow()`로 처리한다.

## MinifyEverything 참고
- 참고 저장소: https://github.com/erdelf/MinifyEverything
- 소스: https://github.com/erdelf/MinifyEverything/blob/master/Source/MinifyEverything/MinifyEverything.cs
- `GenerateImpliedDefsPostfix`는 건물 `ThingDef`에 `minifiedDef`를 지정하고 `ThingDefGenerator_Buildings.NewBlueprintDef_Thing`을 사용해 일반/설치 청사진 및 minified 정의를 생성한다.
- 따라서 일괄 포장은 `ThingDef.Minifiable`을 기준으로 검사해야 한다. `ThingRequestGroup.HaulableEver`는 일반 운반 대상으로만 판별하므로 건물 포장 가능 여부와 혼동하지 않는다.
- MinifyEverything이 아닌 모드가 만든 바닐라/모드별 Minifiable 건물도 같은 속성으로 처리한다. Minifiable이 false인 건물 정의를 이 모드에서 임의 생성하거나 변경하지 않는다.

## 빌드 규칙
- 모든 C# 코드는 `Source/` 아래에 둔다.
- `Assembly-CSharp.dll`은 RimWorld 설치 루트에 있다. `RimWorldWin64_Data/Managed`를 사용하지 않는다.
- `UnityStubs.dll`도 RimWorld 설치 루트에서 참조한다.
- Harmony는 `2009463077/1.7/Assemblies/0Harmony.dll`을 사용한다.
- 모드 루트의 `Build.bat`을 실행한다. 게임 루트는 모드 폴더 기준 `..\\..`이다.
- MSBuild로 전달하는 `GameRoot`와 `HarmonyPath`는 절대 경로로 정규화한다.
- SDK 10 또는 11로 `net10.0`을 빌드한다.

## 원본 API 참고
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Uninstall.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/WorkGiver_Uninstall.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/DesignationManager.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/Designation.cs
- https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD

## 검증
- 게임 DLL이 없는 환경에서 컴파일/인게임 테스트 완료라고 주장하지 않는다.
- Architect > Orders의 두 명령 표시 여부를 확인한다.
- 포장: Minifiable 건물 판정, 무소유/적대 대상 포함, 플레이어/중립/우호 대상 제외, 기존 Uninstall 지시 중복 방지, Deconstruct 충돌 제외, 실제 림의 Uninstall 작업 진행 여부를 확인한다.
- 포장 명령은 바닐라 Uninstall designation만 추가한다. 포털, 적재 Transferable, 운반 작업, 자동 포장 완료를 실행하지 않는다.
- 해킹: 미해킹/비잠금/비원격 객체만 해킹되는지 확인한다.

## 중복 클래스 방지
- `BulkCommandUtility` 구현은 `Source/BulkCommandUtility.cs` 한 곳에만 둔다.
- `Mod.csproj`는 SDK 기본 Compile glob으로 `Source/` 아래의 C# 파일을 자동 포함한다. 같은 구현을 `Source/Utilities/` 등 다른 폴더에 복사하지 않는다.
- 기존 Designator의 호출 메서드(`QueuePackableUnownedAndHostile`, `HackAllOnCurrentMap`)와 이름을 맞춘다.
- 버튼 등록은 `ResolveReferences`의 `specialDesignatorClasses` 사전 변경에 의존하지 않는다. `ResolveDesignators` Postfix에서 최종 표시 목록에 직접 추가한다. 바닐라 또는 다른 모드가 목록을 재생성하면 Postfix가 다시 등록한다.
- 포장 결과 메시지에는 전체 맵 객체 수, Minifiable 건물 수, 플레이어/적대/중립·우호/무소유별 개수, 지시 대상/신규 지정/기존 지정 수와 작업 불가/철거 지시 충돌로 제외된 개수를 표시한다.
