@echo off
setlocal
cd /d "%~dp0"
set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe"
if not "%~1"=="" set "EDITOR=%~1"
if not exist "%EDITOR%" (
 echo Unity 2022.3.62f3 was not found in the default folder.
 echo Open the project and choose Neon City / Build Windows x64.
 pause
 exit /b 2
)
echo Checking both tracks and compiling the Windows player. Close the project in Unity first.
"%EDITOR%" -batchmode -quit -projectPath "%CD%" -buildTarget Win64 -executeMethod RaceTools.BuildWindows -logFile "%CD%\Windows-Build.log"
if errorlevel 1 goto failed
if not exist "Builds\Windows\NeonCityRacing.exe" goto failed
echo Success. Keep the whole Builds\Windows folder together.
start "" explorer.exe "%CD%\Builds\Windows"
exit /b 0
:failed
echo Build unsuccessful. See Windows-Build.log for details.
pause
exit /b 1
