# Lilly Bulk Pack & Hack

RimWorld 1.7용 독립 모드입니다. Architect > Orders에 `일괄 포장`과 `일괄 해킹` 명령을 추가합니다.

## 기능

### 일괄 포장

현재 맵의 건물 중 `ThingDef.Minifiable`이 true인 건물을 검색합니다. 소유자 없음 또는 플레이어에게 적대적인 세력 소유 건물만 대상으로 바닐라 `DesignationDefOf.Uninstall` 지시를 추가합니다.

- 실제 포장/설치 해제 작업은 바닐라 `WorkGiver_Uninstall`이 림에게 배정합니다. 모드는 포털 적재 목록이나 운반 작업을 만들지 않습니다.
- 플레이어 소유 및 중립/우호 세력 소유 건물은 대상에서 제외합니다.
- 무소유/적대 세력 건물은 바닐라 `Designator_Uninstall.DesignateThing`과 동일하게 플레이어 소유로 변경한 뒤 지시를 추가합니다. 이 소유권 변경은 바닐라 설치 해제 지정 동작과 동일합니다.
- 작업량이 0인 건물과 Frame은 바닐라 지정자에서 즉시 설치 해제되는 대상이므로, 림이 처리하도록 하는 일괄 명령에서는 제외합니다.
- 이미 설치 해제 지시가 있는 건물은 중복 지정하지 않습니다. 철거(`Deconstruct`) 지시가 있는 건물도 충돌 방지를 위해 건너뜁니다.
- 저장 구역, 홈 영역, 예약 여부는 검사하지 않습니다.

포장 가능 여부는 바닐라 `ThingDef.Minifiable` 속성을 사용합니다. 이 속성은 `ThingDef.minifiedDef`가 설정되어 있는지로 결정됩니다. [MinifyEverything](https://github.com/erdelf/MinifyEverything/blob/master/Source/MinifyEverything/MinifyEverything.cs)는 추가 건물 정의에 minifiedDef 및 설치 청사진 정의를 생성해 Minifiable 상태로 만드는 방식을 사용하므로, 해당 모드가 활성화되어 있다면 그 모드가 포장 가능하게 만든 건물도 이 명령에서 찾을 수 있습니다.

실행 결과 메시지에는 맵 전체 객체 수, 포장 가능 건물 수, 플레이어/적대/중립·우호/무소유 건물 수, 지시 대상 수, 신규 지정 수, 기존 지정 수, 작업 불가 및 철거 지시 충돌로 제외된 수를 표시합니다.

### 일괄 해킹

현재 맵의 `CompHackable` 객체를 검색해 즉시 해킹합니다. 이미 해킹된 객체, 잠금 상태인 객체, 원격 해킹 전용 객체는 제외합니다.

## 설치

모드 폴더에 `Lilly-Bulk-Pack-Hack` 폴더를 넣고 Harmony 3.0을 함께 사용합니다.

## 빌드

모드 루트에서 `Build.bat`을 실행합니다.

- Target Framework: `net10.0`
- .NET SDK: 10 또는 11
- `Assembly-CSharp.dll`: RimWorld 설치 루트
- `UnityStubs.dll`: RimWorld 설치 루트
- Harmony: `2009463077/1.7/Assemblies/0Harmony.dll`
- 프로젝트: `Source/Mod.csproj`
- 출력: `Assemblies/LillyBulkPackHack.dll`

게임 DLL 경로는 상대 경로를 기준으로 해석하며 드라이브 문자를 하드코딩하지 않습니다.

## 소스 파일 구조

- `BulkCommandUtility`는 `Source/BulkCommandUtility.cs` 한 곳에서만 정의합니다.
- `Source/Utilities/BulkCommandUtility.cs`와 같이 같은 클래스를 다른 경로에 복제하지 마세요. SDK 프로젝트가 `Source/**/*.cs`를 자동 포함하므로 클래스 중복 컴파일 오류가 발생합니다.

## Architect 명령 등록

Architect > Orders의 실제 표시 목록인 `DesignationCategoryDef.AllResolvedDesignators`에 바닐라 `ResolveDesignators` 실행 직후 명령 인스턴스를 추가합니다. 각 명령은 목록에 이미 존재하는지 확인한 후 추가하므로 중복되지 않습니다.
