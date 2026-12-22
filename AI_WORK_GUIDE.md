# AI 작업 가이드

## 프로젝트
- 모드 표시 이름: Lilly Bulk Actions (이전 표시 이름: Lilly Bulk Pack & Hack)
- PackageId / Harmony ID: lilly.bulkpackhack
- RimWorld 1.7, target net10.0

## 명령 등록
- DesignationCategoryDef.ResolveDesignators Postfix에서 최종 AllResolvedDesignators에 추가한다.
- 모든 일괄 명령과 일괄 구역 생성 버튼은 모드 자체 Def `LillyBulkOrders`에 등록한다. Def 파일은 `Defs/DesignationCategories/LillyBulkOrders.xml`, 화면 이름 번역은 `Languages/*/DefInjected/DesignationCategoryDef/LillyBulkOrders.xml`에 둔다. 표시 이름은 한국어 `일괄 작업`, 영어 `Bulk Actions`다.
- 새 카테고리의 `order=899`로 바닐라 `Orders`(`order=900`) 바로 뒤에 배치한다. 바닐라 `Orders`와 `Zone` 카테고리에는 모드 일괄 버튼을 등록하지 않는다.
- `LillyBulkOrders`: Designator_BulkIntegrated, Designator_BulkPack, Designator_BulkHack 및 Designator_BulkAction의 모든 `BulkActionKind`(낚시/비옥한 재배/일반 재배 구역 포함).
- `Designator_BulkIntegrated`는 선택된 `BulkCommandId`를 저장 순서대로 실행한다. 좌클릭은 실행, 우클릭은 전체 선택/해제와 개별 명령 포함 여부를 편집한다.
- 개별 Pack/Hack/Action Designator의 `RightClickFloatMenuOptions`에도 해당 `BulkCommandId`의 체크 항목을 제공한다. 반드시 `base.RightClickFloatMenuOptions`를 보존한다.
- `BulkCommandSelectionUtility`는 선택 목록을 `BulkPackHackSettings.IntegratedCommandSelection` 문자열에 저장한다. 기본값은 빈 문자열(아무 작업도 자동 선택하지 않음)이며, 변경은 즉시 저장한다. Pack/Hack은 별도 명령이고 나머지 ID는 이름이 같은 `BulkActionKind`로 변환한다.
- 통합 실행 순서는 Cancel(기존 지시 취소) → Hack → Pack → 나머지 선택 명령이다. Hackable 건물이 같은 통합 실행에서 해킹된 뒤 포장될 수 있게 Hack을 Pack보다 앞에 둔다. Cancel은 새로 추가하는 지시를 지우지 않도록 항상 맨 먼저 실행한다.
- Confirm Kill Def가 없거나 Fishing이 Odyssey/연구 조건을 만족하지 않으면 통합 실행에서 해당 기능을 건너뛴다.
- `BulkActionKind.ExtinguishFires`는 `ThingDefOf.Fire`를 검색해 `JobDefOf.BeatFire`를 정착민 작업 대기열에 추가한다. `TryTakeOrderedJob(..., requestQueueing: true)`를 사용해 현재 작업을 중단하지 않으며 현재 Job/JobQueue 중복 대상을 건너뛴다.
- `BulkActionKind.PrioritizeExtinguishFires`는 별도 즉시 우선 명령이다. `TryTakeOrderedJob(..., requestQueueing: false)`를 사용하고, `IsCurrentJobPlayerInterruptible()`가 false이거나 현재 작업이 `JobDef.forceCompleteBeforeNextJob`인 정착민은 건너뛴다. `forceCompleteBeforeNext`는 잘못된 필드명이다. 정착민당 화재 하나만 배정한다.
- 새 우선 명령은 활성 BeatFire와 다중 대상 ExtinguishFiresNearby는 건너뛰지만, 기존 대기열의 단일 BeatFire는 우선 명령으로 승격한다. `JobQueue.RemoveAll`로 동일 화재의 중복 예약만 제거한다.
- 우선 명령은 `CaptureAndClearJobQueue()`로 기존 작업 대기열을 보존하고, 우선 화재 작업 접수 후 `RestoreCapturedJobs()`로 나머지를 뒤에 복원한다. 작업 접수 실패 시에도 이전 대기열을 복원한다. 기존 일괄 화재 진압 구현을 변경하지 않는다.
- 화재 진압 버튼 아이콘은 `ThingDefOf.Fire.uiIcon`을 사용한다. 별도 아이콘 파일을 만들지 않는다.
- `Zone`: 바닐라 구역 카테고리 자체에는 일괄 Designator를 추가하지 않는다. 구역 생성도 `LillyBulkOrders`에 등록해야 하며 별도 카테고리로 분리하지 않는다.
- Designator_BulkAction은 BulkActionKind로 종류를 구분한다. 중복 Action은 추가하지 않는다.
- 모든 버튼은 isOrder=true, CanDesignateCell=false, ProcessInput에서 Find.CurrentMap을 전달한다.
- 낚시 구역은 Odyssey 활성화가 필요하다. 신 모드에서는 연구 조건을 우회하며, 일반 모드에서는 `DefDatabase<ResearchProjectDef>.GetNamedSilentFail("Fishing")`로 연구 Def를 조회해 존재하고 완료된 경우에만 표시한다. `ResearchProjectDefOf.Fishing` 필드는 현재 게임 API에 없으므로 사용하지 않는다.

