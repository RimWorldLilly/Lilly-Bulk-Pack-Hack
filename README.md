# Lilly Bulk Actions

RimWorld 1.7용 독립 모드입니다. Architect > **Bulk Actions(일괄 작업)** 카테고리에 일괄 명령과 일괄 구역 생성 버튼을 함께 추가합니다. 선택한 여러 작업을 한 번에 실행하는 통합 명령도 제공합니다. 현재 버전은 1.34.89입니다.

## 일괄 작업 (Bulk Actions)

**통합 명령** 버튼은 선택해 둔 여러 일괄 작업을 한 번에 실행합니다. 통합 명령 버튼을 우클릭하면 포함할 작업을 선택할 수 있고, 개별 일괄 버튼을 우클릭하면 해당 작업을 통합 명령 목록에 추가하거나 제거할 수 있습니다. 같은 선택 목록은 옵션 > 모드 설정 > **Lilly Bulk Actions 설정**에서도 편집할 수 있습니다. 실행 순서는 기존 지시 취소, 해킹, 포장, 나머지 선택 작업 순서입니다. 새 설치에서는 안전을 위해 기본 선택이 비어 있으며, 실행할 작업을 직접 선택해야 합니다.

| 명령 | 처리 내용 |
|---|---|
| 일괄 포장 | 무소유/적대 세력의 Minifiable 건물에 바닐라 Uninstall 지시. CompHackable 건물은 해킹 완료 후에만 포장하며, 개인 예외는 검색 가능한 건물 목록에서 선택 |
| 일괄 해킹 | 현재 맵의 미해킹·비잠금·비원격 CompHackable 즉시 해킹 |
| 일괄 채굴 | mineable 객체 위치에 바닐라 Mine 셀 지시 |
| 일괄 메우기 | 분화구와 Anomaly PitBurrow에 바닐라 FillIn 지시 |
| 일괄 해체 | 플레이어 소유가 아닌 바닐라 해체 가능 건물에 Deconstruct 지시. 프레임/작업량 0 대상은 즉시 파괴 방지를 위해 제외 |
| 일괄 구조 | 바닐라 수동 Rescue 조건을 만족하는 비적대 다운 Pawn(우호·동맹 포함)에 구조 작업을 대기열로 추가 |
| 일괄 구속 | 적대 세력 Pawn만 바닐라 Arrest 작업을 정착민 작업 대기열에 추가 |
| 일괄 화재 진압 | 현재 맵의 화재에 바닐라 BeatFire 작업을 정착민의 작업 대기열에 추가 |
| 일괄 우선 화재 진압 | 중단 가능한 현재 작업보다 화재 진압을 먼저 지시하고 기존 예약 작업은 뒤에 복원 |
| 일괄 다자란 벌목 | 성숙한 수확 가능 나무에 HarvestPlant(목재) 지시. 벌목 방지 식물 제외 |
| 일괄 다자란 수확 | 성숙하고 수확량이 있는 Standard 작물에 HarvestPlant 지시. 수확 방지 식물 제외 |
| 일괄 열기 | 소유 세력이 없는 IOpenable 객체에 Open 지시. 관/매장 시설 제외 |
| 일괄 확인 사살 | Keyz' Allow Utilities이 설치된 경우에만 버튼 표시. 다운된 적대 Pawn에 KAU_FinishOffDesignation 표식을 추가해 Keyz' Allow Utilities 작업 시스템에 위임 |
| 일괄 사냥/도축/길들이기 | 바닐라 Hunt/Slaughter/Tame 조건으로 각각 지시 추가 |
| 일괄 운반 | designateHaulable이며 유효 저장고에 있지 않은 객체에 Haul 지시 |
| 일괄 취급 허용 | 자유 정착민에게 Handling 작업 우선순위 3 설정 |
| 일괄 점거 | ClaimableBy가 허용하는 객체를 플레이어 소유로 변경 |
| 일괄 제초 | 야생 비수목 식물에 CutPlant 지시. 재배 작물과 성숙한 표준 수확 작물 보존 |
| 일괄 취소 | 취소 가능 지시 및 플레이어 소유 Blueprint/Frame 취소 |

## 기본 제외 목록 및 사용자 설정
기본 제외 목록은 모드 폴더의 `Config/BulkActionExclusions.yml`에서 관리합니다.

```yaml
BulkPack:
  ExcludedDefNames:
    - AncientHatch
    - AncientHatchExit
```

새로운 제외 항목은 `- ThingDefName` 형태로 추가하면 됩니다. 각 최상위 섹션은 일괄 명령별 목록이며, 향후 다른 명령도 같은 구조로 제외 목록을 연결할 수 있습니다. 현재 버전에서 실제 적용되는 YAML 목록은 `BulkPack`입니다. 다른 명령 섹션은 향후 기능 확장을 위한 준비 항목입니다.

