# Lilly Bulk Pack & Hack

RimWorld 1.7용 독립 모드입니다. Architect > Orders에 `일괄 포장`과 `일괄 해킹` 명령을 추가합니다.

## 기능

### 일괄 포장

버튼을 누르면 현재 보고 있는 맵의 포장 가능한 객체를 직접 검색하고, 다음 조건을 만족하는 객체만 현재 맵의 포털 포장 대기 목록에 추가합니다.

- `ThingDef.EverHaulable`인 객체
- 소유 세력이 없거나 플레이어에게 적대적인 세력이 소유한 객체
- 현재 맵에 실제로 배치된 객체

다음은 대상에서 제외합니다.

- Pawn
- `MapPortal` 및 `PocketMapExit` 등 포털/출구 객체 (고대 저장고 사다리 포함)
- 플레이어 소유 객체 및 중립/우호 세력 소유 객체

기존 포털 포장 대기 목록은 유지하며, 새 대상을 기존 목록에 추가합니다. 바닐라 `Dialog_EnterPortal`을 열거나 내부 후보 계산/승인 함수를 호출하지 않습니다. 림을 선택하지 않고, `MakeLordsAsAppropriate` 등 포장 작업 시작 로직도 호출하지 않습니다. 이 명령은 포털의 포장 대기 목록에 항목만 추가합니다.

현재 맵에 포털이 없으면 목록에 추가할 수 없으므로 안내 메시지를 표시합니다. 여러 포털이 있으면 이미 포장 대기 목록이 있는 포털을 우선하고, 다음으로 `PocketMapExit`를 우선합니다. 고대 저장고 전용 Def 이름은 검사하지 않습니다.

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
