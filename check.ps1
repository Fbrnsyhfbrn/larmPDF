$ErrorActionPreference='Continue'
$log=Join-Path $env:TEMP 'larmPDF-diagnostics.txt'
Start-Transcript -Path $log -Force
try {
 . (Join-Path $PSScriptRoot 'corel-discovery.ps1')
 foreach($target in (Get-CorelTarget)){
  $dest=Join-Path $target.Programs 'Addons\larmPDF'
  Write-Host "CorelDRAW $($target.Version)"
  Write-Host "Expected addon: $dest"
  foreach($name in @('larmPDF.cpg','Coreldrw.addon','AppUI.xslt','UserUI.xslt','larmPDF.Addon.dll','engine\larmPDF.RenderWorker.exe')){
   $path=Join-Path $dest $name
   if(Test-Path $path){Get-Item $path | Select-Object FullName,Length,LastWriteTime | Format-List}else{Write-Host "MISSING: $path"}
  }
 }
 $root=Join-Path $env:APPDATA 'Corel'
 Get-ChildItem $root -Recurse -File -Filter '*.xml' -ErrorAction SilentlyContinue | ForEach-Object {
  $raw=Get-Content $_.FullName -Raw
  Write-Host ('Workspace: '+$_.FullName+' | Docker menu GUID: '+$raw.Contains('3eaa9bbe-28fd-4672-9128-02974ee96332')+' | Deck GUID: '+$raw.Contains('5e3bc206-6983-4543-8f60-277e7e3ce687'))
 }
 $startup=Join-Path $env:LOCALAPPDATA 'larmPDF\startup.log'
 if(Test-Path $startup){Get-Content $startup -Tail 30}else{Write-Host 'No native startup log yet.'}
 $hostlog=Join-Path $env:LOCALAPPDATA 'larmPDF\addon.log'
 if(Test-Path $hostlog){Get-Content $hostlog -Tail 30}else{Write-Host 'No docker constructor/import log yet.'}
 $conversion=Join-Path $env:LOCALAPPDATA 'larmPDF\addon.log'
 if(Test-Path $conversion){Get-Content $conversion -Tail 60}else{Write-Host 'No conversion log yet.'}
}finally{Stop-Transcript; Write-Host "Send this report: $log"}
