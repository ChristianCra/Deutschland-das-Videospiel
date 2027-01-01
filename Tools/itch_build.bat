@echo off
rem Baut den Windows-Build fuer itch.io und packt ihn als zip.
rem Vorher: Unity-Editor mit diesem Projekt schliessen (zwei Instanzen gehen nicht).
rem Aufruf:  Tools\itch_build.bat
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
"%UNITY_EXE%" -batchmode -quit -projectPath "%CD%" -buildTarget Win64 -executeMethod Deutschland.EditorTools.SteamBuild.BuildItchBatch %EXTRA% -logFile "%CD%\Builds\itch_build.log"
if errorlevel 1 (
  echo Build fehlgeschlagen. Siehe Builds\itch_build.log
  exit /b 1
)
if not exist "%CD%\Builds\Itch\Windows\DeutschlandMemeWorld.exe" (
  echo Build-Datei fehlt. Siehe Builds\itch_build.log
  exit /b 1
)
findstr /b /c:"[itch.io] WARNUNG" "%CD%\Builds\itch_build.log"
if exist "%CD%\Builds\Itch\DeutschlandMemeWorld-Windows.zip" del "%CD%\Builds\Itch\DeutschlandMemeWorld-Windows.zip"
"%SystemRoot%\System32\tar.exe" -a -c -f "%CD%\Builds\Itch\DeutschlandMemeWorld-Windows.zip" -C "%CD%\Builds\Itch\Windows" .
if errorlevel 1 (
  echo Packen fehlgeschlagen. Der Build selbst liegt in Builds\Itch\Windows.
  exit /b 1
)
echo Fertig: Builds\Itch\DeutschlandMemeWorld-Windows.zip
endlocal
