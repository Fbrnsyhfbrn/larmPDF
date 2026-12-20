param([string[]]$CorelPrograms=@(),[switch]$ReuseBuild)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'corel-discovery.ps1')
if(Get-Process CorelDRW -ErrorAction SilentlyContinue){throw 'Close all CorelDRAW instances first.'}
$targets=@(Get-CorelTarget $CorelPrograms | Sort-Object Programs -Unique)
if($CorelPrograms.Count){$resolved=@($CorelPrograms | ForEach-Object {(Resolve-Path -LiteralPath $_).Path});$targets=@($targets | Where-Object {$_.Programs -in $resolved})}
if(!$targets){throw 'No x64 CorelDRAW detected. Specify -CorelPrograms with the installation directory.'}
Write-Host ''
Write-Host '============================================' -ForegroundColor DarkCyan
Write-Host '  larmPDF v0.5.3  |  INSTALLER' -ForegroundColor Cyan
Write-Host '============================================' -ForegroundColor DarkCyan
for($i=0;$i -lt $targets.Count;$i++){
 Write-Host ('  [{0}] CorelDRAW v{1}  ({2})' -f ($i+1),$targets[$i].Major,$targets[$i].Version) -ForegroundColor White
 Write-Host ('      '+$targets[$i].Programs) -ForegroundColor DarkGray
}
Write-Host '  [A] All detected versions   [Q] Cancel' -ForegroundColor Cyan
while($true){
 $choice=(Read-Host 'Select version number(s), separated by commas, or A').Trim()
 if($choice -eq 'Q'){exit 0}
 if($choice -eq 'A'){break}
 $indices=@(); $valid=$true
 foreach($part in ($choice -split ',')){
  $n=0
  if(![int]::TryParse($part.Trim(),[ref]$n) -or $n -lt 1 -or $n -gt $targets.Count){$valid=$false;break}
  $indices+=($n-1)
 }
 if($valid -and $indices.Count){$targets=@($indices | Select-Object -Unique | ForEach-Object {$targets[$_]});break}
 Write-Host 'Invalid selection. Try again.' -ForegroundColor Yellow
}
$targets | Format-Table Major,Version,Programs -AutoSize | Out-Host
if(!$ReuseBuild){& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'requirements.ps1');if($LASTEXITCODE -ne 0){exit 1}}
if(!$ReuseBuild){& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'vector-requirements.ps1');if($LASTEXITCODE -ne 0){Write-Warning 'Vector dependency unavailable; continuing PNG setup.'}}
$results=@()
foreach($t in $targets){
 Write-Host "Building/deploying for $($t.Version): $($t.Programs)"
 $a=@('-NoProfile','-ExecutionPolicy','Bypass','-File',(Join-Path $PSScriptRoot 'install.ps1'),'-CorelPrograms',$t.Programs,'-SkipRequirements')
 if($ReuseBuild){$a+='-ReuseBuild'}
 & powershell.exe @a
 $rc=$LASTEXITCODE
 $results+=[pscustomobject]@{Version=$t.Version;Programs=$t.Programs;ExitCode=$rc;Result=$(if($rc -eq 0){'DEPLOYED (runtime not tested)'}else{'FAILED'})}
}
$results | Format-Table -AutoSize | Out-Host
if(@($results | Where-Object {$_.ExitCode -ne 0}).Count){exit 1};exit 0
