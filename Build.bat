@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>&1
if errorlevel 1 (
    echo ERROR: A compatible .NET SDK is required to build this mod.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

dotnet --list-sdks | findstr /R /C:"^10\." /C:"^11\." >nul
if errorlevel 1 (
    echo ERROR: .NET SDK 10 or 11 was not found.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

rem Resolve paths to absolute paths before passing them to MSBuild.
for %%I in ("..\..") do set "GAME_ROOT=%%~fI"
for %%I in ("%GAME_ROOT%\..\..\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll") do set "HARMONY_PATH=%%~fI"

if not exist "%GAME_ROOT%\Assembly-CSharp.dll" (
    echo ERROR: Could not find "%GAME_ROOT%\Assembly-CSharp.dll".
    echo Expected Assembly-CSharp.dll in the RimWorld installation root.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

if not exist "%GAME_ROOT%\UnityStubs.dll" (
    echo ERROR: Could not find "%GAME_ROOT%\UnityStubs.dll".
    echo Expected UnityStubs.dll in the RimWorld installation root.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

if not exist "%HARMONY_PATH%" (
    echo ERROR: Could not find "%HARMONY_PATH%".
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

dotnet build "Source\Mod.csproj" --configuration Release --nologo /p:GameRoot="%GAME_ROOT%" /p:HarmonyPath="%HARMONY_PATH%"
set "BUILD_EXIT_CODE=%ERRORLEVEL%"

if "%BUILD_EXIT_CODE%"=="0" (
    echo.
    echo Build succeeded: "Assemblies\LillyBulkPackHack.dll"
)

:finish
if not "%BUILD_EXIT_CODE%"=="0" echo Build failed with exit code %BUILD_EXIT_CODE%.
exit /b %BUILD_EXIT_CODE%
