param([ValidateSet('Check','Manual','Rollback')][string]$Action='Check')
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$here=Join-Path $PSScriptRoot 'current.cmd'
$old=Join-Path $PSScriptRoot 'previous.cmd'
$tmp=Join-Path $PSScriptRoot ([guid]::NewGuid().ToString()+'.cmd')
$repo='https://raw.githubusercontent.com/lywjkl2-rgb/tftrv441421'
function Get-AppVersion($path){
 $line=(Get-Content -LiteralPath $path -TotalCount 2)[1]
 if($line -notmatch '^rem TFT_VERSION ([0-9]+[.][0-9]+[.][0-9]+)$'){throw 'Invalid app header'}
 return [version]$Matches[1]
}
function Test-Launch($path){
 & $path --health
 if($LASTEXITCODE -ne 0){throw 'Startup check failed'}
}
function Install-Stage {
 Test-Launch $tmp
 [IO.File]::Replace($tmp,$here,$old)
 try { Test-Launch $here } catch {
   [IO.File]::Copy($old,$tmp)
   [IO.File]::Replace($tmp,$here,(Join-Path $PSScriptRoot 'failed.cmd'))
   throw 'Startup failed. Restored backup.'
 }
}
try {
 $lock=[IO.File]::Open((Join-Path $PSScriptRoot 'update.lock'),'OpenOrCreate','ReadWrite','None')
 if(!(Test-Path -LiteralPath $here)){
   if(Test-Path -LiteralPath $old){Copy-Item -LiteralPath $old -Destination $here}
   else{Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'base.cmd') -Destination $here}
 }
 $localVersion=Get-AppVersion $here
 Write-Host "TFT Review Lab $localVersion"
 if($Action -eq 'Rollback'){
   if(!(Test-Path -LiteralPath $old)){Write-Host 'No previous version yet.';return}
   $prior=Get-AppVersion $old
   if((Read-Host "Restore $prior ? [Y/N]") -eq 'Y'){
     Copy-Item -LiteralPath $old -Destination $tmp
     Install-Stage
     Write-Host "Restored $prior"
   }
   return
 }
 [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
 $m=Invoke-RestMethod -Uri "$repo/main/latest.json" -TimeoutSec 8 -MaximumRedirection 0
 if($m.commit -notmatch '^[0-9a-f]{40}$' -or $m.sha256 -notmatch '^[0-9a-f]{64}$' -or $m.version -notmatch '^[0-9]+[.][0-9]+[.][0-9]+$'){throw 'Invalid manifest'}
 $next=[version]$m.version
 if($next -le $localVersion){Write-Host 'Already up to date.';return}
 if((Read-Host "GitHub update $localVersion -> $next. Install? [Y/N]") -ne 'Y'){return}
 Invoke-WebRequest -UseBasicParsing -Uri "$repo/$($m.commit)/app.cmd" -TimeoutSec 20 -MaximumRedirection 0 -OutFile $tmp
 if((Get-FileHash -LiteralPath $tmp -Algorithm SHA256).Hash -ne $m.sha256){throw 'Checksum mismatch'}
 if((Get-AppVersion $tmp) -ne $next){throw 'Version mismatch'}
 Install-Stage
 Write-Host "Installed $next"
} catch {
 Write-Warning $_.Exception.Message
 exit 1
} finally {
 if($lock){$lock.Dispose()}
 if(Test-Path -LiteralPath $tmp){Remove-Item -LiteralPath $tmp -Force}
}
