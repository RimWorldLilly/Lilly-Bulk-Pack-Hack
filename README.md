# Lilly Bulk Pack & Hack

RimWorld 1.7용 독립 모드입니다. Architect > Orders에 `일괄 포장`과 `일괄 해킹` 명령을 추가합니다.

## 기능

### 일괄 포장

버튼을 누르면 현재 맵의 모든 객체 중 바닐라 `ThingRequestGroup.HaulableEver` 그룹에 속하는 객체를 검색합니다. 저장 구역, 홈 영역, 예약 여부는 필터로 사용하지 않습니다.

- 소유자 없음 및 적대 세력 소유 객체만 포장 대기 목록에 추가합니다.
- 플레이어 소유 및 중립/우호 세력 소유 객체는 대상에서 제외합니다.
- Pawn, `MapPortal`, `PocketMapExit`(고대 저장고 사다리 포함)는 제외합니다.
- 기존 포장 대기 목록을 유지하고, 신규 대상은 기존 Transferable 묶음과 병합하지 않고 별도 묶음으로 추가합니다. 이로써 이미 수량이 가득 찬 기존 묶음 때문에 신규 객체의 선택 수량이 증가하지 않는 문제를 방지합니다.
- 이미 목록에 있는 객체는 중복 추가하지 않습니다.

실행 결과 메시지에는 전체 맵 객체 수, 포장 지시 가능 객체 수, 플레이어/적대/중립·우호/무소유 객체 수, 실제 포장 대상 수, 신규 추가 수, 기존 등록 수, 제외한 Pawn 및 포털/출구 수와 선택된 포털 이름을 표시합니다.

### 일괄 해킹

현재 맵의 `CompHackable` 객체를 검색해 즉시 해킹합니다. 이미 해킹된 객체, 잠금 상태인 객체, 원격 해킹 전용 객체 및 포털/출구는 제외합니다.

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