## 화재 진압
- 현재 맵의 스폰된 `ThingDefOf.Fire`를 검색한다. 정적 화재와 Pawn에 부착된 화재 모두 검사한다.
- 플레이어 소유 자유 정착민 중 Manipulation이 가능하고 `WorkTypeDefOf.Firefighter`가 비활성화되지 않은 Pawn만 작업자로 사용한다.
- `fire.Position.InAllowedArea(firefighter)`와 `CanReach`를 확인한다. Pawn에 붙은 화재는 자기 자신을 대상으로 하지 않고, 바닐라 `WorkGiver_FightFires`와 같이 같은 Faction/HostFaction 관계 및 화재 위치/거리 조건을 적용한다.
- 기존 활성 Job과 JobQueue에 `JobDefOf.BeatFire` 또는 `JobDefOf.ExtinguishFiresNearby`로 같은 화재가 포함되어 있으면 건너뛴다.
- `JobMaker.MakeJob(JobDefOf.BeatFire, fire)`를 사용한다. 일반 명령은 queueing=true, 우선 명령은 queueing=false다. Fire를 직접 제거하거나 Extinguish Damage를 주지 않는다.

## YAML 기본 제외 설정
- 파일: `Config/BulkActionExclusions.yml`.
- 최상위 키는 일괄 명령 식별자(`BulkPack`, `BulkHack` 등), 하위 `ExcludedDefNames`는 해당 명령에서 제외할 ThingDef DefName 목록이다.
- 현재 parser는 이 YAML 서브셋(액션 섹션 + ExcludedDefNames block sequence 또는 빈 inline list)을 읽는다. 주석과 단일/쌍따옴표를 지원한다. 임의의 전체 YAML 문법을 지원한다고 가정하지 않는다.
- 새 명령의 제외 로직을 구현할 때 `BulkPackHackMod.ExclusionConfig.GetExcludedDefNames("ActionName")`를 호출해 해당 섹션을 사용한다. 기본 목록은 코드에 중복 하드코딩하지 않는다.
- 파일이 없거나 BulkPack 섹션을 읽을 수 없으면 AncientHatch/AncientHatchExit 안전 대체값을 사용하고 로그를 남긴다.

