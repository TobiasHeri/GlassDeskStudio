# Build only from the actual MSI. WiX allocates a new ProductCode on every build.
param(
    [Parameter(Mandatory=$true)][string]$Msi,
    [Parameter(Mandatory=$true)][string]$Version,
    [Parameter(Mandatory=$true)][string]$OutputDirectory
)
$ErrorActionPreference='Stop'
if ($Version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+$') { throw 'Invalid version' }
$path=(Resolve-Path -LiteralPath $Msi).Path
$sha=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
$installer=New-Object -ComObject WindowsInstaller.Installer
$db=$installer.OpenDatabase($path,0)
$view=$db.OpenView('SELECT * FROM `Property`')
$view.Execute()
$props=@{}
while($record=$view.Fetch()) { $props[$record.StringData(1)]=$record.StringData(2) }
$view.Close()
$code=$props.ProductCode
$upgrade=$props.UpgradeCode
if($props.ProductName -cne 'GlassDesk Studio' -or $props.Manufacturer -cne 'GlassDesk Studio' -or
   $props.ProductVersion -cne $Version -or $upgrade -ne '{028D5089-714C-4335-BC26-D118136B7F29}' -or
   $code -notmatch '^\{[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}\}$' -or $props.ALLUSERS -or
   $db.SummaryInformation(0).Property(7) -ne 'Intel;1033') { throw 'Unexpected MSI identity, scope, version or architecture' }
$id='TobiasHeri.GlassDeskStudio'
$homeUrl='https://github.com/TobiasHeri/GlassDeskStudio'
$schema='1.28.0'
$folder=New-Item -ItemType Directory -Path $OutputDirectory -Force
function Write-StudioManifest([string]$kind,[string]$suffix,[string]$fields) {
    $body=@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.$kind.$schema.schema.json

PackageIdentifier: $id
PackageVersion: $Version
$fields
ManifestType: $kind
ManifestVersion: $schema
"@
    [IO.File]::WriteAllText((Join-Path $folder.FullName "$id$suffix.yaml"),($body.Trim() + "`n").Replace("`r`n","`n"),[Text.UTF8Encoding]::new($false))
}
Write-StudioManifest version '' 'DefaultLocale: en-US'
Write-StudioManifest defaultLocale '.locale.en-US' @"
PackageLocale: en-US
Publisher: GlassDesk Studio
PublisherUrl: https://github.com/TobiasHeri
PublisherSupportUrl: $homeUrl/issues
PackageName: GlassDesk Studio
PackageUrl: $homeUrl
License: MIT
LicenseUrl: $homeUrl/blob/v$Version/LICENSE
ShortDescription: Customizable Windows 11 dock with multi-monitor layouts, a top bar and animated Matrix rain wallpaper.
Moniker: glassdeskstudio
Tags:
- desktop
- dock
- multi-monitor
- wallpaper
ReleaseNotesUrl: $homeUrl/releases/tag/v$Version
"@
Write-StudioManifest installer '.installer' @"
InstallerType: wix
Scope: user
MinimumOSVersion: 10.0.22000.0
UpgradeBehavior: install
ProductCode: '$code'
AppsAndFeaturesEntries:
- UpgradeCode: '$upgrade'
Installers:
- Architecture: x86
  InstallerUrl: $homeUrl/releases/download/v$Version/GlassDeskStudio.msi
  InstallerSha256: $sha
"@
Write-Output $folder.FullName
