@echo off
set PORT=%1
if "%PORT%"=="" set PORT=7770
cd /d "%~dp0Builds\Windows"
if exist server.log del server.log
echo DUO-BOT dedicated server on port %PORT%. Close this window to stop the server.
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '.\DuoBot.exe' -ArgumentList ('-batchmode -nographics -server -port %PORT% -logFile server.log -parentpid ' + $PID) -WindowStyle Hidden; while (!(Test-Path server.log)) { Start-Sleep -Milliseconds 300 }; Get-Content server.log -Wait | Select-String -SimpleMatch '[Server]'"
