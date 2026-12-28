@echo off
rem TFT_VERSION 1.0.1
setlocal
chcp 65001 >nul
title TFT Review Lab 1.0.1
if /i "%~1"=="--health" exit /b 0
:menu
echo.
echo TFT Review Lab / 1.0.1 / Windows 마이크 확인
echo [1] 기본 마이크로 8초 녹음 후 다시 듣기
echo [2] Windows 소리 설정 열기
echo [3] Windows 마이크 권한 설정 열기
echo [4] 웹 녹화실이 있는 복기 앱 열기
echo [5] 온라인 업데이트 확인
echo [6] 이전 버전 복원
echo [7] OBS 설치 버전 확인
echo [0] 종료
choice /c 12345670 /n /m "번호 선택: "
if errorlevel 8 exit /b 0
if errorlevel 7 goto obs
if errorlevel 6 exit /b 52
if errorlevel 5 exit /b 51
if errorlevel 4 goto web
if errorlevel 3 goto privacy
if errorlevel 2 goto sound
if errorlevel 1 goto record
exit /b
:obs
powershell.exe -NoProfile -Command "$p=Join-Path $env:ProgramFiles 'obs-studio\bin\64bit\obs64.exe'; if(Test-Path -LiteralPath $p){(Get-Item -LiteralPath $p).VersionInfo.ProductVersion}else{Write-Host 'OBS not found in the default installation folder.'}"
goto menu
:sound
start "" ms-settings:obs
powershell.exe -NoProfile -Command "$p=Join-Path $env:ProgramFiles 'obs-studio\bin\64bit\obs64.exe'; if(Test-Path -LiteralPath $p){(Get-Item -LiteralPath $p).VersionInfo.ProductVersion}else{Write-Host 'OBS not found in the default installation folder.'}"
goto menu
:sound
goto menu
:privacy
start "" ms-settings:privacy-microphone
goto menu
:web
if exist "Review.url" (start "" "Review.url") else (echo Review.url 파일이 없습니다.)
goto menu
:record
echo 녹음 후 자동 재생됩니다. 스피커 음량을 확인하세요. 임시 WAV는 재생 후 삭제됩니다.
echo 준비되셨으면 아무 키나 누르세요.
pause >nul
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $q=[char]34; $src='[System.Runtime.InteropServices.DllImport('+$q+'winmm.dll'+$q+', CharSet=System.Runtime.InteropServices.CharSet.Unicode)] public static extern int mciSendString(string cmd, System.Text.StringBuilder ret, int len, System.IntPtr hwnd);'; Add-Type -Name Mic -Namespace Lab -MemberDefinition $src; function Invoke-Audio([string]$cmd){ $n=[Lab.Mic]::mciSendString($cmd,$null,0,[IntPtr]::Zero); if($n -ne 0){throw ('Audio error '+$n+' / '+$cmd)} }; $path=[IO.Path]::Combine([IO.Path]::GetTempPath(),[guid]::NewGuid().ToString()+'.wav'); $player=$null; try {Invoke-Audio 'open new type waveaudio alias tftmic'; Invoke-Audio 'record tftmic'; Write-Host 'Recording - 8 seconds'; Start-Sleep -Seconds 8; Invoke-Audio 'stop tftmic'; Invoke-Audio ('save tftmic '+$q+$path+$q); Invoke-Audio 'close tftmic'; Write-Host 'Playback'; $player=New-Object System.Media.SoundPlayer; $player.SoundLocation=$path; $player.PlaySync()} finally { [void][Lab.Mic]::mciSendString('close tftmic',$null,0,[IntPtr]::Zero); if($player){$player.Dispose()}; if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path} }"
if errorlevel 1 echo 녹음 또는 재생 오류입니다. 2번에서 기본 입력 장치, 3번에서 권한을 확인하세요.
goto menu
