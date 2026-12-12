$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/build.ps1" -TestMain StudioTests -TestFile "$PSScriptRoot/StudioTests.cs"
$build = Join-Path (Split-Path $PSScriptRoot) 'build'
$session = Join-Path $build 'TestSession'
$null = New-Item -ItemType Directory -Force $session
Copy-Item -LiteralPath "$build/StudioTests.exe" -Destination $session -Force
[IO.File]::WriteAllText("$session/portable.mode", "")
& "$session/StudioTests.exe"
if ($LASTEXITCODE) { throw "Tests failed ($LASTEXITCODE)" }