## 모드 설정
- SettingsCategory는 `Lilly_BPH_SettingsCategory` 번역 키를 사용하며 이름은 모드 전체 이름(Lilly Bulk Actions Settings)으로 표시한다. 포장 전용 모드처럼 보이지 않게 한다.
- 상단에 통합 명령 선택 체크박스를 두고, 아래에 "Bulk Pack Settings" 하위 영역을 구분한다. 옵션 창은 스크롤 가능한 Listing_Standard로 구성한다.
- `IntegratedCommandSelection`은 `integratedCommandSelection` Scribe 키로 저장한다. 선택은 `BulkCommandId` 이름을 콤마로 연결한 문자열이며 기존 다른 설정 키와 호환되도록 유지한다. `BulkPackHackSettings : ModSettings`에 사용자 추가 DefName 목록 문자열을 저장한다.
- 기본 제외 목록은 모드 루트의 `Config/BulkActionExclusions.yml`에서 로드한다. 코드에 목록을 중복 하드코딩하지 않는다.
- 설정 UI는 `Dialog_BulkPackDefPicker`에서 `ThingDef.category == Building && ThingDef.Minifiable`인 항목을 표시 이름과 DefName으로 검색·선택하게 한다. 사용자에게 DefName 직접 입력을 요구하지 않는다. 기본 YAML 제외 항목은 변경 불가로 표시하고, 사용자가 추가한 항목은 선택/해제할 수 있게 한다.
- 기존 세이브 호환성을 위해 `additionalExcludedPackDefNames` 저장 키와 문자열 데이터 형식을 유지한다. 이전에 저장된 DefName 문자열도 그대로 읽고, 목록 선택 시 줄바꿈으로 정규화한다. 미설치 모드의 기존 항목은 목록에서 별도 표시해 제거할 수 있게 한다.
- `SkipZeroMarketValueBuildings` 설정은 기본 true이며 `skipZeroMarketValueBuildings` 저장 키로 유지한다. 활성화 시 `building.MarketValue <= 0f`를 포장 후보에서 제외하고 `excludedZeroMarketValueCount`를 보고한다.
- 포장 보고서는 DefName 제외, 점유 불가, 시장 가치 제외, 해킹 미완료 제외 건수를 각각 별도 인자로 표시한다. 해킹 미완료 제외 수는 마지막 `{14}` 인자이며 Korean/English 번역 placeholder와 일치시킨다.

## 구현 규칙

### 포장
- ThingDef.Minifiable인 Building만 검사한다.
- `CompHackable`이 존재하고 `IsHacked == false`인 건물은 포장 후보에서 가장 먼저 제외한다. `alwaysUninstallable` 또는 적대 소유 조건으로 우회하지 않으며, `excludedNotHackedCount`로 보고한다.
- Faction이 null 또는 플레이어에게 Hostile인 건물만 대상. 미소유 건물은 vanilla `Designator_Uninstall.CanDesignateThing` 조건을 따라 `building.def.building.alwaysUninstallable`이 아니면 `ClaimableBy(Faction.OfPlayer).Accepted`가 true여야 한다. 점유 불가 상자/컨테이너는 제외하고 `excludedNotClaimableCount`에 반영한다. 적대 소유 건물은 기존 모드 기능 요구에 따라 계속 허용한다. 대상으로 선택되면 `SetFaction(Faction.OfPlayer, null)` 후 `DesignationDefOf.Uninstall` 추가.
- `Building_Crate`에 내용물이 남아 있고 `ClaimableBy(Faction.OfPlayer)`가 거부하면 소유 세력과 관계없이 미개봉 상자로 판단해 제외한다(`excludedNotClaimableCount` 및 `excludedUnopenedCrateCount`).
- `SkipZeroMarketValueBuildings`가 true이면 예외 없이 `building.MarketValue <= 0f`인 건물을 제외한다. 개봉된 빈 `Building_Crate`도 예외가 아니다. 기본값은 true.
- 열린 빈 보상 상자는 시장 가치 0 제외 옵션을 우회해 재포장할 수 있다. 이 예외는 `Building_Crate`에 한정한다.
- 기본 제외 ThingDef DefName은 `Config/BulkActionExclusions.yml`의 `BulkPack.ExcludedDefNames`에서 읽는다. `BulkPackHackSettings.GetExcludedPackDefNames()`는 YAML 기본 목록과 사용자 추가 목록을 대소문자 무시 HashSet으로 합쳐 제공한다. 설정 파일은 `BulkActionExclusionConfig`가 ModContentPack.RootDir 기준으로 읽는다. YAML 최상위 액션 섹션 구조는 다른 일괄 명령으로 확장할 수 있으며, 현재 실제 적용은 BulkPack만 연결되어 있다. 사용자는 게임 설정창에서 개인 추가 목록도 관리할 수 있다.
- 작업량 0, Frame, 기존 Uninstall, Deconstruct 충돌은 제외. 점유 불가 제외 수는 포장 결과의 마지막 인자 `{12}`로 표시.
- MapPortal, TransferableOneWay, HaulableEver 사용 금지. 실제 작업은 WorkGiver_Uninstall.