게임 내 옵션 > 모드 설정 > **Lilly Bulk Actions 설정**에서 통합 명령 실행 목록과 일괄 포장 동작을 함께 관리합니다. 포장 설정 영역의 검색 가능한 건물 목록을 열어 표시 이름으로 개인 예외를 추가하거나 제거할 수 있습니다. DefName을 직접 입력할 필요가 없으며, 저장된 기존 DefName 목록도 자동으로 이어서 사용합니다. 같은 설정 화면에서 **시장 가치가 0 이하인 건물 포장 제외**를 켜거나 끌 수 있으며, 기본값은 켜짐입니다.

### 중요한 동작
- 일괄 구조는 현재 맵의 다운 Pawn 중 바닐라 수동 Rescue 메뉴와 동일한 대상 조건을 만족하는 Pawn을 처리합니다. 플레이어 세력뿐 아니라 우호·동맹 세력도 포함하고, 적대 세력·죄수·노예·콜로니 메크·수유 중인 아기 등 바닐라 수동 구조 메뉴에서 제외되는 대상은 건너뜁니다. Manipulation이 가능한 정착민의 작업 대기열에 Rescue 작업을 추가하며 기존 작업을 강제로 중단하지 않습니다. 보고서에는 전체 다운 Pawn 수와 구조 가능 대상 수를 따로 표시합니다.
- 일괄 구속은 `Faction.HostileTo(Faction.OfPlayer)`가 true인 적대 Pawn만 대상으로 합니다. 플레이어 소유·중립·우호 Pawn은 대상이 아닙니다. 바닐라 체포 가능 조건과 죄수 침상을 확인한 뒤 Arrest 작업을 정착민 대기열에 추가하며, 기존 작업을 강제로 중단하지 않습니다.
- 일괄 화재 진압은 현재 맵의 Fire를 검색해 바닐라 `BeatFire`를 기존 작업 뒤에 추가합니다.
- 일괄 우선 화재 진압은 같은 대상 조건으로 `BeatFire`를 즉시 우선 지시합니다. 일반 화재 진압으로 이미 대기 중인 개별 `BeatFire`도 즉시 승격하고 중복 예약을 제거합니다. 정착민당 한 화재만 배정하며, 중단 불가능한 작업자는 건너뜁니다. 나머지 예약 작업은 진압 뒤에 이어서 수행합니다. 기존 화재 진압 명령의 대기열 방식은 변경하지 않습니다.
- 포장은 현재 맵의 ThingDef.Minifiable 건물만 검색합니다. `CompHackable`이 있는 건물은 `CompHackable.IsHacked`가 true인 경우에만 후보가 되며, 해킹되지 않은 대상은 소유권/점유 가능 여부와 관계없이 제외합니다. 모드 설정이 켜져 있으면 시장 가치가 0 이하인 건물은 예외 없이 제외합니다. 개봉된 보상 상자도 이 시장 가치 조건을 우회하지 않습니다. 미개봉 상태에서 확인되지 않은 내용물이 남은 상자는 점유 불가로 제외합니다. 미소유 건물은 바닐라와 같이 `ClaimableBy(Faction.OfPlayer)`가 허용하거나 `alwaysUninstallable`인 경우에만 대상으로 삼습니다. 열기 전 점유가 불가능한 상자 등은 제외합니다. 적대 소유 건물은 기존 동작대로 대상에 포함합니다. 실제 작업은 WorkGiver_Uninstall이 수행합니다.
- 일괄 해체는 플레이어 소유 건물을 항상 제외하고, 그 외 대상은 바닐라 `Designator_Deconstruct`와 동일하게 내부 건물 포함 여부, Building 카테고리, `DeconstructibleBy(Faction.OfPlayer)` 조건을 확인합니다. 기존 Deconstruct/Uninstall 지정 대상은 건너뜁니다. 프레임과 작업량 0 건물은 바닐라 지정자가 즉시 파괴하므로 일괄 명령에서는 안전상 제외하며, 실제 해체는 바닐라 작업 시스템이 수행합니다.
- 열기는 `IOpenable.CanOpen`인 객체를 대상으로 합니다. 일반 상자는 무소유만 열며, 실제 관·매장 시설(`Building_CorpseCasket`, `Building_CryptosleepCasket`)은 플레이어 소유인 경우에만 제외합니다. 보상 상자인 `Building_Crate`는 `Building_Casket`의 하위 클래스이지만 관으로 분류하지 않습니다.
- 확인 사살 버튼은 Keyz' Allow Utilities의 `KAU_FinishOffDesignation` Def가 존재할 때만 표시됩니다. 버튼 실행 시 다운된 적대 Pawn에 표식만 추가하며, Keyz' Allow Utilities의 `WorkGiver_FinishOff`가 작업 우선순위에 따라 정착민을 선택하고 작업을 배정합니다. 이 명령 자체는 Pawn에 직접 Job을 지정하지 않습니다. Keyz' Allow Utilities이 비활성화되었거나 설치되지 않았다면 버튼도 표시되지 않습니다.
- 취급 허용은 현재 맵의 자유 정착민 중 Handling 작업이 꺼진 Pawn의 우선순위를 3으로 변경합니다.
- 일괄 취소는 designateCancelable인 지시와 플레이어 소유 Blueprint/Frame만 취소합니다. 구역과 완성된 건물은 삭제하지 않습니다.

