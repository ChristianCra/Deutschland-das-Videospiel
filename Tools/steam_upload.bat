@echo off
rem Laedt Builds\Windows per SteamPipe hoch und setzt ihn auf den Branch "beta".
rem Vorher: 1) Tools\build_windows.bat   2) echte IDs gesetzt (python Tools\steam_ids.py APPID DEPOTID)
rem steamcmd.exe aus dem Steamworks SDK (sdk\tools\ContentBuilder\builder\) nach Steam\steamcmd\ kopieren
rem oder STEAMCMD auf den Pfad setzen.
rem Aufruf:  Tools\steam_upload.bat DEIN_STEAM_LOGIN
rem Beim ersten Mal fragt steamcmd nach Passwort und Steam-Guard-Code.
setlocal
cd /d "%~dp0.."

if "%1"=="" (
  echo Aufruf: Tools\steam_upload.bat DEIN_STEAM_LOGIN
  exit /b 1
)
if "%STEAMCMD%"=="" set "STEAMCMD=%CD%\Steam\steamcmd\steamcmd.exe"
if not exist "%STEAMCMD%" (
  echo steamcmd.exe nicht gefunden: %STEAMCMD%
  echo Aus dem Steamworks SDK kopieren: sdk\tools\ContentBuilder\builder\steamcmd.exe
  exit /b 1
)
if not exist "Builds\Windows\DeutschlandMemeWorld.exe" (
  echo Kein Build gefunden. Erst Tools\build_windows.bat ausfuehren.
  exit /b 1
)
findstr /c:"\"AppID\" \"480\"" Steam\scripts\app_build.vdf >nul
if not errorlevel 1 (
  echo In Steam\scripts\app_build.vdf steht noch die Test-ID 480.
  echo Erst: python Tools\steam_ids.py DEINE_APPID DEINE_DEPOTID
  exit /b 1
)

"%STEAMCMD%" +login %1 +run_app_build "%CD%\Steam\scripts\app_build.vdf" +quit
endlocal
