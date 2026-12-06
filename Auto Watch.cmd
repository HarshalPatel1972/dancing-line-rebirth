@echo off
setlocal
set "AUTO_WATCH_EXE=%~dp0Build\Windows-TurnToTheBeat\Turn to the Beat.exe"
if not exist "%AUTO_WATCH_EXE%" (
    echo The Turn to the Beat Windows build could not be found.
    pause
    exit /b 1
)
start "" "%AUTO_WATCH_EXE%" -creator-auto