### 메우기
- `BulkActionKind.FillIn`은 Architect > Bulk Orders에 등록한다.
- 바닐라 `Designator_FillIn.CanDesignateThing`과 동일하게 현재 맵의 스폰된 `Crater` 객체에 `DesignationDefOf.FillIn`을 추가한다. `PitBurrow`는 `Crater`를 상속하므로 자동 포함된다.
- 기존 FillIn 지시가 있는 대상은 중복 등록하지 않는다.
- 직접 `FillIn()`, `Destroy()` 또는 Job 생성을 호출하지 않는다. 실제 작업과 제거는 바닐라 `WorkGiver_FillIn` / `JobDriver_FillIn`이 수행한다.

### 구조
- `BulkActionKind.Rescue`는 Architect > Bulk Orders에 등록한다.
- 대상 후보는 `map.mapPawns.SpawnedDownedPawns`에서 수집하고, 보고서에 전체 다운 Pawn 수와 바닐라 수동 구조 가능 대상 수를 별도로 표시한다. 플레이어 세력으로 한정하지 않는다.
- 대상 조건은 `FloatMenuOptionProvider_RescuePawn.GetSingleOptionFor`와 동일하게 맞춘다: `HealthAIUtility.WantsToBeRescued`, 플레이어에게 적대적이지 않은 세력, `WillJoinColonyIfRescued`가 아님, 죄수/노예/콜로니 메크가 아님, 수유 가능 아기가 아님, 항상 다운 상태인 생명 단계가 아닌 경우 의료 휴식 필요, `MedicalCareCategory.NoCare`가 아님.
- 작업자별 판정은 수동 명령과 같이 `HealthAIUtility.CanRescueNow(rescuer, target, true)`를 사용한다. `forced=true`는 서로 다른 우호 세력 Pawn을 허용한다. 강제 판정이 우회하는 경로/예약 조건은 별도로 `CanReach`와 `CanReserve`로 재확인한다.
- 작업자는 현재 맵의 `FreeColonistsSpawned` 중 생존·비다운 상태이고 Manipulation 능력이 있는 정착민이다.
- `RestUtility.FindBedFor(target, rescuer, false, false, null)`로 침상을 찾고, 바닐라 수동 구조 메뉴와 동일하게 기존 예약 무시 검색을 한 번 더 시도한다.
- `JobMaker.MakeJob(JobDefOf.Rescue, target, bed)`를 만든 뒤 `TryTakeOrderedJob(job, JobTag.Misc, true)`로 작업 대기열 끝에 추가한다. `requestQueueing=true`를 유지해 현재 작업을 강제로 중단하지 않는다.
- 현재 실행 중인 Rescue 작업이 같은 대상을 처리 중이면 중복 등록하지 않는다. 결과 보고 인자 수와 한국어/영어 placeholder 수를 일치시킨다.

### 구속
- `BulkActionKind.Arrest`는 Architect > Bulk Orders에 등록한다.
- 대상은 `target.Faction != null && target.Faction.HostileTo(Faction.OfPlayer)`인 Pawn만 허용한다. 플레이어 소유·중립·우호 Pawn을 포함하지 않는다.
- 바닐라 `FloatMenuOptionProvider_Arrest` 조건을 따라 다운 상태이면서 유죄인 Pawn은 제외하고, `target.CanBeArrestedBy(arrestor)` 및 경로/예약 가능 여부를 확인한다.
- `CaptureUtility.TryGetBed(arrestor, target, out prisonerBed)`로 죄수 침상을 확인한 뒤 `JobMaker.MakeJob(JobDefOf.Arrest, target, prisonerBed)`를 만든다.
- `TryTakeOrderedJob(job, JobTag.Misc, true)`로 작업 대기열 끝에 추가해 정착민의 기존 작업을 강제로 중단하지 않는다. 실행 중인 Arrest 작업과 중복하지 않는다.
- 적대 여부 검사는 버튼 실행 시 매번 수행한다. 보고에 대상 수, 새 작업, 기존 작업, 제외 사유, 등록 실패를 표시한다.

