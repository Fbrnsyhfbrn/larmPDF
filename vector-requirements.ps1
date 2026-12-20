$ErrorActionPreference='Stop'
function Find-Inkscape {
 foreach($root in @($env:ProgramFiles,${env:ProgramFiles(x86)},(Join-Path $env:LOCALAPPDATA 'Programs'))){
  foreach($rel in @('Inkscape\bin\inkscape.com','Inkscape\bin\inkscape.exe','Inkscape\inkscape.exe')){ $p=Join-Path $root $rel; if(Test-Path -LiteralPath $p){return $p} }
 }
}
try {
 if(Find-Inkscape){Write-Host '[PASS] Inkscape found';exit 0}
 if((Read-Host 'Install Inkscape x64 for experimental vector mode? [y/N]') -ne 'y'){Write-Host 'Skipped; PNG remains available.';exit 0}
 & winget.exe install --id Inkscape.Inkscape --exact --source winget --architecture x64 --accept-package-agreements --accept-source-agreements
 if($LASTEXITCODE -ne 0 -or !(Find-Inkscape)){throw 'Inkscape setup not verified. Install manually from https://inkscape.org/release/'}
 Write-Host '[PASS] Inkscape found';exit 0
} catch {Write-Host $_ -ForegroundColor Red;exit 1}
