param([string]$TestMain, [string]$TestFile)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
Push-Location $repo
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $null = New-Item -ItemType Directory -Force build
    $sources = @(Get-ChildItem src/*.cs | ForEach-Object FullName)
    $options = @('/nologo','/optimize+','/unsafe','/codepage:65001','/r:Microsoft.VisualBasic.dll','/r:System.Management.dll','/win32icon:assets/GlassDesk.ico','/win32manifest:assets/win32/GlassDesk.manifest','/resource:assets/logo.png,GlassDesk.logo.png')
    $options += @('/resource:LICENSE,GlassDesk.License.MIT','/resource:assets/scenes/LICENSE-CC0.txt,GlassDesk.License.CC0','/resource:assets/scenes/CREDITS.md,GlassDesk.License.Scenes')
    foreach ($file in Get-ChildItem assets/wallpapers/* -File) { $options += "/resource:$($file.FullName),GlassDesk.$($file.Name)" }
    foreach ($file in Get-ChildItem assets/lang/*.txt) { $options += "/resource:$($file.FullName),GlassDesk.lang.$($file.Name)" }
    foreach ($file in Get-ChildItem assets/scenes/*.jpg) { $options += "/resource:$($file.FullName),GlassDesk.scene.$($file.Name)" }
    if ($TestMain) {
        $options += @('/target:exe',"/main:$TestMain","/out:build/$TestMain.exe")
        $sources += (Resolve-Path $TestFile).Path
    } else { $options += @('/target:winexe','/out:build/GlassDeskStudio.exe') }
    & $compiler @options @sources
    if ($LASTEXITCODE) { throw "Compilation failed ($LASTEXITCODE)" }
} finally { Pop-Location }