### 해체
- `BulkActionKind.Deconstruct`는 Architect > Bulk Orders에 등록한다.
- 현재 맵의 스폰된 Thing에서 `thing.GetInnerIfMinified() as Building`을 확인하고 `building.def.category == ThingCategory.Building`인 경우만 검사한다.
- 플레이어 소유 건물(`building.Faction == Faction.OfPlayer`)은 바닐라 해체 허용 여부와 관계없이 먼저 제외하고 별도 건수로 보고한다.
- 나머지 대상은 바닐라 `Designator_Deconstruct.CanDesignateThing` 규칙을 따른다: `building.DeconstructibleBy(Faction.OfPlayer).Accepted`가 true여야 하고, 원본 Thing에 기존 Deconstruct 또는 Uninstall 지시가 없어야 한다.
- 원본 Thing에 `DesignationDefOf.Deconstruct`를 추가한다. 세력을 변경하거나 `Destroy`를 직접 호출하지 않는다.
- 바닐라 `Designator_Deconstruct.DesignateThing`은 Frame 및 `WorkToBuild == 0` 대상을 즉시 파괴하므로, 일괄 해체에서는 `thing.def.IsFrame` 또는 작업량 0인 대상을 안전하게 건너뛰고 보고한다.

### 채굴
- thing.def.mineable인 스폰 객체를 찾는다.
- Mine은 셀 대상이므로 HashSet<IntVec3>로 중복 제거.
- 기존 Mine/MineVein 셀은 제외하고, Mine 지시 추가 후 SmoothWall 지시 제거.

### 벌목/수확/제초 및 재배 구역 보호
- 벌목: Plant, IsTree, 비그루터기, Mature, HarvestableNow 조건을 확인하고 `IsPreventCutting(plant)`가 false일 때만 HarvestPlant 추가.
- 수확: harvestTag Standard, Mature, HarvestableNow, CanYieldNow 조건을 확인하고 `IsPreventCutting(plant)`가 false일 때만 HarvestPlant 추가.
- 제초: 야생 비수목(!IsTree && !sown) 식물 중 `IsPreventCutting(plant)`가 false인 대상에만 CutPlant 추가. Mature Standard 수확 작물은 보존.
- `CompPlantPreventCutting.PreventCutting`이 true인 식물은 벌목/수확/제초 명령에서 제외한다. 기존 보호 검사 로직을 제거하거나 우회하지 않는다.
- 비옥한/일반 재배 구역 생성 시에도 각 셀의 `map.thingGrid.ThingsListAt(cell)`를 검사해 PreventCutting이 true인 식물이 점유한 셀을 제외한다. 여러 셀 식물은 셀별로 검사한다. 제외 셀 수를 결과 보고의 마지막 인자로 표시하며 한국어/영어 번역 placeholder와 일치시킨다.
- 낚시 구역은 물 셀이므로 식물 보호 필터를 적용하지 않는다.
- 실제 작업은 바닐라 식물 WorkGiver가 수행.

### 열기
- `IOpenable.CanOpen`이 true인 객체를 찾는다.
- 실제 관/매장 시설은 `Building_CorpseCasket` 또는 `Building_CryptosleepCasket`로 판별한다. 플레이어 소유일 때만 제외하고, 무소유/비플레이어 소유 관은 Open 대상에 포함한다.
- 일반 객체는 기존대로 `Faction == null`인 경우만 대상으로 한다.
- `Building_Casket`를 기준으로 분류하지 않는다. `Building_Crate : Building_Casket`이므로 보상 상자까지 관으로 오인한다. `Building_FleshSack`도 `Building_Casket` 하위 클래스이지만 실제 관/매장 시설은 아니다.
- 보고서 `{3}`은 소유 일반 객체 제외 수, `{4}`는 플레이어 소유 관/매장 시설 제외 수.
- Open designation만 추가하고 `Open()` 직접 호출 금지.

