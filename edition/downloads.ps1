# Prepare the public downloads from a tested Windows build.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
Push-Location $root
try {
    $version = ([xml](Get-Content edition/Studio.wxs -Raw)).Wix.Product.Version
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid MSI version' }
    $exe=Get-Item build/GlassDeskStudio.exe
    if ($exe.VersionInfo.FileVersion -ne "$version.0") { throw 'EXE/MSI version mismatch' }
    $output=Join-Path $root "build/downloads-$version"
    $portable=Join-Path $root ("build/portable-"+[guid]::NewGuid().ToString('N'))
    $null=New-Item -ItemType Directory -Path $output -Force
    $null=New-Item -ItemType Directory -Path $portable
    Copy-Item -LiteralPath "build/GlassDeskStudio-$version.msi" -Destination "$output/GlassDeskStudio.msi"
    Copy-Item -LiteralPath $exe.FullName -Destination "$output/GlassDeskStudio.exe"
    Copy-Item -LiteralPath $exe.FullName, 'LICENSE','README.md','CHANGELOG.md' -Destination $portable
    foreach ($path in @('assets/scenes','assets/wallpapers','edition/messdaten')) {
        $null=New-Item -ItemType Directory -Path "$portable/$path" -Force
    }
    Copy-Item assets/scenes/LICENSE-CC0.txt,assets/scenes/CREDITS.md "$portable/assets/scenes/"
    Copy-Item assets/wallpapers/thumb*.jpg "$portable/assets/wallpapers/"
    Copy-Item edition/*.md "$portable/edition/"
    Copy-Item edition/messdaten/* "$portable/edition/messdaten/"
    $null=New-Item -ItemType File -Path "$portable/portable.mode"
    Compress-Archive -Path "$portable/*" -DestinationPath "$output/GlassDeskStudio-portable.zip" -Force
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip=[IO.Compression.ZipFile]::OpenRead("$output/GlassDeskStudio-portable.zip")
    try {
        foreach($name in @('GlassDeskStudio.exe','portable.mode','LICENSE')) {
            if (!$zip.GetEntry($name)) { throw "Missing $name" }
        }
    } finally { $zip.Dispose() }
    $hashes=foreach($name in @('GlassDeskStudio.msi','GlassDeskStudio.exe','GlassDeskStudio-portable.zip')) {
        (Get-FileHash "$output/$name" -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+$name
    }
    Set-Content -Path "$output/SHA256SUMS.txt" -Value $hashes -Encoding Ascii
    Write-Output $output
} finally { Pop-Location }
