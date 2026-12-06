@echo off
setlocal
set "UNITY_EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe"
for %%I in ("%~dp0.") do set "RELAY_PROJECT=%%~fI"
set "RELAY_OUTPUT=%RELAY_PROJECT%\Build\Windows-TurnToTheBeat"
set "RELAY_EXE=%RELAY_OUTPUT%\Turn to the Beat.exe"
set "RELAY_LOG=%RELAY_OUTPUT%\UnityBuild.log"

if not exist "%UNITY_EDITOR%" (
    echo Unity Editor 6000.6.12f1 was not found at "%UNITY_EDITOR%".
    pause
    exit /b 1
)

if not exist "%RELAY_OUTPUT%" mkdir "%RELAY_OUTPUT%"
if not exist "%RELAY_OUTPUT%" (
    echo Could not create "%RELAY_OUTPUT%".
    pause
    exit /b 1
)

echo Building Turn to the Beat for Windows. The Unity Editor runs in the background.
start "" /wait "%UNITY_EDITOR%" -batchmode -quit -projectPath "%RELAY_PROJECT%" -buildTarget Win64 -buildWindows64Player "%RELAY_EXE%" -logFile "%RELAY_LOG%"
if errorlevel 1 goto failed
if not exist "%RELAY_EXE%" goto failed

echo Build ready. Open "%RELAY_EXE%" to play Turn to the Beat.
pause
exit /b 0

:failed
echo The build did not complete. See "%RELAY_LOG%".
pause
exit /b 1