### 확인 사살
- 현재 맵의 Downed/non-dead/hostile Pawn만 대상으로 한다.
- `DefDatabase<DesignationDef>.GetNamedSilentFail("KAU_FinishOffDesignation")`로 Keyz' Allow Utilities의 표식을 동적으로 찾는다. 이 Def는 Keyz' Allow Utilities의 `DesignationDefs.xml`에 정의된다.
- 대상에 `KAU_FinishOffDesignation`이 없을 때만 `new Designation(target, finishOffDesignation, null)`을 추가한다. 이미 있는 표식은 중복하지 않는다.
- Pawn을 고르거나 `JobMaker`, `TryTakeOrderedJob`, `AttackMelee`로 정착민을 직접 배정하지 않는다. Keyz' Allow Utilities의 `WorkGiver_FinishOff`와 `JobDriver_FinishOff`가 표식을 소비해 작업한다.
- Keyz' Allow Utilities Def가 없으면 명령 버튼 자체가 표시되지 않는다. 실행 메서드에도 방어 검사를 남겨 잘못된 호출을 막는다. `About.xml`은 `UnlimitedHugs.AllowTool`을 `loadAfter`에 둔다(하드 의존성은 아님).

### 사냥/도축/길들이기
- Hunt: AnimalOrWildMan, 감옥 내 죄수 아님, Faction 없음 또는 non-humanlike faction, 기존 Hunt 없음. Vanilla처럼 RemoveAllDesignationsOn 후 Hunt.
- Slaughter: IsAnimal, Faction.OfPlayer, not InAggroMentalState. Slaughter 추가 후 ReleaseAnimalToWild만 제거.
- Tame: TameUtility.CanTame. 기존 지시 제거 후 Tame.

### 운반/취급 허용/점거
- Haul: designateHaulable true, IsInValidStorage false, DesignationDefOf.Haul.
- Handling: FreeColonistsSpawned 중 workSettings 존재, Handling disabled 아님, priority 0일 때 Pawn_WorkSettings.DefaultPriority 설정. 버튼 아이콘은 `UI/Designators/BulkHandling`을 사용한다. 길들이기/입양 아이콘을 재사용하지 않는다.
- Claim: Faction != player, ClaimableBy(player).Accepted, SetFaction(player,null), OccupiedRect에 MetaPuffs.

### 취소
- AllDesignations.ToList() 복사 후 designateCancelable 지시만 RemoveDesignation.
- 플레이어 소유 Blueprint/Frame은 Destroy(DestroyMode.Cancel).
- Zone, 완료 건물, 일반 Thing 삭제 금지.

## 구역
- 비옥한/일반 재배 구역은 `CompPlantPreventCutting.PreventCutting`이 true인 식물이 점유한 셀을 제외한다. 보호 식물 셀은 `map.thingGrid.ThingsListAt(cell)`로 확인한다.
- Fishing: ModLister.CheckOdyssey("Fishing"), Freshwater/Saltwater, Water, passability != Impassable, AnyFishPopulationAt, ZoneAt null, Designator_ZoneAdd.IsZoneableCell. 담수/해수 분리해 Zone_Fishing 생성.
- Growing minimum fertility: Biotech 0.5, otherwise Plant_Potato.fertilityMin. Ideology에서 Fungal Gravel designator 허용 시 Nutrifungus minimum도 반영.
- Fertile: fertility > 1.0. Normal: minimum <= fertility <= 1.0.
- ZoneAt null, IsZoneableCell 통과. 연결 component마다 Zone_Growing 생성.
- Zone_Growing.AddCell은 바닐라 plant warning을 발생시킬 수 있다.

## About.xml 설명
- `About/About.xml`의 `<description>`은 `ModMetaData.Description`에서 일반 문자열로 반환되며 `Languages/*/Keyed` 번역 키가 자동 적용되지 않는다.
- `<descriptionsByVersion>`은 언어별이 아니라 게임 버전별 설명을 지정하는 기능이다.
- 언어별 About 설명이 필요한 경우 별도 런타임 코드/모드 매니저 패치 없이는 구현하지 않는다. 현재 프로젝트는 모드 목록에서 모든 사용자가 읽을 수 있도록 `<description>`에 한국어와 영어를 함께 작성한다.
- 처음 보는 사용자에게 사용 방법, 메뉴 위치, 각 명령의 효과, 현재 지도 전체 대상이라는 점, 즉시 실행과 바닐라 작업 지시의 차이, DLC/의존성을 설명한다.

