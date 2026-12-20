param([switch]$CheckOnly)
$ErrorActionPreference='Stop'
$logDir=Join-Path $env:LOCALAPPDATA 'larmPDF\logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
Start-Transcript -Path (Join-Path $logDir ('requirements-'+(Get-Date -Format yyyyMMdd-HHmmss)+'-'+$PID+'.log')) | Out-Null
function Refresh-Path {
 $env:Path=[Environment]::GetEnvironmentVariable('Path','Machine')+';'+[Environment]::GetEnvironmentVariable('Path','User')+';'+$env:Path
 $dotnetPath=Join-Path $env:ProgramFiles 'dotnet'
 if(Test-Path (Join-Path $dotnetPath 'dotnet.exe')){$env:Path=$dotnetPath+';'+$env:Path}
}
function Test-Sdk {
 Refresh-Path
 $cmd=Get-Command dotnet.exe -ErrorAction SilentlyContinue
 if(!$cmd){return $false}
 $sdks=& $cmd.Source --list-sdks
 return [bool]($sdks -match '^8\.0\.')
}
function Get-Vs {
 $v=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
 if(Test-Path $v){ & $v -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath | Select-Object -First 1 }
}
function Test-Cpp {
 $vs=Get-Vs
 if(!$vs){return $false}
 $vc=Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'
 if(!(Test-Path $vc)){return $false}
 # Compile and link a tiny program to verify compiler, Windows headers and SDK libraries.
 $tmp=Join-Path $env:TEMP ('larmPDF-probe-'+[guid]::NewGuid().ToString('N'))
 New-Item -ItemType Directory -Path $tmp | Out-Null
 try {
  '#include <windows.h>' + "`r`n" + 'int main(){return GetCurrentProcessId()==0;}' | Set-Content (Join-Path $tmp 'probe.cpp') -Encoding ASCII
  @"
@echo off
call "$vc" >nul || exit /b 1
cd /d "$tmp"
cl /nologo /EHsc probe.cpp /link kernel32.lib >nul 2>&1
exit /b %errorlevel%
"@ | Set-Content (Join-Path $tmp 'probe.cmd') -Encoding ASCII
  & cmd.exe /c ('"'+(Join-Path $tmp 'probe.cmd')+'"') | Out-Host
  return ($LASTEXITCODE -eq 0)
 } finally {Remove-Item -LiteralPath $tmp -Recurse -Force}
}
function Test-Framework {
 $r=Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -ErrorAction SilentlyContinue
 $f=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
 return ($r.Release -ge 528040 -and (Test-Path (Join-Path $f 'csc.exe')) -and (Test-Path (Join-Path $f 'WPF\PresentationFramework.dll')))
}
function Install-Winget([string]$id,[string[]]$extra){
 if(!(Get-Command winget.exe -ErrorAction SilentlyContinue)){throw 'WinGet unavailable. Install Microsoft App Installer or follow MANUAL-INSTALL.md.'}
 & winget.exe install --id $id --exact --source winget --accept-package-agreements --accept-source-agreements @extra | Out-Host
 if($LASTEXITCODE -ne 0){throw "WinGet exit $LASTEXITCODE for $id. See manual instructions; reboot if requested."}
}
try {
 if(![Environment]::Is64BitOperatingSystem -or ![Environment]::Is64BitProcess){throw 'Use 64-bit Windows PowerShell on Windows x64.'}
 $sdk=Test-Sdk; $cpp=Test-Cpp; $fx=Test-Framework
 Write-Host "SDK 8: $sdk | C++ and Windows SDK: $cpp | Framework 4.8+: $fx"
 if($CheckOnly){if(!$sdk -or !$cpp -or !$fx){exit 1};exit 0}
 if(!$sdk -or !$cpp -or !$fx){
  Write-Host 'Missing Microsoft build tools will be downloaded. Internet, disk space and UAC approval may be required.'
  if((Read-Host 'Install missing requirements? [y/N]') -ne 'y'){throw 'Cancelled.'}
 }
 if(!$fx){
  $file=Join-Path $env:TEMP ('larmPDF-net48-'+[guid]::NewGuid().ToString('N')+'.exe')
  try {
   [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
   Invoke-WebRequest -UseBasicParsing -Uri 'https://download.microsoft.com/download/f/3/a/f3a6af84-da23-40a5-8d1c-49cc10c8e76f/NDP48-x86-x64-AllOS-ENU.exe' -OutFile $file
   $sig=Get-AuthenticodeSignature $file
   if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'Microsoft Corporation'){throw 'Microsoft Framework installer signature verification failed.'}
   $p=Start-Process -FilePath $file -Verb RunAs -ArgumentList '/passive /norestart' -Wait -PassThru
   if($p.ExitCode -in 3010,1641){throw 'Framework installed; restart Windows yourself, then rerun INSTALL.bat.'}
   if($p.ExitCode -ne 0){throw "Framework setup exit $($p.ExitCode)"}
  } finally {if(Test-Path $file){Remove-Item -LiteralPath $file -Force}}
 }
 if(!$sdk){Install-Winget 'Microsoft.DotNet.SDK.8' @('--architecture','x64')}
 if(!$cpp){
  # Modify existing Build Tools if present, otherwise install a dedicated VS 2022 Build Tools instance.
  $where=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
  $existing=$null
  if(Test-Path $where){$existing=& $where -latest -products Microsoft.VisualStudio.Product.BuildTools -version '[17.0,18.0)' -property installationPath | Select-Object -First 1}
  if($existing){
   $setup=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\setup.exe'
   $p=Start-Process -FilePath $setup -Verb RunAs -ArgumentList ('modify --installPath "'+$existing+'" --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended --passive --norestart') -Wait -PassThru
   if($p.ExitCode -ne 0){throw "Visual Studio modify exit $($p.ExitCode). If restart required, restart manually and rerun."}
  } else {Install-Winget 'Microsoft.VisualStudio.2022.BuildTools' @('--override','--wait --passive --norestart --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended')}
 }
 if(!(Test-Sdk) -or !(Test-Cpp) -or !(Test-Framework)){throw 'Requirements verification failed. Follow MANUAL-INSTALL.md; no add-on deployed.'}
 Write-Host '[PASS] Build requirements verified.' -ForegroundColor Green
 exit 0
} catch {Write-Host $_ -ForegroundColor Red;exit 1} finally {Stop-Transcript | Out-Null}
