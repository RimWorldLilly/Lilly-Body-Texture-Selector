@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
    echo ERROR: .NET SDK 10 is required.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)
dotnet --list-sdks | findstr /R "^10\." >nul
if errorlevel 1 (
    echo ERROR: .NET SDK 10 was not found.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)
set "GAME_ROOT=..\.."
set "HARMONY_PATH=%GAME_ROOT%\..\..\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll"
if not exist "%GAME_ROOT%\Assembly-CSharp.dll" (
    echo ERROR: Assembly-CSharp.dll not found.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)
if not exist "%GAME_ROOT%\UnityStubs.dll" (
    echo ERROR: UnityStubs.dll not found.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)
if not exist "%HARMONY_PATH%" (
    echo ERROR: Harmony 1.7 DLL not found.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)
dotnet build "Source\LillyBodyTextureSelector.csproj" --configuration Release --nologo "-p:GameRoot=%GAME_ROOT%" "-p:HarmonyPath=%HARMONY_PATH%"
set "BUILD_EXIT_CODE=%ERRORLEVEL%"
if "%BUILD_EXIT_CODE%"=="0" echo Build succeeded: "Assemblies\Lilly.BodyTextureSelector.dll"
:finish
if not "%BUILD_EXIT_CODE%"=="0" echo Build failed with exit code %BUILD_EXIT_CODE%.
exit /b %BUILD_EXIT_CODE%
