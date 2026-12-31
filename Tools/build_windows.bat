@echo off
rem Baut den Windows-Build fuer Steam ohne den Unity-Editor zu oeffnen.
rem Vorher: Unity-Editor mit diesem Projekt schliessen (zwei Instanzen gehen nicht).
rem Aufruf:  Tools\build_windows.bat            (normaler Beta-Build)
rem          Tools\build_windows.bat dev        (mit Entwickler-Konsole)
rem Eigener Unity-Pfad: set UNITY_EXE=C:\...\Unity.exe vor dem Aufruf.
setlocal
cd /d "%~dp0.."

if "%UNITY_EXE%"=="" (
  for /d %%D in ("C:\Program Files\Unity\Hub\Editor\6000*") do set "UNITY_EXE=%%D\Editor\Unity.exe"
)
if not exist "%UNITY_EXE%" (
  echo Unity 6 nicht gefunden. Bitte UNITY_EXE setzen, z. B.:
  echo   set UNITY_EXE=C:\Program Files\Unity\Hub\Editor\6000.0.40f1\Editor\Unity.exe
  exit /b 1
)

set "EXTRA="
if /i "%1"=="dev" set "EXTRA=-entwicklung"

if not exist "%CD%\Builds" mkdir "%CD%\Builds"
if not exist "%CD%\Builds" exit /b 1

echo Baue mit %UNITY_EXE% ...
"%UNITY_EXE%" -batchmode -quit -projectPath "%CD%" -buildTarget Win64 -executeMethod Deutschland.EditorTools.SteamBuild.BuildWindowsBatch %EXTRA% -logFile "%CD%\Builds\build.log"
if errorlevel 1 (
  echo Build fehlgeschlagen. Siehe Builds\build.log
  exit /b 1
)
if not exist "%CD%\Builds\Windows\DeutschlandMemeWorld.exe" (
  echo Build-Datei fehlt. Siehe Builds\build.log
  exit /b 1
)
echo Fertig: Builds\Windows\DeutschlandMemeWorld.exe
endlocal
