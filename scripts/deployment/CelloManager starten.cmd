@echo off
rem Starts the server for the whole intranet. Additional arguments are passed to the server;
rem for tests, always pass --DatabaseDirectory, otherwise the production data is used.
setlocal
title CelloManager
rem The settings and the log are located in this folder, the program in Versionen\<number>.
cd /d "%~dp0"
rem Raise this number only if a new version cannot run with an older copy of this file.
set "CELLOMANAGER_STARTSKRIPT=1"

"%SystemRoot%\System32\tasklist.exe" /fi "imagename eq CelloManager.UI.Hosting.exe" /fo csv /nh | "%SystemRoot%\System32\find.exe" /i "CelloManager.UI.Hosting.exe" >nul
if not errorlevel 1 goto running

echo.
echo   CelloManager wird gestartet und ist in wenigen Sekunden erreichbar.
echo.
echo   An diesem PC:         http://localhost:5000
echo   An anderen Rechnern:  http://%COMPUTERNAME%:5000
echo.
echo   Dieses Fenster bitte offen lassen, solange CelloManager gebraucht wird.
echo   Zum Beenden das Fenster mit dem X oben rechts zumachen.
echo.
:start
rem The first line of the file names the active version; an update changes it.
set "VERSION="
if exist "Versionen\aktiv.txt" set /p VERSION=<"Versionen\aktiv.txt"
if not defined VERSION goto missing
if not exist "Versionen\%VERSION%\CelloManager.UI.Hosting.exe" goto missing
rem The console log would hide the address; the same entries are in the Log folder.
"Versionen\%VERSION%\CelloManager.UI.Hosting.exe" --urls=http://0.0.0.0:5000 %* >nul
rem 10 asks for a start of the active version, for example after an update.
if "%errorlevel%"=="10" goto start
rem A crash gives a negative exit code, which "if errorlevel 1" would miss.
if "%errorlevel%"=="0" exit /b 0

echo.
echo   FEHLER: CelloManager wurde unerwartet beendet.
echo   Vielleicht verwendet ein anderes Programm den Port 5000.
echo   Einzelheiten stehen in der neuesten Datei im Ordner "Log".
echo   Sicherungen vor Updates liegen bei den Daten im Ordner "Sicherungen",
echo   normalerweise unter %%APPDATA%%\Tauron\CelloManager\Sicherungen.
echo.
pause
exit /b 1

:missing
echo.
echo   FEHLER: Das Programm fehlt im Ordner "Versionen".
echo   Bitte das ZIP mit "Alle extrahieren" vollstaendig entpacken.
echo.
pause
exit /b 1

:running
echo.
echo   CelloManager ist bereits gestartet.
echo   Adresse an diesem PC:  http://localhost:5000
echo.
pause
exit /b 0
