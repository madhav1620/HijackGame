@echo off
cd /d "%~dp0"
"C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe" -batchmode -quit -projectPath "%CD%" -executeMethod TrainingGround.Build -logFile "%CD%\build.log"
if errorlevel 1 (
    echo Build failed. Check build.log and your Unity Hub license.
    pause
    exit /b 1
)
start "" "Build\SunnyRun.exe"