## 번역
- 신규 버튼 키와 Report 키는 Korean/English Keyed XML 양쪽에 유지.
- Report에 전달하는 인자 수와 번역 placeholder 개수를 일치시킨다.
- 객체 배열을 `Translator.Translate(string, params object[])`에 직접 전달하지 않는다. `NamedArgument[]`로 변환한 뒤 `key.Translate(namedArgs)`를 사용해 최신 `TranslatorFormattedStringExtensions` API를 호출한다. 번역 파일의 `{0}`, `{1}` 형식은 배열 순서에 대응한다.

## Steam 창작마당 업로드 규칙
- 미리보기 파일의 경로와 파일명은 반드시 `About/Preview.png`로 고정한다(대소문자 포함).
- 원본이 PNG가 아니라 애니메이션 GIF여도 RimWorld 인식을 위해 파일명은 반드시 `Preview.png`로 한다. GIF 바이트를 PNG로 재인코딩하지 않는다.
- 파일 크기는 1MB 미만으로 유지하고 업로드 전 실제 파일 존재/크기를 검사한다.
- `About/preview.gif` 등 임의 파일명은 RimWorld의 미리보기 경로로 인식되지 않으므로 만들지 않는다.

## 빌드 규칙
- 모든 코드 Source/ 아래. SDK default Compile glob으로 중복 클래스 복사 금지.
- Assembly-CSharp.dll 및 UnityStubs.dll은 RimWorld 설치 루트. RimWorldWin64_Data/Managed 사용 금지.
- Harmony는 2009463077/1.7/Assemblies/0Harmony.dll.
- Build.bat 상대 경로 사용, 드라이브 문자 하드코딩 금지.
- SDK 10/11, target net10.0.
- 빌드 또는 인게임 테스트가 실제 수행되지 않았다면 완료로 보고하지 않는다.

## 원본 API
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/Gizmo.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/Command.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/GizmoGridDrawer.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_FillIn.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Crater.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/WorkGiver_FillIn.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/JobDriver_FillIn.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/WorkGiver_RescueDowned.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/HealthAIUtility.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/FloatMenuOptionProvider_RescuePawn.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/FloatMenuOptionProvider_Arrest.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/WorkGiver_FightFires.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/FloatMenuOptionProvider_ExtinguishFires.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/JobDriver_BeatFire.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Fire.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/JobDef.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/AI/Pawn_JobTracker.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/AI/JobQueue.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/CaptureUtility.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Deconstruct.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Uninstall.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Mine.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_PlantsHarvestWood.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_PlantsHarvest.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Open.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Hunt.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Slaughter.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Tame.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Haul.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Claim.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_Cancel.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_ZoneAdd_Growing.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Designator_ZoneAdd_Fishing.cs

## 버튼 아이콘
- `BulkActionKind.Rescue` -> 바닐라 `UI/Icons/Trainables/Rescue` 아이콘을 재사용한다.
- `BulkActionKind.Arrest` -> 바닐라 `UI/Designators/Claim` 아이콘을 재사용한다. 별도 텍스처 파일을 추가하지 않는다.
- `BulkActionKind.Deconstruct`는 바닐라 `UI/Designators/Deconstruct` 아이콘을 재사용한다. 별도 텍스처 파일을 추가하지 않는다.
- `BulkActionKind.EnableHandling` -> `UI/Designators/BulkHandling` (`Textures/UI/Designators/BulkHandling.png`). 프로젝트 소유자가 올린 게임 화면에서 손 모양과 상단 원형 표시를 추출한 64×64 투명 PNG.
- `BulkActionKind.ExecuteDowned` -> `UI/Designators/BulkConfirmKill` (`Textures/UI/Designators/BulkConfirmKill.png`). 프로젝트 소유자가 올린 게임 화면에서 단검과 반짝임을 추출한 64×64 투명 PNG.
- `BulkActionKind.ExtinguishFires`와 `PrioritizeExtinguishFires`는 바닐라 `ThingDefOf.Fire.uiIcon`을 함께 사용한다. 별도 텍스처 파일을 추가하지 않는다.
- 같은 의미의 다른 아이콘으로 임의 대체하지 말고, 두 액션은 항상 전용 경로를 사용한다.
