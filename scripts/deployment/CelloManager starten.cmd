@echo off
rem Starts the server for the whole intranet. Additional arguments are passed to the server;
rem for tests, always pass --DatabaseDirectory, otherwise the production data is used.
setlocal
title CelloManager
rem The web files and the log are located relative to the working directory.
cd /d "%~dp0"

if not exist "CelloManager.UI.Hosting.exe" goto missing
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
rem The console log would hide the address; the same entries are in the Log folder.
".\CelloManager.UI.Hosting.exe" --urls=http://0.0.0.0:5000 %* >nul
rem A crash gives a negative exit code, which "if errorlevel 1" would miss.
if "%errorlevel%"=="0" exit /b 0

echo.
echo   FEHLER: CelloManager wurde unerwartet beendet.
echo   Vielleicht verwendet ein anderes Programm den Port 5000.
echo   Einzelheiten stehen in der neuesten Datei im Ordner "Log".
echo.
pause
exit /b 1

:missing
echo.
echo   FEHLER: Die Datei CelloManager.UI.Hosting.exe fehlt in diesem Ordner.
echo   Bitte zuerst das ZIP mit "Alle extrahieren" entpacken.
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
