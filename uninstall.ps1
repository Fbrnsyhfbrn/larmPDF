$ErrorActionPreference='Stop'
if(Get-Process CorelDRW -ErrorAction SilentlyContinue){throw 'Close CorelDRAW first.'}
 . (Join-Path $PSScriptRoot 'corel-discovery.ps1')
$dirs=foreach($target in (Get-CorelTarget)){
 $dest=Join-Path $target.Programs 'Addons\larmPDF'
 if(Test-Path -LiteralPath (Join-Path $dest 'larmPDF.Addon.dll')){Get-Item -LiteralPath $dest | Where-Object {!($_.Attributes -band [IO.FileAttributes]::ReparsePoint)}}
}
foreach($d in $dirs){if((Read-Host "Remove $($d.FullName)? [y/N]") -eq 'y'){Remove-Item -LiteralPath $d.FullName -Recurse -Force}}
Write-Host 'For custom install locations remove only Programs64\Addons\larmPDF manually. Existing macro/engine files are retained.'
Read-Host 'Press Enter'