## 일괄 구역 생성
구역 생성 버튼도 별도 바닐라 Zones 탭이 아닌 Architect > **Bulk Actions(일괄 작업)** 카테고리에 표시됩니다.
- 일괄 낚시 구역: 낚시 가능한 담수/해수 셀을 분리해 연결 영역마다 Zone_Fishing 생성. Odyssey 및 낚시 연구 필요.
- 일괄 재배구역(비옥함): 비옥도 1.0 초과인 재배 가능 셀.
- 일괄 재배구역(일반): 바닐라 재배 최소 비옥도 이상, 1.0 이하인 셀.
- 모든 구역 명령은 현재 맵 전체를 검색하고 기존 구역 및 바닐라 IsZoneableCell 검사에 걸리는 셀은 건너뜁니다. 비옥한/일반 재배 구역은 벌목·제초 방지(CompPlantPreventCutting.PreventCutting) 식물이 점유한 셀도 제외합니다. 낚시 구역 표시 여부는 Odyssey 활성화 및 `Fishing` 연구 Def의 완료 상태를 확인하며, 신 모드에서는 연구 조건을 우회합니다.
- 일괄 벌목·수확·제초 명령은 CompPlantPreventCutting.PreventCutting이 true인 식물을 대상으로 지정하지 않습니다.

## About 설명 및 언어
`About/About.xml`의 설명은 RimWorld가 일반 메타데이터 문자열로 읽으므로 `Languages` 폴더의 번역 키가 자동 적용되지 않습니다. 처음 보는 사용자를 위해 모드 설명에 한국어와 영어를 함께 수록했습니다. 게임 버전별 설명은 `<descriptionsByVersion>`으로 별도 지정할 수 있지만 언어별 설명 기능은 아닙니다.

## Steam 창작마당 업로드
`About/Preview.png` 파일이 필요합니다. 애니메이션 GIF를 사용하더라도 실제 GIF 데이터를 유지한 채 파일명을 정확히 `Preview.png`로 지정합니다. `About/preview.gif`처럼 다른 이름이나 확장자로 두면 RimWorld가 미리보기로 인식하지 못합니다. Steam 업로드용 미리보기는 1MB 미만이어야 합니다.

## 빌드
모드 루트에서 Build.bat을 실행합니다. Target Framework는 net10.0, .NET SDK 10 또는 11입니다. Assembly-CSharp.dll과 UnityStubs.dll은 RimWorld 설치 루트, Harmony는 2009463077/1.7/Assemblies/0Harmony.dll을 참조합니다. 소스 프로젝트는 Source/Mod.csproj, 출력은 Assemblies/LillyBulkPackHack.dll입니다. 게임 DLL 경로는 상대 경로를 기준으로 해석하며 드라이브 문자를 하드코딩하지 않습니다.

## Architect 명령 등록
Harmony Postfix가 바닐라 DesignationCategoryDef.ResolveDesignators 실행 직후 AllResolvedDesignators에 인스턴스를 추가합니다. 통합 명령, 모든 개별 일괄 명령, 일괄 구역 생성 버튼은 모드 자체 DesignationCategoryDef `LillyBulkOrders`에 등록합니다. 바닐라 `Orders`와 `Zone` 카테고리에는 모드 일괄 버튼을 추가하지 않습니다. 새 카테고리의 order는 899로 바닐라 Orders(900) 바로 뒤에 표시됩니다. 동일 명령의 중복 등록을 막습니다.

## 버튼 아이콘
- 일괄 취급 허용: 사용자가 제공한 게임 화면에서 손 모양 아이콘만 추출한 투명 PNG.
- 일괄 확인 사살: 사용자가 제공한 게임 화면에서 단검과 반짝임만 추출한 투명 PNG.
- 일괄 화재 진압: 바닐라 `ThingDefOf.Fire.uiIcon`을 재사용하며 별도 텍스처 파일을 추가하지 않습니다.
- 두 아이콘은 `Textures/UI/Designators/`에 포함되어 별도 모드에 의존하지 않는다.
