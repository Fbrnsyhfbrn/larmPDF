param([string]$CorelPrograms = '', [string]$EngineExe = '', [switch]$Deploy, [string]$Payload = '', [switch]$ReuseBuild, [switch]$SkipRequirements)
$ErrorActionPreference='Stop'
$logDir=Join-Path $env:LOCALAPPDATA 'larmPDF\logs'
New-Item -ItemType Directory -Path $logDir -Force | Out-Null
$log=Join-Path $logDir ('install-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+$PID+'.log')
Start-Transcript -Path $log -Force | Out-Null
try {
function Test-Admin {
 $identity=[Security.Principal.WindowsIdentity]::GetCurrent()
 return ([Security.Principal.WindowsPrincipal]::new($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}
function Invoke-Deploy([string]$payloadDir) {
 if(Test-Admin) {
  & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath -Deploy -CorelPrograms $programs -Payload $payloadDir
  if($LASTEXITCODE -ne 0){throw 'Deployment failed; see deploy transcript.'}
 } else {
  $argsLine='-NoProfile -ExecutionPolicy Bypass -File "'+$PSCommandPath+'" -Deploy -CorelPrograms "'+$programs+'" -Payload "'+$payloadDir+'"'
  Write-Host 'Administrator window will show deployment results. Close it after reading.'
  $proc=Start-Process powershell.exe -ArgumentList $argsLine -Verb RunAs -Wait -PassThru
  if($proc.ExitCode -ne 0){throw ('Deployment failed with exit code '+$proc.ExitCode+'. See administrator transcript in '+$logDir)}
  Write-Host 'Deployment returned success.' -ForegroundColor Green
 }
}

 . (Join-Path $PSScriptRoot 'corel-discovery.ps1')
if(!$CorelPrograms){throw 'Use INSTALL.bat for automatic multi-version discovery or specify -CorelPrograms.'}
$programs=(Resolve-Path -LiteralPath $CorelPrograms).Path
$target=@(Get-CorelTarget @($programs) | Where-Object {$_.Programs -eq $programs})
if(!$target){throw 'Target is not a detected x64 CorelDRAW executable.'}
$identity=Get-CorelFingerprint $programs
if(Get-Process CorelDRW -ErrorAction SilentlyContinue){throw 'Close CorelDRAW completely and run installer again.'}
$dest=Join-Path $programs 'Addons\larmPDF'
if($Deploy){
 if(!(Test-Admin)){throw 'Deployment requires administrator rights.'}
 Assert-PayloadTarget $Payload $programs
 Write-Host "Payload: $Payload | Destination: $dest"
 if(!(Test-Path (Join-Path $Payload 'larmPDF.cpg')) -or !(Test-Path (Join-Path $Payload 'larmPDF.Addon.dll')) -or !(Test-Path (Join-Path $Payload 'engine\larmPDF.RenderWorker.exe'))){throw 'Incomplete payload.'}
 # Stage and validate before moving the old installation. Backups are outside Addons,
 # on the same volume, so CorelDRAW cannot discover duplicate startup hosts.
 $backup=$null
 $backupRoot=Join-Path $programs 'larmPDF-backups'
 $token=[guid]::NewGuid().ToString('N')
 $stage=Join-Path $backupRoot ('stage-'+$token)
 $required=@('larmPDF.cpg','larmPDF.Addon.dll','Coreldrw.addon','AppUI.xslt','UserUI.xslt','engine\larmPDF.RenderWorker.exe','target.json')
 foreach($name in $required){if(!(Test-Path -LiteralPath (Join-Path $Payload $name) -PathType Leaf)){throw "Missing payload file: $name"}}
 if(Test-Path -LiteralPath $dest){
  $existing=Get-Item -LiteralPath $dest -Force
  if(!$existing.PSIsContainer -or ($existing.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Destination is not an ordinary directory. No files changed.'}
  Write-Host "Existing larmPDF folder will be preserved in $backupRoot" -ForegroundColor Yellow
  Write-Host 'Back up and install? [Y] Yes / [N] Cancel. Automatic backup in 5 seconds.' -ForegroundColor Cyan
  $consent=$true
  $clock=[Diagnostics.Stopwatch]::StartNew()
  try {
   while($clock.ElapsedMilliseconds -lt 5000){
    if([Console]::KeyAvailable){
     $key=[Console]::ReadKey($true).Key
     if($key -eq [ConsoleKey]::N -or $key -eq [ConsoleKey]::Escape){$consent=$false;break}
     if($key -eq [ConsoleKey]::Y -or $key -eq [ConsoleKey]::Enter){break}
    }
    Start-Sleep -Milliseconds 50
   }
  } catch {throw 'Interactive console unavailable. Existing installation unchanged.'}
  if(!$consent){throw 'Cancelled. Existing installation unchanged.'}
  Write-Host '[BACKUP] Approved; existing installation will be preserved.' -ForegroundColor Green
 }
 New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
 $activated=$false
 try {
  New-Item -ItemType Directory -Path $stage | Out-Null
  Copy-Item -Path (Join-Path $Payload '*') -Destination $stage -Recurse -Force
  Get-ChildItem -LiteralPath $stage -Recurse -File | Unblock-File
  foreach($name in $required){if(!(Test-Path -LiteralPath (Join-Path $stage $name) -PathType Leaf)){throw "Staged file missing: $name"}}
  if(Get-Process CorelDRW -ErrorAction SilentlyContinue){throw 'CorelDRAW opened during deployment. Close it and retry.'}
  if(Test-Path -LiteralPath $dest){
   $backup=Join-Path $backupRoot ('backup-'+$token)
   Move-Item -LiteralPath $dest -Destination $backup
   Write-Host "Previous installation preserved: $backup"
  }
  Move-Item -LiteralPath $stage -Destination $dest
  $activated=$true
  foreach($name in $required){if(!(Test-Path -LiteralPath (Join-Path $dest $name) -PathType Leaf)){throw "Installed file missing: $name"}}
  Write-Host "Installed: $dest"
 } catch {
  if($activated -and (Test-Path -LiteralPath $dest)){Move-Item -LiteralPath $dest -Destination (Join-Path $backupRoot ('failed-'+$token))}
  if($backup -and (Test-Path -LiteralPath $backup) -and !(Test-Path -LiteralPath $dest)){Move-Item -LiteralPath $backup -Destination $dest}
  throw
 }
 Write-Host 'Deployment complete. Restart CorelDRAW.' -ForegroundColor Green
 if(-not $ReuseBuild){Read-Host 'Press Enter to close deployment window' | Out-Null}
 exit 0
}
if($ReuseBuild){
 $root=Join-Path $env:LOCALAPPDATA 'larmPDF'
 $candidate=Get-ChildItem -LiteralPath $root -Directory -Filter 'addon-build-*' | Sort-Object LastWriteTime -Descending | Where-Object { (Test-Path (Join-Path $_.FullName 'payload\larmPDF.cpg')) -and (Test-Path (Join-Path $_.FullName 'payload\larmPDF.Addon.dll')) -and (Test-Path (Join-Path $_.FullName 'payload\engine\larmPDF.RenderWorker.exe')) -and (Test-Path (Join-Path $_.FullName 'fixture-report.txt')) } | Where-Object {try {Assert-PayloadTarget (Join-Path $_.FullName 'payload') $programs; $true}catch{$false}} | Select-Object -First 1
 if(!$candidate){throw 'No completed build payload found. Run INSTALL.bat instead.'}
 $reportLines=Get-Content -LiteralPath (Join-Path $candidate.FullName 'fixture-report.txt')
 if($reportLines[0] -ne 'OK' -or [int]$reportLines[2] -lt 2){throw 'Cached fixture report failed validation.'}
 $payloadDir=Join-Path $candidate.FullName 'payload'
 Write-Host "Reuse payload: $payloadDir"
 if((Read-Host 'Deploy this existing payload? [y/N]') -ne 'y'){throw 'Cancelled by user.'}
 Invoke-Deploy $payloadDir
 return
}
Write-Host "Detected: $programs"
if(!$SkipRequirements){
 & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'requirements.ps1')
 if($LASTEXITCODE -ne 0){throw 'Requirements setup failed. See requirements log and MANUAL-INSTALL.md.'}
}
$env:Path=(Join-Path $env:ProgramFiles 'dotnet')+';'+[Environment]::GetEnvironmentVariable('Path','Machine')+';'+[Environment]::GetEnvironmentVariable('Path','User')+';'+$env:Path

$interop=Get-Item -LiteralPath $identity.Interop
if(!$interop){throw 'Corel.Interop.VGCore.dll missing from Programs64.'}
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc=Join-Path $framework 'csc.exe'
if(!(Test-Path $csc)){throw '.NET Framework C# compiler missing.'}
$build=Join-Path $env:LOCALAPPDATA ('larmPDF\addon-build-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Join-Path $build 'engine') -Force | Out-Null
$references=@($interop.FullName,(Join-Path $framework 'Microsoft.CSharp.dll'),(Join-Path $framework 'System.Xaml.dll'),(Join-Path $framework 'System.Xml.dll'),(Join-Path $framework 'WPF\WindowsBase.dll'),(Join-Path $framework 'WPF\PresentationCore.dll'),(Join-Path $framework 'WPF\PresentationFramework.dll'))
foreach($r in $references){if(!(Test-Path $r)){throw "Missing assembly: $r"}}
$compilerArgs=@('/nologo','/target:library','/platform:x64','/optimize+','/langversion:5',('/out:'+(Join-Path $build 'larmPDF.Addon.dll')))+@($references | ForEach-Object { '/reference:'+$_ })+@(Join-Path $PSScriptRoot 'host\DockerUI.cs')
& $csc @compilerArgs
if($LASTEXITCODE -ne 0){throw 'Add-on compilation failed. Send compiler output.'}
# Build native startup host against the installed Corel type library.
$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vc=$null
if(Test-Path $vswhere){
 $vs=& $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath | Select-Object -First 1
 if($vs){$vc=Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'}
}
if(!$vc -or !(Test-Path $vc)){throw 'Native auto-start requires MSVC x64. Open Visual Studio Installer > Modify > Desktop development with C++ and Windows SDK. No files deployed.'}
$tlb=Get-Item -LiteralPath $identity.Tlb
if(!$tlb){throw 'Matching VGCoreAuto.tlb not found.'}
Copy-Item $tlb.FullName (Join-Path $build 'VGCoreAuto.tlb')
Copy-Item (Join-Path $PSScriptRoot 'host\startup.cpp') $build
@"
@echo off
call "$vc" || exit /b 1
cd /d "$build"
cl /nologo /std:c++17 /EHsc /O2 /MT /DUNICODE /D_UNICODE /LD startup.cpp /link /OUT:larmPDF.cpg ole32.lib oleaut32.lib comsuppw.lib uuid.lib
exit /b %errorlevel%
"@ | Set-Content (Join-Path $build 'build-native.cmd') -Encoding Default
& cmd.exe /c ('"'+(Join-Path $build 'build-native.cmd')+'"') 2>&1 | Tee-Object -FilePath (Join-Path $build 'native-build.log')
$nativeExit=$LASTEXITCODE
if($nativeExit -ne 0 -or !(Test-Path (Join-Path $build 'larmPDF.cpg'))){throw "Native startup compilation failed. Full log: $build\native-build.log"}
Copy-Item (Join-Path $PSScriptRoot 'host\*.xslt') $build
Copy-Item (Join-Path $PSScriptRoot 'host\Coreldrw.addon') $build
if($EngineExe){throw 'External engine override is not supported; build from included source.'}
if(!(Get-Command dotnet -ErrorAction SilentlyContinue)){throw 'Install .NET 8 SDK x64 first.'}
& dotnet run --project (Join-Path $PSScriptRoot 'tests\larmPDF.SmokeTests\larmPDF.SmokeTests.csproj') -c Release
if($LASTEXITCODE -ne 0){throw 'Unit tests failed.'}
& dotnet publish (Join-Path $PSScriptRoot 'src\larmPDF\larmPDF.csproj') -c Release -r win-x64 --self-contained true -o (Join-Path $build 'engine')
if($LASTEXITCODE -ne 0){throw 'PDF worker build failed.'}
$engineTarget=Join-Path $build 'engine\larmPDF.RenderWorker.exe'
if(!(Test-Path $engineTarget)){throw 'Worker missing.'}
$report=Join-Path $build 'fixture-report.txt'
$test=Start-Process -FilePath $engineTarget -ArgumentList ('"'+(Join-Path $PSScriptRoot 'tests\fixtures\mixed-portrait-landscape.pdf')+'" 300 "'+$report+'"') -Wait -PassThru
if($test.ExitCode -ne 0 -or !(Test-Path $report)){throw "PDF fixture failed. Report: $report"}
$lines=Get-Content -LiteralPath $report
if($lines[0] -ne 'OK' -or [int]$lines[2] -lt 2){throw 'PDF multi-page fixture verification failed.'}
foreach($line in ($lines | Select-Object -Skip 3)){ $fields=$line.Split("`t"); if($fields.Count -ne 3 -or !(Test-Path -LiteralPath $fields[2])){throw 'Fixture PNG missing.'} }
# Deploy only the runtime files, not build tools/venv.
$payloadDir=Join-Path $build 'payload'; New-Item -ItemType Directory -Path $payloadDir | Out-Null
foreach($name in @('larmPDF.Addon.dll','larmPDF.cpg','Coreldrw.addon','AppUI.xslt','UserUI.xslt','engine')){Copy-Item -LiteralPath (Join-Path $build $name) -Destination $payloadDir -Recurse}
$identity | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $payloadDir 'target.json') -Encoding UTF8
Invoke-Deploy $payloadDir
} catch {
 Write-Host ($_ | Format-List * -Force | Out-String) -ForegroundColor Red
 Write-Host "Installer log: $log"
 if($Deploy){Read-Host 'Press Enter to close deployment window' | Out-Null}
 exit 1
} finally {
 Stop-Transcript | Out-Null
 Write-Host "Installer log: $log"
}
