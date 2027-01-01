@echo off
rem Laedt Builds\Itch\Windows mit butler zu itch.io hoch. Spieler mit der itch-App bekommen nur die Aenderungen.
rem Vorher: 1) Tools\itch_build.bat   2) benutzer/spiel in Itch\seite.txt
rem butler.exe nach Itch\butler\ kopieren oder BUTLER auf den Pfad setzen.
rem Aufruf:  Tools\itch_upload.bat            (hochladen)
rem          Tools\itch_upload.bat test       (nur anzeigen, was hochgeladen wuerde)
setlocal
cd /d "%~dp0.."

set "SEITE="
if exist "Itch\seite.txt" set /p SEITE=<"Itch\seite.txt"
if "%SEITE%"=="" (
  echo In Itch\seite.txt fehlt die Adresse, z. B. meinname/deutschland-meme-world
  exit /b 1
)
if "%BUTLER%"=="" set "BUTLER=%CD%\Itch\butler\butler.exe"
if not exist "%BUTLER%" (
  echo butler.exe nicht gefunden: %BUTLER%
  echo Herunterladen: https://itchio.itch.io/butler
  exit /b 1
)
set "QUELLE=Builds\Itch\Windows"
if not exist "%QUELLE%\DeutschlandMemeWorld.exe" (
  echo Kein Build gefunden. Erst Tools\itch_build.bat ausfuehren.
  exit /b 1
)
if exist "%QUELLE%\DeutschlandMemeWorld_Data\StreamingAssets\Stimmen\radio_lokal" (
  echo Abbruch: Der Build enthaelt radio_lokal mit fremden Aufnahmen. Neu bauen mit Tools\itch_build.bat.
  exit /b 1
)

set "TEST="
if /i "%1"=="test" set "TEST=--dry-run"
"%BUTLER%" push %TEST% "%QUELLE%" %SEITE%:windows --userversion-file "Builds\Itch\version.txt"
if errorlevel 1 exit /b 1
endlocal
