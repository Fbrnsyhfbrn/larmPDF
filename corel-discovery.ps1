function Get-CorelTarget([string[]]$ExtraPrograms=@()) {
 $paths=@()
 foreach($dir in $ExtraPrograms){if($dir){$paths+=Join-Path $dir 'CorelDRW.exe'}}
 foreach($key in @('HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\CorelDRW.exe','HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\CorelDRW.exe')){
  if(Test-Path $key){$v=(Get-Item $key).GetValue('');if($v){$paths+=$v.Trim('"')}}
 }
 $roots=@((Join-Path $env:ProgramFiles 'Corel'))
 foreach($key in @('HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*','HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*','HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*')){
  Get-ItemProperty $key -ErrorAction SilentlyContinue | Where-Object {$_.DisplayName -like '*CorelDRAW*' -and $_.InstallLocation} | ForEach-Object {$roots+=$_.InstallLocation.Trim('"')}
 }
 foreach($root in ($roots | Select-Object -Unique)){if(Test-Path -LiteralPath $root){$paths+=@(Get-ChildItem -LiteralPath $root -Filter CorelDRW.exe -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object FullName)}}
 foreach($path in ($paths | Select-Object -Unique)){
  if(!(Test-Path -LiteralPath $path -PathType Leaf)){continue}
  $exe=Get-Item -LiteralPath $path
  $stream=$null;$reader=$null
  try{
   $stream=[IO.File]::Open($exe.FullName,'Open','Read','ReadWrite');$reader=[IO.BinaryReader]::new($stream)
   if($reader.ReadUInt16() -ne 0x5A4D){continue};$stream.Position=60;$offset=$reader.ReadInt32();if($offset -lt 0 -or $offset -gt $stream.Length-6){continue};$stream.Position=$offset
   if($reader.ReadUInt32() -ne 0x4550 -or $reader.ReadUInt16() -ne 0x8664){continue}
  }catch{continue}finally{if($reader){$reader.Dispose()}elseif($stream){$stream.Dispose()}}
  [pscustomobject]@{Programs=$exe.DirectoryName;Version=$exe.VersionInfo.FileVersion;Major=$exe.VersionInfo.FileMajorPart}
 }
}
function Get-CorelFingerprint([string]$Programs){
 $exe=Join-Path $Programs 'CorelDRW.exe'
 $interop=Get-ChildItem -LiteralPath $Programs -Recurse -File -Filter Corel.Interop.VGCore.dll | Where-Object {$_.FullName -notlike "$Programs\Addons\*" -and $_.FullName -notlike "$Programs\larmPDF-backups\*"} | Select-Object -First 1
 $tlb=Get-ChildItem -LiteralPath (Split-Path $Programs -Parent) -Recurse -File -Filter VGCoreAuto.tlb -ErrorAction SilentlyContinue | Where-Object {$_.FullName -notmatch '\\(Addons|larmPDF-backups)\\'} | Select-Object -First 1
 if(!$interop -or !$tlb){throw "Matching Corel interop or type library missing: $Programs"}
 [pscustomobject]@{Programs=$Programs;Version=(Get-Item -LiteralPath $exe).VersionInfo.FileVersion;Interop=$interop.FullName;Tlb=$tlb.FullName;InteropHash=(Get-FileHash -LiteralPath $interop.FullName).Hash;TlbHash=(Get-FileHash -LiteralPath $tlb.FullName).Hash;Release='0.5.3-compact-terminal'}
}
function Assert-PayloadTarget([string]$Payload,[string]$Programs){
 $meta=Get-Content -LiteralPath (Join-Path $Payload 'target.json') -Raw | ConvertFrom-Json
 $actual=Get-CorelFingerprint $Programs
 foreach($key in @('Programs','Version','InteropHash','TlbHash','Release')){if($meta.$key -ne $actual.$key){throw "Payload target mismatch ($key). Rebuild for $Programs."}}
}
