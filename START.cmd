@echo off
setlocal
chcp 65001 >nul
pushd "%~dp0" || exit /b 1
set "TFT_HOME=%CD%"
set "TFT_PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
set "action=Check"
:next
"%TFT_PS%" -NoProfile -ExecutionPolicy RemoteSigned -File "%TFT_HOME%\Updater.ps1" -Action %action%
if errorlevel 1 echo Update service unavailable. Using local version.
set "action=Run"
if not exist "current.cmd" goto fallback
call "current.cmd"
set "result=%errorlevel%"
if "%result%"=="51" goto check
if "%result%"=="52" goto rollback
if "%result%"=="0" goto done
:fallback
echo Local app unavailable. Trying previous version.
if not exist "previous.cmd" goto base
call "previous.cmd"
goto done
:base
call "base.cmd"
goto done
:check
set "action=Manual"
goto next
:rollback
set "action=Rollback"
goto next
:done
popd
endlocal
exit /b 0
