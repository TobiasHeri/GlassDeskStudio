param([string]$Package, [switch]$Running, [switch]$MissingExe)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot
if (!$Package) { $Package=Join-Path $repo 'build/GlassDeskStudio-1.9.15.msi' }
$Package=(Resolve-Path $Package).Path
$run=Join-Path $repo ('build/InstallerQA-'+[guid]::NewGuid().ToString('N'))
$install=Join-Path $run 'Application'
$menu=Join-Path $run 'StartMenu'
$state=Join-Path $env:LOCALAPPDATA 'GlassDesk Studio'
if ((Test-Path 'HKCU:/Software/GlassDesk Studio') -or (Get-Process GlassDeskStudio -ErrorAction SilentlyContinue)) {
    throw 'Existing installation or running Studio found. Use a clean test account.'
}
foreach ($record in @('taskbar.restore','icons.restore','session.open')) {
    if (Test-Path -LiteralPath (Join-Path $state $record)) {throw 'Existing Studio recovery data. Use a clean test account.'}
}
if ((Test-Path -LiteralPath (Join-Path $state 'Shell')) -and (Get-ChildItem -LiteralPath (Join-Path $state 'Shell') -Filter '*.restore' -File -Recurse)) {
    throw 'Pending shell recovery. Use a clean test account.'
}
$null=New-Item -ItemType Directory -Path $run,$menu
function RunMsi([string]$Arguments) {
    $process=Start-Process "$env:WINDIR/System32/msiexec.exe" -ArgumentList $Arguments -Wait -PassThru -WindowStyle Hidden
    if ($process.ExitCode -ne 0) { throw "Windows Installer returned $($process.ExitCode). Logs in $run" }
}
$installed=$false
$observer=$null
try {
    RunMsi ('/i "{0}" /qn /norestart INSTALLDIR="{1}" STUDIOMENU="{2}" /l*v "{3}\install.log"' -f $Package,$install,$menu,$run)
    $installed=$true
    $file=Join-Path $install 'GlassDeskStudio.exe'
    if ((Get-FileHash $file).Hash -ne (Get-FileHash (Join-Path $repo 'build/GlassDeskStudio.exe')).Hash) {throw 'Installed payload differs from Release'}
    if (!(Test-Path -LiteralPath (Join-Path $menu 'GlassDesk Studio.lnk'))) {throw 'Start Menu shortcut missing'}
    'PASS installed payload and shortcut'
    if ($MissingExe) { Remove-Item -LiteralPath $file -Force }   # as after a quarantine: uninstalling must still work
    if ($Running) {
        $script=Join-Path $PSScriptRoot 'windows-smoke.py'
        $observer=Start-Process 'python.exe' -ArgumentList ('"{0}" --installed "{1}"' -f $script,$file) -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $run 'observer.log') -RedirectStandardError (Join-Path $run 'observer-errors.log')
        $deadline=[DateTime]::UtcNow.AddSeconds(20)
        while (!(Test-Path -LiteralPath (Join-Path $run 'running.ready')) -and !$observer.HasExited -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 150 }
        if (!(Test-Path -LiteralPath (Join-Path $run 'running.ready'))) { throw "Installed process unavailable. Logs in $run" }
    }
} finally {
    if ($installed) {
        RunMsi ('/x "{0}" /qn /norestart /l*v "{1}\uninstall.log"' -f $Package,$run)
        if ((Test-Path -LiteralPath $file) -or (Test-Path -LiteralPath (Join-Path $menu 'GlassDesk Studio.lnk')) -or (Test-Path 'HKCU:/Software/GlassDesk Studio')) {
            throw "Uninstall left registered components. Logs in $run"
        }
        'PASS uninstall removed payload, shortcut and Studio registration'
        if ($observer) {
            if (!$observer.WaitForExit(12000) -or $observer.ExitCode -ne 0) { throw "Installed session did not exit cleanly. Logs in $run" }
            Get-Content -LiteralPath (Join-Path $run 'observer.log')
            $observer.Dispose()
        }
    }
}

