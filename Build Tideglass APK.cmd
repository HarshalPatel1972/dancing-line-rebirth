@echo off
setlocal
set "UNITY_EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe"
for %%I in ("%~dp0.") do set "TIDEGLASS_PROJECT=%%~fI"
set "TIDEGLASS_OUTPUT=%TIDEGLASS_PROJECT%\Build\Android"
set "TIDEGLASS_APK=%TIDEGLASS_OUTPUT%\Turn to the Beat.apk"
set "TIDEGLASS_LOG=%TIDEGLASS_OUTPUT%\UnityBuild.log"
set "TIDEGLASS_EXIT=1"

if not exist "%UNITY_EDITOR%" (
    echo Unity Editor 6000.6.12f1 was not found at "%UNITY_EDITOR%".
    goto finished
)
if not exist "%ProgramFiles%\Unity\Hub\Editor\6000.6.12f1\Editor\Data\PlaybackEngines\AndroidPlayer\UnityEditor.Android.Extensions.dll" (
    echo Android Build Support is missing for Unity 6000.6.12f1.
    echo In Unity Hub, add Android Build Support, Android SDK ^& NDK Tools, and OpenJDK to that Editor.
    goto finished
)
if not exist "%TIDEGLASS_OUTPUT%" mkdir "%TIDEGLASS_OUTPUT%"
if not exist "%TIDEGLASS_OUTPUT%" goto finished

echo Building the Turn to the Beat Android APK...
start "" /wait "%UNITY_EDITOR%" -batchmode -quit -projectPath "%TIDEGLASS_PROJECT%" -buildTarget Android -executeMethod TideglassAndroidBuild.BuildApk -logFile "%TIDEGLASS_LOG%"
if errorlevel 1 goto failed
if not exist "%TIDEGLASS_APK%" goto failed
echo APK ready at "%TIDEGLASS_APK%"
set "TIDEGLASS_EXIT=0"
goto finished

:failed
echo The APK build did not complete. See "%TIDEGLASS_LOG%".

:finished
if /i not "%~1"=="--no-pause" pause
exit /b %TIDEGLASS_EXIT%
