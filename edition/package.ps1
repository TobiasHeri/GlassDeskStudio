param([Parameter(Mandatory=$true)][string]$WixBin)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$wix=(Resolve-Path $WixBin).Path
Push-Location $root
try {
    & "$PSScriptRoot/build.ps1"
    & "$wix/candle.exe" -nologo -out build/Studio.wixobj edition/Studio.wxs
    if($LASTEXITCODE){throw 'WiX compilation failed'}
    & "$wix/light.exe" -nologo -sval -out build/GlassDeskStudio-1.9.14.msi build/Studio.wixobj
    if($LASTEXITCODE){throw 'WiX linking failed'}
} finally { Pop-Location }

